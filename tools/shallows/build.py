"""Build the local Shallows source, shared skeleton, LODs and submerge take."""
import hashlib
from pathlib import Path
import math

import bpy
from mathutils import Matrix, Vector

WORK = Path(__file__).resolve().parent
ART = WORK.parents[1] / "Assets/_Project/Art/Characters/Drowned_Shallows"
SOURCE = ART / "Models/Drowned_Shallows.fbx"
HEIGHT = 1.85


def clamp(value, low=0.0, high=1.0):
    return max(low, min(high, value))


def selected(obj):
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj


def skeleton():
    armature = bpy.data.armatures.new("Shallows Skeleton")
    rig = bpy.data.objects.new("Shallows Armature", armature)
    bpy.context.collection.objects.link(rig)
    selected(rig)
    bpy.ops.object.mode_set(mode='EDIT')

    def add(name, head, tail, parent=None):
        bone = armature.edit_bones.new(name)
        bone.head = Vector(head)*HEIGHT
        bone.tail = Vector(tail)*HEIGHT
        if parent:
            bone.parent = armature.edit_bones[parent]
        else:
            bone.use_deform = False

    add("Root", (0,0,0), (0,0,.1))
    add("Hips", (0,.026,.524), (0,.026,.609), "Root")
    add("Spine", (0,.026,.609), (0,.030,.712), "Hips")
    add("Chest", (0,.030,.712), (0,.026,.812), "Spine")
    add("Neck", (0,.026,.812), (0,-.001,.897), "Chest")
    add("Head", (0,-.001,.897), (0,-.018,.989), "Neck")

    for side, sign in (("Left", 1), ("Right", -1)):
        def mirror(x,y,z):
            return x*sign,y,z

        shoulder = mirror(.092,.032,.836)
        elbow = mirror(.164,.020,.689)
        wrist = mirror(.232,-.007,.555)
        hand = mirror(.247,-.011,.504)
        add(side+"Shoulder", mirror(.024,.026,.825), shoulder, "Chest")
        add(side+"UpperArm", shoulder, elbow, side+"Shoulder")
        add(side+"LowerArm", elbow, wrist, side+"UpperArm")
        add(side+"Hand", wrist, hand, side+"LowerArm")
        for digit, knuckle, mid, distal, tip in (
                ("Thumb", (.232,-.014,.527), (.226,-.029,.507), (.224,-.035,.490), (.223,-.036,.479)),
                ("Index", (.250,-.026,.501), (.259,-.030,.479), (.260,-.035,.457), (.257,-.040,.447))):
            parent = side+"Hand"
            for suffix, a, b in zip(("Proximal", "Intermediate", "Distal"),
                                    (knuckle, mid, distal), (mid, distal, tip)):
                name = side+digit+suffix
                add(name, mirror(*a), mirror(*b), parent)
                parent = name

        hip = mirror(.059,.025,.526)
        knee = mirror(.066,.039,.289)
        ankle = mirror(.082,.046,.074)
        toe = mirror(.087,-.051,.027)
        add(side+"UpperLeg", hip, knee, "Hips")
        add(side+"LowerLeg", knee, ankle, side+"UpperLeg")
        add(side+"Foot", ankle, toe, side+"LowerLeg")
        add(side+"Toes", toe, mirror(.087,-.088,.026), side+"Foot")
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def skin(body, rig):
    bones = [bone for bone in rig.data.bones if bone.use_deform]
    groups = {bone.name: body.vertex_groups.new(name=bone.name) for bone in bones}
    segments = {bone.name: (bone.head_local/HEIGHT,bone.tail_local/HEIGHT) for bone in bones}
    core = ("Hips","Spine","Chest","Neck","Head")

    def distance(point, name):
        base, tip = segments[name]
        axis = tip-base
        return (point-base-axis*clamp((point-base).dot(axis)/axis.length_squared)).length

    def influences(point, names):
        scores = {name: 1.0/(distance(point,name)+.032)**5 for name in names}
        total = sum(scores.values())
        return {name: value/total for name,value in scores.items()}

    weights_by_vertex = []
    for vertex in body.data.vertices:
        point = vertex.co/HEIGHT
        x,y,z = point
        x = abs(x)
        side = "Left" if point.x >= 0 else "Right"
        arm = tuple(side+n for n in ("Shoulder","UpperArm","LowerArm","Hand"))
        leg = tuple(side+n for n in ("UpperLeg","LowerLeg","Foot","Toes"))
        if z > .865:
            candidates = ("Head","Neck") if z < .897 else ("Head",)
        elif x > .16 and .38 < z < .55:
            candidates = arm[-2:]
            if x > .211 and z < .538:
                digits = ("Thumb", "Index")
                names = {digit: tuple(name for name in segments if name.startswith(side+digit))
                         for digit in digits}
                closest = min(digits, key=lambda digit: min(distance(point, bone) for bone in names[digit]))
                candidates += names[closest]
        elif z < .132:
            foot = leg[2]
            ankle = clamp((z-.064)/.064)
            if y < -.060 and z < .047:
                weights_by_vertex.append({leg[3]: .65, foot: .35})
                continue
            if ankle < 1:
                weights_by_vertex.append({foot: 1-ankle, leg[1]: ankle})
                continue
            candidates = leg[1:3]
        elif z < .475:
            candidates = leg[:2] + (("Hips",) if z > .385 else ())
        elif z < .61:
            candidates = leg[:1] + core[:3]
        else:
            candidates = core

        values = influences(point, candidates)
        if .55 <= z <= .865:
            # Separate the hanging sleeves from the coat even where both sit near the same joint.
            sleeve_edge = max(.082, .158 - (z-.59)*.36)
            sleeve = clamp((x-sleeve_edge+.026)/.057)
            sleeve = sleeve*sleeve*(3-2*sleeve)
            if sleeve > 0:
                values = {name: value*(1-sleeve) for name,value in values.items()}
                values.update({name: value*sleeve for name,value in influences(point, arm).items()})
        if .34 < z < .57 and x < .06:
            # The torn strips at the center of the pelvis span both legs.
            pin = 1 - clamp((x-.018)/.042)
            values = {name: weight*(1-pin) for name,weight in values.items()}
            values["Hips"] = values.get("Hips", 0) + pin
        weights_by_vertex.append(values)

    # Diffuse weight discontinuities across connected sleeve and finger triangles.
    neighbors = [set() for _ in body.data.vertices]
    for edge in body.data.edges:
        a,b = edge.vertices
        neighbors[a].add(b)
        neighbors[b].add(a)
    for _ in range(7):
        blended = []
        for adjacent, current in zip(neighbors, weights_by_vertex):
            values = {name: weight*.49 for name, weight in current.items()}
            for index in adjacent:
                for name, weight in weights_by_vertex[index].items():
                    values[name] = values.get(name, 0) + .51*weight/len(adjacent)
            strongest = sorted(values.items(), key=lambda item: -item[1])[:6]
            total = sum(weight for _,weight in strongest)
            blended.append({name: weight/total for name,weight in strongest if weight > 0})
        weights_by_vertex = blended
    for vertex, values in zip(body.data.vertices, weights_by_vertex):
        for name,weight in values.items():
            groups[name].add([vertex.index],weight,'REPLACE')
    body.parent = rig
    modifier = body.modifiers.new("Humanoid skin", 'ARMATURE')
    modifier.object = rig
    modifier.use_deform_preserve_volume = True
    return modifier


def pose_bone(rig, name, head, direction):
    bone = rig.pose.bones[name]
    delta = (bone.bone.tail_local-bone.bone.head_local).rotation_difference(direction)
    rotation = delta @ bone.bone.matrix_local.to_quaternion()
    bone.matrix = Matrix.Translation(head) @ rotation.to_matrix().to_4x4()
    bpy.context.view_layer.update()


def bind_t_pose(body, rig, modifier):
    for side, sign in (("Left",1),("Right",-1)):
        direction = Vector((sign,0,0))
        for segment, parent in (("UpperArm","Shoulder"),("LowerArm","UpperArm"),("Hand","LowerArm")):
            pose_bone(rig,side+segment,rig.pose.bones[side+parent].tail,direction)
        upper = rig.pose.bones[side+"UpperLeg"]
        pose_bone(rig,side+"UpperLeg",upper.head.copy(),Vector((0,0,-1)))
        pose_bone(rig,side+"LowerLeg",upper.tail.copy(),Vector((0,0,-1)))
        pose_bone(rig,side+"Foot",rig.pose.bones[side+"LowerLeg"].tail,Vector((0,-1,-.36)))
        pose_bone(rig,side+"Toes",rig.pose.bones[side+"Foot"].tail,Vector((0,-1,0)))
    selected(body)
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    selected(rig)
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    lowest = min(vertex.co.z for vertex in body.data.vertices)
    highest = max(vertex.co.z for vertex in body.data.vertices)
    factor = HEIGHT/(highest-lowest)

    def normalize(v):
        return Vector((v.x,v.y,v.z-lowest))*factor

    for vertex in body.data.vertices:
        vertex.co = normalize(vertex.co)
    bpy.ops.object.mode_set(mode='EDIT')
    for bone in rig.data.edit_bones:
        bone.head, bone.tail = normalize(bone.head), normalize(bone.tail)
    bpy.ops.object.mode_set(mode='OBJECT')
    modifier = body.modifiers.new("Humanoid skin", 'ARMATURE')
    modifier.object = rig


def detail_level(body, name, target):
    lod = body.copy()
    lod.name = name
    lod.data = body.data.copy()
    lod.data.name = name
    bpy.context.collection.objects.link(lod)
    lod.data.calc_loop_triangles()
    reduction = lod.modifiers.new("Derived runtime topology", 'DECIMATE')
    reduction.ratio = min(1, target/len(lod.data.loop_triangles))
    reduction.use_collapse_triangulate = True
    selected(lod)
    bpy.ops.object.modifier_move_up(modifier=reduction.name)
    bpy.ops.object.modifier_apply(modifier=reduction.name)
    lod.data.calc_loop_triangles()
    assert all(vertex.groups for vertex in lod.data.vertices), f"Unweighted vertex in {name}."
    print(name, len(lod.data.vertices), len(lod.data.loop_triangles), flush=True)
    return lod


def export(path, objects, animation=False):
    selected(objects[0])
    for obj in objects[1:]:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True,
        object_types={'ARMATURE','MESH'}, axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, bake_anim=animation, bake_anim_use_all_bones=True,
        bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=.04, path_mode='STRIP')


def submerge(rig):
    scene = bpy.context.scene
    action = bpy.data.actions.new("Shallows_Submerge")
    action.use_fake_user = True
    rig.animation_data_create().action = action
    for frame in (1, 21, 61):
        scene.frame_set(frame)
        for bone in rig.pose.bones:
            bone.matrix_basis = Matrix.Identity(4)
        bpy.context.view_layer.update()
        fraction = (frame-1)/60
        for side,sign in (("Left",1),("Right",-1)):
            for segment,parent in (("UpperArm","Shoulder"),("LowerArm","UpperArm"),("Hand","LowerArm")):
                pose_bone(rig,side+segment,rig.pose.bones[side+parent].tail,
                          Vector((sign*.20, -.07, -1)))
        for name in ("Chest","Neck","Head"):
            bone = rig.pose.bones[name]
            bone.rotation_mode = 'XYZ'
            bone.rotation_euler.x = .07*fraction
        for name in ("LeftUpperArm","RightUpperArm","LeftLowerArm","RightLowerArm","LeftHand","RightHand",
                     "Chest","Neck","Head"):
            bone = rig.pose.bones[name]
            bone.keyframe_insert("location",frame=frame,group=name)
            bone.keyframe_insert("rotation_euler" if bone.rotation_mode == 'XYZ' else "rotation_quaternion",
                                  frame=frame,group=name)
    scene.frame_start,scene.frame_end = 1,61
    scene.frame_set(1)
    export(ART/"Animations/Shallows_Submerge.fbx",[rig],True)
    rig.animation_data.action = None
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for folder in ("Models","Animations","Textures","Materials"):
        (ART/folder).mkdir(exist_ok=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE))
    bpy.context.scene.render.fps = 30
    bpy.context.scene.render.fps_base = 1
    bpy.context.view_layer.update()
    body = next(obj for obj in bpy.data.objects if obj.type == 'MESH')
    body.name = "Shallows High Source"
    body.data.calc_loop_triangles()
    print("Original mesh",len(body.data.vertices),len(body.data.loop_triangles),
          "materials",len(body.data.materials),"UV sets",len(body.data.uv_layers),flush=True)
    # Rebind the supplied relaxed pose to the shared game skeleton used by the submerge take.
    matrix = body.matrix_world.copy()
    body.parent = None
    body.matrix_world = matrix
    body.modifiers.clear()
    body.vertex_groups.clear()
    for armature in [o for o in bpy.context.scene.objects if o.type == 'ARMATURE']:
        bpy.data.objects.remove(armature, do_unlink=True)
    atlas = bpy.data.images.load(str(ART/"Textures/Shallows_Tripo_BaseColor.jpg"))
    atlas.pack()
    print("Albedo", tuple(atlas.size), hashlib.sha256(atlas.packed_file.data).hexdigest())
    material = bpy.data.materials.new("Brine")
    material.use_nodes = True
    nodes = material.node_tree.nodes
    texture = nodes.new('ShaderNodeTexImage')
    texture.image = atlas
    material.node_tree.links.new(texture.outputs[0],nodes.get('Principled BSDF').inputs['Base Color'])
    body.data.materials.clear()
    body.data.materials.append(material)

    body.data.transform(body.matrix_world)
    body.matrix_world = Matrix.Identity(4)
    bottom = min(v.co.z for v in body.data.vertices)
    for vertex in body.data.vertices:
        vertex.co.z -= bottom
        vertex.co *= HEIGHT
    rig = skeleton()
    modifier = skin(body,rig)
    original_edges = [(body.data.vertices[a].co - body.data.vertices[b].co).length
                      for a,b in (edge.vertices for edge in body.data.edges)]
    bind_t_pose(body,rig,modifier)
    edge_stretch = max((body.data.vertices[a].co - body.data.vertices[b].co).length-before
                       for (a,b),before in zip((edge.vertices for edge in body.data.edges), original_edges))
    print(f"Maximum edge growth during bind: {edge_stretch:.3f} m", flush=True)
    assert edge_stretch < .13, "Check skin isolation before exporting the T-pose."
    lod0 = detail_level(body,"Shallows LOD0",4890)
    lod1 = detail_level(body,"Shallows LOD1",2220)
    export(ART/"Models/Shallows_Rigged.fbx",[rig,lod0,lod1])
    submerge(rig)
    lod0.hide_set(True)
    lod1.hide_set(True)
    selected(rig)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(WORK/"Shallows.blend"), compress=True)
    print("Bones",len(rig.data.bones),"unweighted",sum(not v.groups for v in body.data.vertices),flush=True)


if __name__ == "__main__":
    main()
