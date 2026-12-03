"""Rig the original textured Crane and bake a localized eye emission texture."""
import hashlib
from pathlib import Path
import struct
import sys
import zlib

import bpy
from mathutils import Matrix, Vector
import numpy as np

WORK = Path(__file__).resolve().parent
ART = WORK.parents[1] / "Assets/_Project/Art/Characters/ThomasCrane_Boss"
HEIGHT = 1.90


def select(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def skeleton():
    rig = bpy.data.objects.new("Crane Boss Armature", bpy.data.armatures.new("Crane Boss Skeleton"))
    bpy.context.collection.objects.link(rig)
    select(rig)
    bpy.ops.object.mode_set(mode='EDIT')

    def add(name, a, b, parent=None):
        bone = rig.data.edit_bones.new(name)
        bone.head, bone.tail = Vector(a)*HEIGHT, Vector(b)*HEIGHT
        if parent:
            bone.parent = rig.data.edit_bones[parent]
        else:
            bone.use_deform = False

    add("Root", (0,0,0), (0,0,.1))
    add("Hips", (0,.024,.526), (0,.024,.615), "Root")
    add("Spine", (0,.024,.615), (0,.021,.71), "Hips")
    add("Chest", (0,.021,.71), (0,.017,.803), "Spine")
    add("Neck", (0,.017,.803), (0,.002,.87), "Chest")
    add("Head", (0,.002,.87), (0,-.008,.971), "Neck")
    for side, sign in (("Left",1), ("Right",-1)):
        def mirror(point):
            x,y,z = point
            return (x*sign,y,z)

        def limb(name, a, b, parent):
            add(side+name, mirror(a), mirror(b), parent if parent in ("Hips", "Chest") else side+parent)

        shoulder = (.105,.008,.804)
        elbow = (.204,.012,.791)
        wrist = (.302,.002,.781)
        palm = (.331,-.006,.779)
        limb("Shoulder",(.024,.015,.792),shoulder,"Chest")
        limb("UpperArm",shoulder,elbow,"Shoulder")
        limb("LowerArm",elbow,wrist,"UpperArm")
        limb("Hand",wrist,palm,"LowerArm")
        for name, points in (
                ("Thumb",((.309,-.023,.772),(.323,-.036,.761),(.329,-.043,.751),(.337,-.047,.745))),
                ("Index",((.331,-.026,.777),(.350,-.032,.773),(.367,-.034,.766),(.378,-.034,.762))),
                ("Middle",((.332,-.006,.781),(.352,-.009,.779),(.368,-.010,.774),(.380,-.009,.770))),
                ("Ring",((.329,.010,.783),(.347,.013,.782),(.364,.016,.778),(.375,.017,.775))),
                ("Little",((.324,.024,.785),(.342,.028,.785),(.358,.031,.783),(.369,.032,.780)))):
            parent = "Hand"
            for label, a, b in zip(("Proximal","Intermediate","Distal"), points, points[1:]):
                limb(name+label,a,b,parent)
                parent = name+label

        hip = (.066,.024,.527)
        knee = (.103,.022,.292)
        ankle = (.110,.023,.073)
        toes = (.113,-.070,.024)
        limb("UpperLeg",hip,knee,"Hips")
        limb("LowerLeg",knee,ankle,"UpperLeg")
        limb("Foot",ankle,toes,"LowerLeg")
        limb("Toes",toes,(.115,-.119,.019),"Foot")
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def ramp(x,a,b):
    t = min(1,max(0,(x-a)/(b-a)))
    return t*t*(3-2*t)


def skin(body, rig):
    segments = {b.name: (b.head_local/HEIGHT,b.tail_local/HEIGHT)
                for b in rig.data.bones if b.use_deform}
    groups = {name: body.vertex_groups.new(name=name) for name in segments}

    def distance(p, name):
        a,b = segments[name]
        axis = b-a
        return (p-a-axis*min(1,max(0,(p-a).dot(axis)/axis.length_squared))).length

    weights = []
    for vertex in body.data.vertices:
        p = vertex.co/HEIGHT
        x,y,z = p
        side = "Left" if x >= 0 else "Right"
        x = abs(x)
        arm = tuple(side+name for name in ("Shoulder","UpperArm","LowerArm","Hand"))
        leg = tuple(side+name for name in ("UpperLeg","LowerLeg","Foot","Toes"))
        torso = ("Hips","Spine","Chest","Neck")

        if z > .876 or (z > .855 and x < .060) or (z > .824 and x < .050 and y < -.049):
            names = ("Head",)
        elif x > .302 and z > .71:
            digit = min(("Thumb","Index","Middle","Ring","Little"),
                        key=lambda d: distance(p,side+d+"Proximal"))
            names = (arm[-1],) + tuple(side+digit+joint for joint in ("Proximal","Intermediate","Distal"))
        elif x > .175 and z > .72:
            names = arm
        elif z > .821 and x < .067:
            names = ("Head", "Neck", "Chest")
        elif z > .53:
            names = torso + (arm[:3] if x > .068 and z > .736 else ())
        elif z < .12:
            names = leg[1:] if y < -.047 else leg[1:3]
        else:
            names = leg[:2] + ("Hips",)

        items = {name: 1/(distance(p,name)+.025)**6 for name in names}
        total = sum(items.values())
        items = {name: value/total for name,value in items.items()}
        if .20 < z < .53:
            # The split coat follows its adjacent leg. Its central back and waist stay with the pelvis.
            center = (1-ramp(x,.022,.095)) * ramp(y,-.015,.10)
            waist = ramp(z,.40,.54)
            anchor = max(center*.74,waist*.8)
            items = {name: value*(1-anchor) for name,value in items.items()}
            items["Hips"] += anchor
            # Keep the back of the long coat from locking to the bending calves.
            transfer = items[leg[1]] * ramp(y,.055,.110) * .80
            items[leg[1]] -= transfer
            items[leg[0]] += transfer
        weights.append(items)

    neighbors = [set() for unused in body.data.vertices]
    for edge in body.data.edges:
        a,b = edge.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    for unused in range(4):
        updated = []
        for adjacent, own in zip(neighbors, weights):
            values = {name: weight*.58 for name,weight in own.items()}
            for index in adjacent:
                for name, weight in weights[index].items():
                    values[name] = values.get(name,0)+.42*weight/len(adjacent)
            selected = sorted(values.items(),key=lambda item:-item[1])[:4]
            total = sum(weight for name,weight in selected)
            updated.append({name:weight/total for name,weight in selected})
        weights = updated
    for vertex, influences in zip(body.data.vertices, weights):
        for name,weight in influences.items():
            groups[name].add([vertex.index],weight,'REPLACE')
    body.parent = rig
    armature = body.modifiers.new("Crane Skin", 'ARMATURE')
    armature.object = rig


def soften_rear_coat(body):
    groups = {group.name: group for group in body.vertex_groups}
    pelvis = groups["Hips"]
    count = 0
    for vertex in body.data.vertices:
        x, depth, height = vertex.co / HEIGHT
        rear = ramp(depth, .049, .107)
        hem = ramp(height, .18, .27) * (1 - ramp(height, .37, .48))
        amount = rear * hem * .88
        if amount <= .001:
            continue
        side = "Left" if x >= 0 else "Right"
        donor = groups[side + "LowerLeg"]
        weights = {entry.group: entry.weight for entry in vertex.groups}
        transfer = weights.get(donor.index, 0.0) * amount
        if transfer <= .0001:
            continue
        weights[donor.index] -= transfer
        weights[pelvis.index] = weights.get(pelvis.index, 0.0) + transfer
        strongest = sorted(weights.items(), key=lambda entry: -entry[1])[:4]
        total = sum(weight for _, weight in strongest)
        for index in weights:
            body.vertex_groups[index].remove([vertex.index])
        for index, weight in strongest:
            body.vertex_groups[index].add([vertex.index], weight / total, "REPLACE")
        count += 1
    print(body.name, "rear coat vertices adjusted", count)


def export_rig(rig, lod0, lod1, path):
    select(rig)
    for lod in (lod0, lod1):
        lod.hide_set(False)
        lod.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={'ARMATURE','MESH'},
                             axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    for lod in (lod0, lod1):
        lod.hide_set(True)


def retouch_coat(source, blend, fbx):
    bpy.ops.wm.open_mainfile(filepath=source)
    rig = bpy.data.objects["Crane Boss Armature"]
    lod0 = bpy.data.objects["Crane Boss LOD0"]
    lod1 = bpy.data.objects["Crane Boss LOD1"]
    for body in (bpy.data.objects["Crane Boss High Source"], lod0, lod1):
        soften_rear_coat(body)
    export_rig(rig, lod0, lod1, fbx)
    select(rig)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=blend, compress=True)


def emission_mask(body, path, size=1024):
    """Project a small feathered ellipse at each original pupil into the existing UVs."""
    body.data.calc_loop_triangles()
    pixels = np.zeros((size,size),dtype=np.float32)
    uv = body.data.uv_layers.active.data
    for triangle in body.data.loop_triangles:
        xyz = np.array([tuple(body.data.vertices[i].co/HEIGHT) for i in triangle.vertices])
        if xyz[:,2].max() < .901 or xyz[:,2].min() > .935 or xyz[:,1].min() > -.043:
            continue
        if xyz[:,0].min() > .033 or xyz[:,0].max() < -.033:
            continue
        coords = np.array([tuple(uv[i].uv*size) for i in triangle.loops])
        lo = np.maximum(np.floor(coords.min(0)).astype(int),0)
        hi = np.minimum(np.ceil(coords.max(0)).astype(int),size-1)
        x,y = np.meshgrid(np.arange(lo[0],hi[0]+1),np.arange(lo[1],hi[1]+1))
        a,b,c = coords
        determinant = np.linalg.det(np.stack((b-a,c-a)))
        if abs(determinant) < 1e-5: continue
        u = ((x+.5-a[0])*(c[1]-a[1])-(y+.5-a[1])*(c[0]-a[0]))/determinant
        v = ((b[0]-a[0])*(y+.5-a[1])-(b[1]-a[1])*(x+.5-a[0]))/determinant
        p = xyz[0] + u[...,None]*(xyz[1]-xyz[0]) + v[...,None]*(xyz[2]-xyz[0])
        pupil = ((abs(p[...,0])-.0173)/.0052)**2 + ((p[...,2]-.917)/.0031)**2
        strength = np.clip((1-pupil)*1.7,0,1)
        strength *= (u>=-.015)&(v>=-.015)&(u+v<=1.015)&(p[...,1]<-.043)
        target = pixels[lo[1]:hi[1]+1,lo[0]:hi[0]+1]
        np.maximum(target,strength,out=target)
    count = int(np.count_nonzero(pixels>.25))
    assert count > 5, "Pupils did not project onto the source mesh."
    print("Emission mask lit texels",count)
    rows = (np.flipud(pixels)*255).astype(np.uint8)
    def chunk(name, data):
        return struct.pack(">I",len(data))+name+data+struct.pack(">I",zlib.crc32(name+data))
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b'IHDR',struct.pack(">IIBBBBB",size,size,8,0,0,0,0))+
                     chunk(b'IDAT',zlib.compress(b''.join(b'\0'+row.tobytes() for row in rows)))+chunk(b'IEND',b''))


def detail(body, name, target):
    obj = body.copy()
    obj.data = body.data.copy()
    obj.name = obj.data.name = name
    bpy.context.collection.objects.link(obj)
    obj.data.calc_loop_triangles()
    modifier = obj.modifiers.new("Derived triangle budget", 'DECIMATE')
    modifier.ratio = target/len(obj.data.loop_triangles)
    modifier.use_collapse_triangulate = True
    select(obj)
    bpy.ops.object.modifier_move_up(modifier=modifier.name)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    obj.data.calc_loop_triangles()
    assert all(v.groups for v in obj.data.vertices)
    print(name,len(obj.data.vertices),len(obj.data.loop_triangles))
    return obj


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for folder in ("Textures","Materials"):
        (ART/folder).mkdir(exist_ok=True)
    bpy.ops.import_scene.fbx(filepath=str(ART/"Models/ThomasCrane_Boss.fbx"))
    bpy.context.view_layer.update()
    body = next(obj for obj in bpy.context.scene.objects if obj.type=='MESH')
    body.name = "Crane Boss High Source"
    body.data.transform(body.matrix_world)
    body.matrix_world = Matrix.Identity(4)
    bottom = min(vert.co.z for vert in body.data.vertices)
    top = max(vert.co.z for vert in body.data.vertices)
    for vert in body.data.vertices:
        vert.co.z -= bottom
        vert.co *= HEIGHT/(top-bottom)
    images = [image for image in bpy.data.images if image.packed_file]
    png = images[0].packed_file.data
    assert all(image.packed_file.data==png for image in images)
    (ART/"Textures/Crane_Boss_BaseColor.png").write_bytes(png)
    print("Original texture",tuple(images[0].size),hashlib.sha256(png).hexdigest())
    for image in images[1:]:
        image.user_remap(images[0])
        bpy.data.images.remove(image)
    emission_mask(body,ART/"Textures/Crane_Boss_Eyes.png")
    rig = skeleton()
    skin(body,rig)
    lod0 = detail(body,"Crane Boss LOD0",17450)
    lod1 = detail(body,"Crane Boss LOD1",8800)
    for mesh in (body, lod0, lod1):
        soften_rear_coat(mesh)
    export_rig(rig, lod0, lod1, ART/"Models/ThomasCrane_Boss_Rigged.fbx")
    select(rig)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK/"ThomasCraneBoss.blend"),compress=True)
    print("Bones",len(rig.data.bones),"unweighted source vertices",sum(not v.groups for v in body.data.vertices))


if __name__ == "__main__":
    if "--retouch-coat" in sys.argv:
        retouch_coat(*sys.argv[sys.argv.index("--retouch-coat") + 1:])
    else:
        main()
