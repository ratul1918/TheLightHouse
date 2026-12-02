"""Run Blender in background: blender -b --factory-startup --python tools/boatman/build.py."""
import math
from pathlib import Path
import bpy
import bmesh
from mathutils import Matrix, Vector

PROJECT = Path(__file__).resolve().parents[2]
ART = PROJECT / "Assets/_Project/Art/Characters/Boatman"
SOURCE = ART / "Models/Boatman_Base.fbx"
WORKING_FILE = Path(__file__).with_name("Boatman.blend")
HEIGHT = 1.75
FPS = 24
UP = Vector((0, 0, 1))
SEATED_ROLES = {"SittingIdle", "SittingTalking", "Pointing", "Waving"}
FERRY_SEAT = "FerrySeat"
DECK_TOP = .005
SEAT_TOP = .3625
SEAT_HALF_DEPTH = .18
SEAT_OFFSET = -.02
SEAT_YAW = math.radians(44)


def smoothstep(start, end, value):
    t = max(0, min(1, (value - start) / (end - start)))
    return t*t*(3 - 2*t)


def seat_depth(point):
    return SEAT_OFFSET + point.x * math.sin(SEAT_YAW) - point.y * math.cos(SEAT_YAW)


def positions(obj):
    return [obj.matrix_world @ vertex.co for vertex in obj.data.vertices]


def islands(mesh, vertices):
    parent = list(range(len(vertices)))

    def root(index):
        while parent[index] != index:
            parent[index] = parent[parent[index]]
            index = parent[index]
        return index

    weld = {}
    for index, point in enumerate(vertices):
        key = tuple(round(axis, 5) for axis in point)
        parent[index] = root(weld.setdefault(key, index))
    for edge in mesh.edges:
        a, b = edge.vertices
        parent[root(a)] = root(b)
    groups = {}
    for index in range(len(vertices)):
        groups.setdefault(root(index), []).append(index)
    return groups


def copy_faces(source, vertices, polygons, name):
    used = sorted({index for polygon in polygons for index in polygon.vertices})
    remap = {index: new for new, index in enumerate(used)}
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata([vertices[index] for index in used], [],
                     [[remap[index] for index in polygon.vertices] for polygon in polygons])
    mesh.update()
    for material in source.materials:
        mesh.materials.append(material)
    uv = mesh.uv_layers.new(name="UVMap")
    original = source.uv_layers.active
    for output, polygon in zip(mesh.polygons, polygons):
        output.material_index = polygon.material_index
        output.use_smooth = True
        for new, old in zip(output.loop_indices, polygon.loop_indices):
            uv.data[new].uv = original.data[old].uv
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj, used


def split_source(source):
    points = positions(source)
    groups = islands(source.data, points)
    lantern = set()
    globe = set()
    for component in groups.values():
        bounds = [(min(points[index][axis] for index in component),
                   max(points[index][axis] for index in component)) for axis in range(3)]
        if (bounds[0][1] < -.103 and bounds[1][1] < -.097 and
                bounds[2][0] > .54 and bounds[2][1] < .766):
            lantern.update(component)
            if .605 < bounds[2][0] < .61 and .666 < bounds[2][1] < .672:
                globe.update(component)
    assert lantern and globe, "Expected detached lantern and globe shells in supplied source."
    rigid_faces = [p for p in source.data.polygons if p.vertices[0] in lantern]
    body_faces = [p for p in source.data.polygons if p.vertices[0] not in lantern]
    assert all(all(index in lantern for index in p.vertices) for p in rigid_faces)
    pivot = Vector((-.156, -.144, .748)) * HEIGHT
    scaled = [point * HEIGHT for point in points]
    body, indices = copy_faces(source.data, scaled, body_faces, "Boatman Skin")
    prop, _ = copy_faces(source.data, [point - pivot for point in scaled], rigid_faces, "Boatman Lantern")
    material = prop.data.materials[0].copy()
    material.name = "Boatman Lantern Globe"
    prop.data.materials.append(material)
    for output, face in zip(prop.data.polygons, rigid_faces):
        if all(index in globe for index in face.vertices):
            output.material_index = 1
    leg_indices = set(sorted(groups.values(), key=len)[-2])
    clothing = {index for index, source_index in enumerate(indices) if source_index not in leg_indices}
    bpy.data.objects.remove(source, do_unlink=True)
    return body, prop, pivot, clothing


def skeleton(pivot):
    data = bpy.data.armatures.new("Boatman Skeleton")
    rig = bpy.data.objects.new("Boatman Armature", data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    bones = data.edit_bones

    def add(name, head, tail, parent=None, deform=True):
        bone = bones.new(name)
        bone.head = Vector(head) * HEIGHT
        bone.tail = Vector(tail) * HEIGHT
        bone.use_deform = deform
        if parent:
            bone.parent = bones[parent]

    add("Root", (0, 0, 0), (0, 0, .12), deform=False)
    add("Hips", (.013, .036, .49), (.012, .042, .60), "Root")
    add("Spine", (.012, .042, .60), (.009, .047, .70), "Hips")
    add("Chest", (.009, .047, .70), (.013, .040, .81), "Spine")
    add("Neck", (.013, .040, .81), (.019, .014, .875), "Chest")
    add("Head", (.019, .014, .875), (.022, .012, .98), "Neck")
    for side, sign in (("Left", 1), ("Right", -1)):
        shoulder = (.106 * sign, .034, .806)
        elbow = (.182, .037, .663) if sign > 0 else (-.194, -.002, .735)
        wrist = (.181, -.003, .524) if sign > 0 else (-.169, -.135, .769)
        fingers = (.171, -.020, .473) if sign > 0 else (-.158, -.163, .758)
        add(side + "Shoulder", (.029 * sign, .042, .804), shoulder, "Chest")
        add(side + "UpperArm", shoulder, elbow, side + "Shoulder")
        add(side + "LowerArm", elbow, wrist, side + "UpperArm")
        add(side + "Hand", wrist, fingers, side + "LowerArm")
        hip = (.081 * sign + .013, .038, .499)
        knee = (.103, .087, .229) if sign > 0 else (-.057, -.047, .234)
        ankle = (.107, .113, .058) if sign > 0 else (-.079, -.081, .057)
        toe = (.112, .047, .032) if sign > 0 else (-.082, -.151, .031)
        add(side + "UpperLeg", hip, knee, "Hips")
        add(side + "LowerLeg", knee, ankle, side + "UpperLeg")
        add(side + "Foot", ankle, toe, side + "LowerLeg")
        add(side + "Toes", toe, (toe[0], toe[1] - .037, toe[2]), side + "Foot")
    head = pivot / HEIGHT
    add("LanternSocket", head, head + Vector((0, 0, .05)), "RightHand", deform=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def skin(body, rig, clothing):
    groups = {b.name: body.vertex_groups.new(name=b.name) for b in rig.data.bones if b.use_deform}
    segments = {b.name: (b.head_local / HEIGHT, b.tail_local / HEIGHT)
                for b in rig.data.bones if b.use_deform}
    torso = ("Hips", "Spine", "Chest", "Neck", "Head")

    def distance(point, name):
        a, b = segments[name]
        axis = b - a
        t = max(0, min(1, (point-a).dot(axis) / axis.length_squared))
        return (point-a-axis*t).length

    coat = body.data.attributes.new("FerryCoat", 'FLOAT', 'POINT')
    for vertex in body.data.vertices:
        point = vertex.co / HEIGHT
        x,y,z = point
        side = "Left" if x > .014 else "Right"
        leg = tuple(side + n for n in ("UpperLeg", "LowerLeg", "Foot", "Toes"))
        arm = tuple(side + n for n in ("Shoulder", "UpperArm", "LowerArm", "Hand"))
        if x > .145 and -.061 < y < .042 and .437 < z < .552:
            cuff = max(0, min(1, (z-.502) / .043))
            weights = {"LeftHand": 1-cuff, "LeftLowerArm": cuff}
        elif z > .873:
            weights = {"Head": 1}
        elif z < .155:
            ankle_blend = smoothstep(.070, .153, z)
            weights = {leg[2]: 1 - ankle_blend, leg[1]: ankle_blend}
        elif z < .47 and vertex.index not in clothing:
            weights = {name: 1 / (distance(point, name) + .02)**5 for name in leg[:2]}
        elif z < .52 and vertex.index in clothing:
            follow = max(0, min(.84, (.51-z) / .31))
            follow *= .62 if y > .058 else 1
            left = max(0, min(1, (x+.047) / .124))
            weights = {"Hips": 1-follow, "LeftUpperLeg": follow*left, "RightUpperLeg": follow*(1-left)}
        else:
            candidates = torso + arm
            if (z < .58 and abs(x) < .13) or (x >= 0 and z < .76 and (y > .085 or x < .137)):
                candidates = torso
            weights = {name: 1 / (distance(point, name) + .023)**6 for name in candidates}
        if vertex.index in clothing and .14 < z < .59 and (z > .21 or weights.get("Hips", 0) > .17):
            arm_weight = sum(weights.get(name, 0) for name in arm) / sum(weights.values())
            coat.data[vertex.index].value = (1 - smoothstep(.50,.59,z)) * (1 - smoothstep(.10,.50,arm_weight))
        picked = sorted(((name, weight) for name, weight in weights.items() if weight > 0),
                        key=lambda pair: -pair[1])[:3]
        total = sum(weight for _, weight in picked)
        for name, weight in picked:
            groups[name].add([vertex.index], weight / total, 'REPLACE')
    body.parent = rig
    modifier = body.modifiers.new("Humanoid skin", 'ARMATURE')
    modifier.object = rig
    modifier.use_deform_preserve_volume = True
    return modifier


def place(rig, name, head, direction=None, rotation=None):
    bone = rig.pose.bones[name]
    rest = bone.bone.matrix_local.to_quaternion()
    if rotation is None:
        delta = (bone.bone.tail_local - bone.bone.head_local).rotation_difference(direction)
        rotation = delta @ rest
    bone.matrix = Matrix.Translation(head) @ rotation.to_matrix().to_4x4()
    bpy.context.view_layer.update()


def tail(rig, name):
    return rig.pose.bones[name].tail.copy()


def make_t_pose(body, rig, modifier):
    originals = {bone.name: bone.matrix_local.copy() for bone in rig.data.bones}
    for side, sign in (("Left", 1), ("Right", -1)):
        lateral = Vector((sign, 0, 0))
        for child, parent in zip(("UpperArm", "LowerArm", "Hand"), ("Shoulder", "UpperArm", "LowerArm")):
            place(rig, side+child, tail(rig, side+parent), lateral)
        leg_pos = rig.data.bones[side+"UpperLeg"].head_local.copy()
        leg_pos.z = rig.data.bones["Hips"].head_local.z
        place(rig, side+"UpperLeg", leg_pos, -UP)
        place(rig, side+"LowerLeg", tail(rig, side+"UpperLeg"), -UP)
        place(rig, side+"Foot", tail(rig, side+"LowerLeg"), Vector((0,-1,-.28)))
        place(rig, side+"Toes", tail(rig, side+"Foot"), Vector((0,-1,0)))
    new_right = rig.pose.bones["RightHand"].matrix
    socket = new_right @ originals["RightHand"].inverted() @ originals["LanternSocket"]
    place(rig, "LanternSocket", socket.translation, rotation=socket.to_quaternion())

    bpy.context.view_layer.objects.active = body
    bpy.ops.object.modifier_apply(modifier=modifier.name)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')
    bpy.ops.pose.armature_apply(selected=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    modifier = body.modifiers.new("Humanoid skin", 'ARMATURE')
    modifier.object = rig
    modifier.use_deform_preserve_volume = False

    bottom = min(vertex.co.z for vertex in body.data.vertices)
    for vertex in body.data.vertices:
        vertex.co.z -= bottom
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for bone in rig.data.edit_bones:
        bone.head.z -= bottom
        bone.tail.z -= bottom
    bpy.ops.object.mode_set(mode='OBJECT')
    return originals


def limb(rig, first, second, joint, goal, pole):
    a = rig.data.bones[first].length
    b = rig.data.bones[second].length
    axis = (goal - joint).normalized()
    distance = max(abs(a-b)+.001, min(a+b-.002, (goal-joint).length))
    goal = joint + axis * distance
    along = (a*a - b*b + distance*distance) / (2*distance)
    plane = (pole - axis * pole.dot(axis)).normalized()
    middle = joint + axis*along + plane*math.sqrt(max(0, a*a-along*along))
    place(rig, first, joint, middle-joint)
    place(rig, second, middle, goal-middle)
    return tail(rig, second)


ROLES = {
    "Idle": 5, "Walk": 2.5, "LookAround": 5, "Talking": 3.75, "Pointing": 3.25,
    "SittingIdle": 5, "SittingTalking": 3.75, "LanternHold": 5, "LanternWalk": 3, "Waving": 3,
}


def sole_heights(body):
    heights = {}
    for side in ("Left", "Right"):
        group = body.vertex_groups[side+"Foot"].index
        heights[side] = min(v.co.z for v in body.data.vertices if
                            any(g.group == group and g.weight > .98 for g in v.groups))
    return heights


def foot_cycle(phase):
    stance = .60
    if phase <= stance:
        return -.145 + .29 * phase / stance, 0
    swing = (phase - stance) / (1 - stance)
    return .145 * math.cos(math.pi * swing), .075 * math.sin(math.pi * swing)**2


def animate_pose(rig, originals, soles, role, u):
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    angle = math.tau*u
    wave = math.sin(angle)
    ease = math.sin(math.pi*u)**2
    sitting = role in SEATED_ROLES
    walking = role in {"Walk", "LanternWalk"}
    hips = rig.pose.bones["Hips"]
    hips.location = hips.bone.matrix_local.to_3x3().inverted() @ Vector((
        .009 * wave, .045 if sitting else 0, -.43 if sitting else (-.086 + .008*math.cos(2*angle) if walking else -.052+.004*wave)))
    bpy.context.view_layer.update()
    head = rig.pose.bones["Head"]
    head.rotation_mode = 'XYZ'
    nod = .033*wave if "Talking" in role else .011*wave
    head.rotation_euler.z = nod
    head.rotation_euler.y = (.35*wave*ease if role == "LookAround" else .064*wave)
    for side, sign, phase in (("Left",1,u%1), ("Right",-1,(u+.5)%1)):
        hip = rig.pose.bones[side+"UpperLeg"].head.copy()
        rest_ankle = rig.data.bones[side+"Foot"].head_local
        stride, lift = foot_cycle(phase) if walking else (0, 0)
        z = rest_ankle.z - soles[side] + DECK_TOP + .001 + lift
        y = -.425 if sitting else stride + .006*sign
        ankle = limb(rig, side+"UpperLeg", side+"LowerLeg", hip,
                     Vector((rest_ankle.x, y, z)), Vector((0,-1,0)))
        place(rig, side+"Foot", ankle, Vector((0,-1,-.28)))
        place(rig, side+"Toes", tail(rig, side+"Foot"), Vector((0,-1,0)))

        shoulder = rig.pose.bones[side+"UpperArm"].head.copy()
        if sign < 0:
            if sitting or role.startswith("Lantern"):
                wrist = Vector((-.29, -.225 + .025*wave, (1.04 if sitting else 1.18) + .018*wave))
            else:
                wrist = Vector((-.36, -.025 - (.09*wave if walking else 0), .85 + .012*wave))
            pole = Vector((-.95,.15,-.45))
        else:
            wrist = Vector((.34, -.30 if sitting else -.032 + (.10*wave if walking else 0), .62 if sitting else .88))
            if "Talking" in role:
                wrist += Vector((.025,-.055,.065)) * (.5 + .5*wave)
            if role == "Pointing":
                wrist = wrist.lerp(Vector((.45,-.42,.90)), ease)
            if role == "Waving":
                wrist = wrist.lerp(Vector((.46,-.29,1.02+.03*math.sin(3*angle))), ease)
            pole = Vector((.85,.22,-.7))
        hand = limb(rig, side+"UpperArm", side+"LowerArm", shoulder, wrist, pole)
        hand_rotation = originals[side+"Hand"].to_quaternion()
        if sign > 0 and role in {"Pointing", "Waving"}:
            rest = rig.data.bones[side+"Hand"].matrix_local.to_quaternion()
            target = Vector((.5,-.8,.15 if role == "Pointing" else .75)).normalized()
            aim = (rest @ Vector((0,1,0))).rotation_difference(target) @ rest
            hand_rotation = hand_rotation.slerp(aim, .72*ease)
        place(rig, side+"Hand", hand, rotation=hand_rotation)


def seal_cuff_edges(mesh, edges, influence):
    uv = mesh.loops.layers.uv.active
    total = 0
    for arm in (False, True):
        candidates = {edge for edge in edges if edge.is_valid and edge.is_boundary and
                      all((influence[vert] > .5) == arm for vert in edge.verts)}
        while candidates:
            edge = candidates.pop()
            ring = [edge]
            queue = list(edge.verts)
            seen = set(queue)
            while queue:
                vert = queue.pop()
                for current in vert.link_edges:
                    if current not in candidates:
                        continue
                    candidates.remove(current)
                    ring.append(current)
                    for other in current.verts:
                        if other not in seen:
                            seen.add(other)
                            queue.append(other)
            ends = [v for v in seen if sum(v in e.verts for e in ring) == 1]
            if len(seen) < 3 or len(ends) not in (0, 2):
                continue
            if ends:
                closure = mesh.edges.get(ends) or mesh.edges.new(ends)
                ring.append(closure)
            sample = [loop[uv].uv.copy() for e in ring for loop in e.link_loops]
            if not sample:
                continue
            # Reuse a compact patch of the adjacent source UVs for the dark return surface.
            center_uv = min(sample, key=lambda coord: sum((coord-other).length_squared for other in sample))
            center = sum((v.co for v in seen), Vector()) / len(seen)
            for face in bmesh.ops.holes_fill(mesh, edges=ring, sides=0)["faces"]:
                face.smooth = True
                for loop in face.loops:
                    offset = loop.vert.co - center
                    loop[uv].uv = center_uv + Vector((offset.x, offset.z)) * .035
                total += 1
    return total


def finish_cuff_lining(mesh, edges, influence, rig):
    exposed = [edge for edge in edges if edge.is_valid and edge.is_boundary]
    deform = mesh.verts.layers.deform.verify()
    uv = mesh.loops.layers.uv.active
    inside = {}
    sleeve = [rig.data.bones[name] for name in ("LeftUpperArm", "LeftLowerArm", "LeftHand")]

    def axis_point(point):
        centers = []
        for bone in sleeve:
            axis = bone.tail_local-bone.head_local
            fraction = max(0, min(1, (point-bone.head_local).dot(axis)/axis.length_squared))
            centers.append(bone.head_local + axis*fraction)
        return min(centers, key=lambda v: (point-v).length_squared)

    affected = {vertex for edge in edges if edge.is_valid for vertex in edge.verts}
    sleeve_vertices = {vertex for vertex in affected if influence[vertex] > .60}
    for vertex in sleeve_vertices:
        center = axis_point(vertex.co)
        radial = vertex.co-center
        if radial.length > .083:
            vertex.co = center + radial.normalized()*.083

    for edge in exposed:
        border = edge.link_loops[0]
        a, b = border.vert, border.link_loop_next.vert
        for vertex in (a, b):
            if vertex in inside:
                continue
            inward = axis_point(vertex.co) if vertex in sleeve_vertices else Vector((.06,.065,vertex.co.z))
            back = mesh.verts.new(vertex.co.lerp(inward, .24))
            for index, weight in vertex[deform].items():
                back[deform][index] = weight
            for layer in mesh.verts.layers.float.values():
                back[layer] = vertex[layer]
            inside[vertex] = back
        panel = mesh.faces.new((b, a, inside[a], inside[b]))
        panel.smooth = True
        uv_a, uv_b = border[uv].uv.copy(), border.link_loop_next[uv].uv.copy()
        tuck = Vector((.001,.001))
        for loop, coord in zip(panel.loops, (uv_b,uv_a,uv_a+tuck,uv_b+tuck)):
            loop[uv].uv = coord
    return len(exposed)


def release_fused_cuff(body, rig, originals, soles, reference):
    # The source attached a patch of lower coat to the free hand. Release
    # bridge faces only where the wrist and coat separate in the gesture.
    animate_pose(rig, originals, soles, "Waving", .5)
    evaluated = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    posed = [vertex.co.copy() for vertex in evaluated.data.vertices]
    arm = {body.vertex_groups[name].index for name in ("LeftHand", "LeftLowerArm", "LeftUpperArm")}
    influence = [sum(group.weight for group in vertex.groups if group.group in arm)
                 for vertex in body.data.vertices]
    bridge = []
    for face in body.data.polygons:
        ids = list(face.vertices)
        if not all(reference[i].x > .102*HEIGHT and .36*HEIGHT < reference[i].z < .69*HEIGHT for i in ids):
            continue
        if any((posed[a]-posed[b]).length - (reference[a]-reference[b]).length > .16
               and min(influence[a], influence[b]) < .26 and max(influence[a], influence[b]) > .54
               for a, b in zip(ids, ids[1:]+ids[:1])):
            bridge.append(face.index)
    mesh = bmesh.new()
    mesh.from_mesh(body.data)
    mesh.faces.ensure_lookup_table()
    mesh.verts.ensure_lookup_table()
    influence_by_vertex = {vert: influence[vert.index] for vert in mesh.verts}
    removed = [mesh.faces[i] for i in bridge]
    seam = {edge for face in removed for edge in face.edges}
    bmesh.ops.delete(mesh, geom=removed, context='FACES')
    before = sum(edge.is_valid and edge.is_boundary for edge in seam)
    sealed = seal_cuff_edges(mesh, seam, influence_by_vertex)
    lined = finish_cuff_lining(mesh, seam, influence_by_vertex, rig)
    after = sum(edge.is_valid and edge.is_boundary for edge in seam)
    mesh.normal_update()
    mesh.to_mesh(body.data)
    mesh.free()
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    print("Cuff bridges removed:", len(bridge), "caps:", sealed, "lining panels:", lined,
          "exposed source edges:", before, "to", after)
    assert after == 0, "The exposed cuff seam must be closed before export."


def add_seated_coat(body, rig, originals, soles):
    body.shape_key_add(name="Basis")
    shape = body.shape_key_add(name=FERRY_SEAT)
    animate_pose(rig, originals, soles, "SittingIdle", .25)
    matrices = {group.index: rig.pose.bones[group.name].matrix @
                rig.data.bones[group.name].matrix_local.inverted()
                for group in body.vertex_groups}
    garment = body.data.attributes["FerryCoat"].data
    body.data.calc_loop_triangles()
    panel_indices = {index for face in body.data.loop_triangles
                     if sum(garment[i].value > .1 for i in face.vertices) >= 2
                     for index in face.vertices}
    # Include the sewn edge and loose trim along the identified cloth panels.
    panel_indices = panel_indices | {i for edge in body.data.edges
                                    if any(v in panel_indices for v in edge.vertices)
                                    for i in edge.vertices}
    raised = 0
    for vertex in body.data.vertices:
        if vertex.index not in panel_indices:
            continue
        transform = sum((matrices[g.group]*g.weight for g in vertex.groups), Matrix(((0,0,0,0),)*4))
        point = transform @ vertex.co
        depth = abs(seat_depth(point))
        bench = 1 - smoothstep(SEAT_HALF_DEPTH+.185, SEAT_HALF_DEPTH+.32, depth)
        clearance = max(.033, (SEAT_TOP+.048)*bench)
        if point.z >= clearance:
            continue
        point.z = clearance
        shape.data[vertex.index].co = transform.inverted() @ point
        raised += 1
    driver = shape.driver_add("value").driver
    driver.type = 'AVERAGE'
    variable = driver.variables.new()
    variable.type = 'SINGLE_PROP'
    variable.targets[0].id = rig
    variable.targets[0].data_path = '["FerrySeat"]'
    rig[FERRY_SEAT] = 0.0
    for bone in rig.pose.bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    print("Ferry-seat coat corrective vertices:", raised)


def create_action(rig, originals, soles, role, duration):
    label = "Boatman_" + role
    action = bpy.data.actions.new(label)
    action.use_fake_user = True
    rig.animation_data_create().action = action
    last = round(duration * FPS) + 1
    rig[FERRY_SEAT] = float(role in SEATED_ROLES)
    for frame in (1,last):
        rig.keyframe_insert('["FerrySeat"]', frame=frame, group="Wardrobe")
    frames = sorted(set(range(1,last+1,3)) | {last})
    for frame in frames:
        bpy.context.scene.frame_set(frame)
        animate_pose(rig, originals, soles, role, (frame-1)/(last-1))
        for bone in rig.pose.bones:
            if bone.name in {"Root", "LanternSocket"}:
                continue
            bone.keyframe_insert("location", frame=frame, group=bone.name)
            bone.keyframe_insert("rotation_euler" if bone.rotation_mode == 'XYZ' else "rotation_quaternion",
                                 frame=frame, group=bone.name)
    channelbag = action.layers[0].strips[0].channelbag(action.slots[0])
    for curve in channelbag.fcurves:
        for key in curve.keyframe_points:
            key.handle_left_type = key.handle_right_type = 'AUTO_CLAMPED'
    return action, last


def export(path, objects, animation=False):
    bpy.ops.object.select_all(action='DESELECT')
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True,
                             object_types={'ARMATURE','MESH'}, axis_forward='-Z', axis_up='Y',
                             add_leaf_bones=False, use_mesh_modifiers=False, bake_anim=animation, bake_anim_use_all_bones=True,
                             bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                             bake_anim_simplify_factor=.01, path_mode='STRIP')


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    for folder in ("Models", "Animations", "Materials", "Props", "Textures"):
        (ART / folder).mkdir(exist_ok=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE))
    scene.render.fps = FPS
    scene.render.fps_base = 1
    bpy.context.view_layer.update()
    source = next(obj for obj in bpy.data.objects if obj.type == 'MESH')
    embedded = [image for image in bpy.data.images if image.packed_file]
    texture = embedded[0]
    pixels = texture.packed_file.data
    (ART / "Textures/Boatman_Tripo_BaseColor.png").write_bytes(pixels)
    for duplicate in embedded[1:]:
        if duplicate.packed_file.data == pixels:
            duplicate.user_remap(texture)
            bpy.data.images.remove(duplicate)
    body, prop, pivot, clothing = split_source(source)
    rig = skeleton(pivot)
    reference = [vertex.co.copy() for vertex in body.data.vertices]
    modifier = skin(body, rig, clothing)
    originals = make_t_pose(body, rig, modifier)
    soles = sole_heights(body)
    release_fused_cuff(body, rig, originals, soles, reference)
    add_seated_coat(body, rig, originals, soles)
    export(ART / "Models/Boatman_Rigged.fbx", [rig, body])
    export(ART / "Props/Boatman_Lantern.fbx", [prop])

    for role, duration in ROLES.items():
        action, last = create_action(rig, originals, soles, role, duration)
        scene.frame_start, scene.frame_end = 1, last
        scene.frame_set(1)
        export(ART / ("Animations/" + action.name + ".fbx"), [rig], True)
        rig.animation_data.action = None

    socket = rig.pose.bones["LanternSocket"]
    prop.parent = rig
    prop.parent_type = 'BONE'
    prop.parent_bone = socket.name
    prop.matrix_parent_inverse = Matrix.Translation(Vector((0, -socket.length, 0)))
    prop.matrix_basis = Matrix.Rotation(-math.pi/2, 4, 'X')
    rig.animation_data.action = bpy.data.actions["Boatman_LanternHold"]
    scene.frame_start, scene.frame_end = 1, 121
    scene.frame_set(1)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(WORKING_FILE), compress=True)
    for item in (body, prop):
        item.data.calc_loop_triangles()
        print(item.name, len(item.data.vertices), len(item.data.loop_triangles), len(item.data.materials))
    print("Rig:", len(rig.data.bones), "bones, unweighted verts:",
          sum(not vertex.groups for vertex in body.data.vertices))


if __name__ == "__main__":
    main()
