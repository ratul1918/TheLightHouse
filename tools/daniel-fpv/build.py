"""Fit hands to a camera-space bind pose and export the original skinned geometry."""
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Matrix, Vector

REFERENCE = Path(__file__).resolve().parent
CHARACTERS = REFERENCE.parents[1] / "Assets/_Project/Art/Characters"
ART = CHARACTERS / "DanielHale_FPV"
SOURCE = CHARACTERS / " DanielHale_FPV/Models/DanielHale_FPV.fbx"
COLOR = ART / "Textures/DanielHale_FPV_basecolor.jpg"
SCALE = .43

# Source landmarks are measured in the original scene, before positioning the viewmodel.
DIGITS = {
    "Thumb": ((.268,-.005,.349),(.183,-.047,.370),(.120,-.079,.412),(.074,-.095,.455)),
    "Index": ((.261,.019,.427),(.180,.024,.504),(.125,.028,.570),(.091,.048,.615)),
    "Middle": ((.291,.041,.438),(.224,.067,.528),(.171,.088,.612),(.143,.108,.659)),
    "Ring": ((.328,.068,.438),(.271,.095,.529),(.225,.124,.606),(.199,.147,.657)),
    "Little": ((.358,.083,.420),(.318,.123,.483),(.286,.149,.535),(.265,.165,.584)),
}
FINGER_LABELS = ("01","02","03")


def select(obj):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def basis(direction, up):
    y = direction.normalized()
    z = (up - y*up.dot(y)).normalized()
    return Matrix((y.cross(z),y,z)).transposed()


def game(x,y,z):
    return Vector((-x,-z,y))


def transform_arm(side, sign):
    wrist = Vector((.340*sign,.004,.310))
    fingers = Vector((-.19*sign,.046,.28))
    rotation = basis(game(-.13*sign,.59,.80),game(.17*sign,.78,-.60)) @ basis(fingers,Vector((0,-1,0))).inverted()
    target = game(.187*sign,-.222,.384)

    def place(p):
        return rotation @ ((Vector(p)-wrist)*SCALE) + target

    def source(x,y,z):
        return (x*sign,y,z)

    points = {}
    for name,a,b,parent in (
        ("Sleeve",(.445,.019,.035),(.420,.013,.136),"ViewmodelRoot"),
        ("Forearm",(.420,.013,.136),(.340,.004,.310),"Sleeve_"+side),
        ("Wrist",(.340,.004,.310),(.321,.009,.359),"Forearm_"+side),
        ("Hand",(.321,.009,.359),(.280,.026,.427),"Wrist_"+side),
        ("PalmGuide",(.285,.097,.412),(.285,.112,.412),"Hand_"+side),
    ):
        points[name+"_"+side] = (source(*a),source(*b),parent)
    for finger, joints in DIGITS.items():
        parent="Hand_"+side
        for label,a,b in zip(FINGER_LABELS,joints,joints[1:]):
            name=f"{finger}_{label}_{side}"
            points[name] = (source(*a),source(*b),parent)
            parent=name
    return place,points


def weights(body, arms):
    groups={}
    entries=[]
    for side,(_,bones) in arms.items():
        for name in bones:
            if "Guide" not in name:
                groups[name]=body.vertex_groups.new(name=name)

    def distance(p,a,b):
        a,b=Vector(a),Vector(b)
        line=b-a
        return (p-a-line*min(1,max(0,(p-a).dot(line)/line.length_squared))).length

    for vertex in body.data.vertices:
        p=vertex.co
        side="R" if p.x>0 else "L"
        _,bones=arms[side]
        x,y,z=abs(p.x),p.y,p.z
        hand="Hand_"+side
        if z < .275:
            names = ["Sleeve_"+side,"Forearm_"+side]
        elif z < .366 and x > .245:
            names = ["Forearm_"+side,"Wrist_"+side,hand]
        elif z > .423 or (x < .247 and z > .33):
            digit=min(DIGITS,key=lambda d:min(distance(p,*bones[f"{d}_{i}_{side}"][:2]) for i in FINGER_LABELS))
            names=[hand]+[f"{digit}_{i}_{side}" for i in FINGER_LABELS]
        else:
            names=["Wrist_"+side,hand]+[f"{d}_01_{side}" for d in DIGITS]
        score = {n:1/(distance(p,*bones[n][:2])+.022)**6 for n in names}
        total=sum(score.values())
        entries.append({n:w/total for n,w in score.items()})

    adjacent=[set() for _ in body.data.vertices]
    for edge in body.data.edges:
        a,b=edge.vertices
        adjacent[a].add(b)
        adjacent[b].add(a)
    for _ in range(5):
        next_weights=[]
        for own,neighbors in zip(entries,adjacent):
            result={n:w*.6 for n,w in own.items()}
            for k in neighbors:
                for n,w in entries[k].items():
                    result[n]=result.get(n,0)+.4*w/len(neighbors)
            largest=sorted(result.items(),key=lambda item:-item[1])[:4]
            total=sum(w for _,w in largest)
            next_weights.append({n:w/total for n,w in largest})
        entries=next_weights
    for vertex, group in zip(body.data.vertices,entries):
        for name,weight in group.items():
            groups[name].add([vertex.index],weight,"REPLACE")


def close_small_surface_holes(mesh):
    surface = bmesh.new()
    surface.from_mesh(mesh)
    active_uv = surface.loops.layers.uv.active
    remaining = {edge for edge in surface.edges if edge.is_boundary}
    closed = 0
    while remaining:
        first = remaining.pop()
        loop = [first]
        for edge in loop:
            for vertex in edge.verts:
                for neighbor in vertex.link_edges:
                    if neighbor in remaining:
                        remaining.remove(neighbor)
                        loop.append(neighbor)
        vertices = {vertex for edge in loop for vertex in edge.verts}
        if len(loop) < 3 or len(loop) != len(vertices):
            continue
        if any(sum(edge.is_boundary for edge in vertex.link_edges) != 2 for vertex in vertices):
            continue
        center = sum((vertex.co for vertex in vertices), Vector()) / len(vertices)
        # Preserve the large openings at the camera-facing ends of the sleeves.
        if max((vertex.co - center).length for vertex in vertices) > .020:
            continue
        adjacent = {face for edge in loop for face in edge.link_faces}
        normal = sum((face.normal for face in adjacent), Vector())
        texture_coordinates = {}
        if active_uv:
            for vertex in vertices:
                uv = [corner[active_uv].uv.copy() for corner in vertex.link_loops if corner.face in adjacent]
                texture_coordinates[vertex] = sum(uv, Vector((0, 0))) / len(uv)
        for face in bmesh.ops.holes_fill(surface, edges=loop, sides=len(loop))["faces"]:
            face.normal_update()
            if face.normal.dot(normal) < 0:
                face.normal_flip()
            face.smooth = True
            if active_uv:
                for corner in face.loops:
                    corner[active_uv].uv = texture_coordinates[corner.vert]
            closed += 1
    surface.to_mesh(mesh)
    surface.free()
    return closed


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE if SOURCE.exists() else ART/"Models/DanielHale_FPV.fbx"))
    bpy.context.view_layer.update()
    body=next(o for o in bpy.context.scene.objects if o.type=="MESH")
    body.data.transform(body.matrix_world)
    body.matrix_world=Matrix.Identity(4)
    body.name="Daniel Original Surface"
    image=bpy.data.images.load(str(COLOR),check_existing=True)
    image.pack()
    material=body.data.materials[0]
    material.use_nodes=True
    for node in material.node_tree.nodes:
        if node.type=="TEX_IMAGE":
            node.image=image
    arms={side:transform_arm(side,sign) for side,sign in (("L",-1),("R",1))}
    weights(body,arms)
    for vertex in body.data.vertices:
        place,_=arms["R" if vertex.co.x>0 else "L"]
        vertex.co=place(vertex.co)

    rig=bpy.data.objects.new("Daniel Rig",bpy.data.armatures.new("Daniel Skeleton"))
    bpy.context.collection.objects.link(rig)
    select(rig)
    bpy.ops.object.mode_set(mode="EDIT")
    root=rig.data.edit_bones.new("ViewmodelRoot")
    root.head,root.tail=(0,0,0),(0,0,.1)
    root.use_deform=False
    for side,(place,points) in arms.items():
        for name,(a,b,parent) in points.items():
            bone=rig.data.edit_bones.new(name)
            bone.head,bone.tail=place(a),place(b)
            bone.parent=rig.data.edit_bones[parent]
            bone.use_deform="Guide" not in name
            bone.align_roll(place((0,1,0))-place((0,0,0)))
    bpy.ops.object.mode_set(mode="OBJECT")
    body.parent=rig
    modifier=body.modifiers.new("Skin","ARMATURE")
    modifier.object=rig

    mesh=body.copy()
    mesh.data=body.data.copy()
    mesh.name=mesh.data.name="Daniel Arms"
    bpy.context.collection.objects.link(mesh)
    mesh.data.calc_loop_triangles()
    decimate=mesh.modifiers.new("Derived runtime topology","DECIMATE")
    decimate.ratio=8000/len(mesh.data.loop_triangles)
    decimate.use_collapse_triangulate=True
    select(mesh)
    bpy.ops.object.modifier_move_up(modifier=decimate.name)
    bpy.ops.object.modifier_apply(modifier=decimate.name)
    closed = close_small_surface_holes(mesh.data)
    mesh.data.calc_loop_triangles()
    assert all(v.groups for v in mesh.data.vertices)
    print("Daniel runtime",len(mesh.data.vertices),len(mesh.data.loop_triangles),"bones",len(rig.data.bones),
          "unweighted",sum(not v.groups for v in mesh.data.vertices),"closed seams",closed,flush=True)
    select(rig)
    mesh.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(ART/"Models/DanielHale_FPV_Rigged.fbx"),use_selection=True,
                             object_types={"MESH","ARMATURE"},axis_forward="-Z",axis_up="Y",
                             bake_anim=False,add_leaf_bones=False,path_mode="STRIP")
    if "--fbx-only" not in sys.argv:
        body.hide_set(True)
        bpy.context.preferences.filepaths.save_version=0
        bpy.ops.wm.save_as_mainfile(filepath=str(REFERENCE/"DanielHale_FPV.blend"),compress=True)


if __name__=="__main__":
    main()
