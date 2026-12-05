"""Build meter-scale mechanical FBXs and an editable production blend."""
from collections import defaultdict
from pathlib import Path
import runpy

import bmesh
import bpy
from mathutils import Matrix, Vector

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
ART = REPO / "Assets/_Project/Art/Props"
SOURCE = runpy.run_path(str(HERE / "build.py"))
ATLAS = ART / "Shared/Textures/LighthouseProps_Color.jpg"
LABELS = ART / "Shared/Textures/LighthouseProps_Labels.png"

# Output folder, target size, source axis, approximate triangle target.
SPECS = {
    "WeatheredFireAxe": ("FireAxe", .74, 2, 1850),
    "VintageMaritimeRadio": ("MaritimeRadio", .45, 0, 3800),
    "ReserveFuelJerrycan": ("FuelJerrycan", .47, 2, 1450),
    "FresnelLighthouseLens": ("FresnelBeacon", 1.80, 2, 9500),
    "EmergencyHandCrankDynamo": ("EmergencyDynamo", .99, 2, 5700),
    "ElectricalFuseBox": ("FuseBox", .50, 2, 3800),
}

PARTS = {
    "VintageMaritimeRadio": {
        "TuningKnob": (7411,), "VolumeKnob": (7460,), "PowerSwitch": (2904,), "BandSelector": (2924,),
    },
    "ReserveFuelJerrycan": {"FuelCap": (7607,), "PourOpening": (7600,)},
    "FresnelLighthouseLens": {"GlassRings": (492,), "RotationShaft": (719,), "ValveWheel": (1248,)},
    "EmergencyHandCrankDynamo": {"CrankShaft": (5740,), "CrankArm": (5290,), "Handgrip": (5309,)},
    "ElectricalFuseBox": {
        "HingedDoor": (5299, 6692, 5863, 5726, 5780, 5695),
        "FuseA": (6579,), "FuseB": (7262,), "FuseC": (6982,),
        "SwitchA": (6489,), "SwitchB": (6523,), "SwitchC": (6877,), "WarningIndicator": (7391,),
    },
}

# Pivots in original Blender world coordinates, measured at the modeled axles.
PIVOTS = {
    "HingedDoor": (.313, -.036, .172),
    "CrankShaft": (.125, -.036, .206),
    "RotationShaft": (-.290, -.005, .178),
    "ValveWheel": (-.178, -.042, .135),
}


def material(name, texture=None, color=None):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = next(node for node in mat.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    if texture:
        image = bpy.data.images.load(str(texture), check_existing=True)
        node = mat.node_tree.nodes.new("ShaderNodeTexImage")
        node.image = image
        mat.node_tree.nodes.active = node
        mat.node_tree.links.new(node.outputs["Color"], shader.inputs["Base Color"])
        if texture == LABELS:
            mat.node_tree.links.new(node.outputs["Alpha"], shader.inputs["Alpha"])
    if color:
        shader.inputs["Base Color"].default_value = color
        mat.diffuse_color = color
    shader.inputs["Roughness"].default_value = .59
    return mat


def empty(name, parent, position):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    obj.location = position
    return obj


def bounds(points):
    return (Vector([min(p[i] for p in points) for i in range(3)]),
            Vector([max(p[i] for p in points) for i in range(3)]))


def place(obj, parent, world_position):
    bpy.context.view_layer.update()
    obj.parent = parent
    obj.location = parent.matrix_world.inverted() @ world_position


def make_mesh(name, vertices, faces, mat):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.materials.append(mat)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def panel(name, parent, center, horizontal, vertical, width, height, mat, uv_box=None):
    right, up = Vector(horizontal).normalized(), Vector(vertical).normalized()
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    obj = make_mesh(name, [right * x * width / 2 + up * y * height / 2 for x, y in corners],
                    [(0, 1, 2, 3)], mat)
    place(obj, parent, center)
    if uv_box:
        left, top, right, bottom = uv_box
        layer = obj.data.uv_layers.new()
        for loop, (u, v) in zip(layer.data, [(left, bottom), (right, bottom),
                                              (right, top), (left, top)]):
            loop.uv = (u / 1024, 1 - v / 1024)
    return obj


def extract(source, name, keep, origin, scale, mat, ratio, seal):
    mesh = source.data.copy()
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in keep], context="VERTS")
    if seal:
        # These selected control islands have small backside holes.
        boundary = [edge for edge in bm.edges if edge.is_boundary]
        if boundary:
            bmesh.ops.holes_fill(bm, edges=boundary, sides=32)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    mesh.transform(Matrix.Scale(scale, 4) @ Matrix.Translation(-origin) @ source.matrix_world)
    mesh.materials[0] = mat
    mesh.name = name
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if ratio < 1:
        bpy.context.view_layer.objects.active = obj
        mod = obj.modifiers.new("Runtime reduction", "DECIMATE")
        mod.ratio = ratio
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def fit_axe_handle(point):
    # Keep the iron head intact and take 14 cm out of the wooden haft below it.
    z = point.z
    point.z -= .14 * min(1, max(0, (z - .24) / .30))
    # Taper the thick grip into the original head and preserve the butt's flare.
    fit = min(1, max(0, (z - .028) / .055), max(0, (.53 - z) / .10))
    center_x, center_y = -.137 + .262 * z, -.102 + .238 * z
    point.x += (center_x - point.x) * .32 * fit
    point.y += (center_y - point.y) * .21 * fit


def build_prop(source, name, indices, roots, islands, points, mats):
    folder, desired, axis, budget = SPECS[name]
    low, high = bounds([points[i] for i in indices])
    base = (low + high) / 2
    base.z = low.z
    if name == "FresnelLighthouseLens":
        base.x, base.y = -.290, -.005
    scale = desired / (high[axis] - low[axis])
    to_model = lambda xyz: (Vector(xyz) - base) * scale
    prop = empty(folder, None, (0, 0, 0))
    prop.empty_display_size = .04
    buckets = defaultdict(set)
    known = {roots[index]: part for part, seeds in PARTS.get(name, {}).items() for index in seeds}
    for island in dict.fromkeys(roots[index] for index in indices):
        members = islands[island]
        center = sum((points[index] for index in members), Vector()) / len(members)
        part = known.get(island, "Housing")
        if name == "FresnelLighthouseLens" and part == "Housing" and center.z > .205:
            part = "LensCage"
        if name == "ReserveFuelJerrycan" and part == "Housing" and center.z > .614 and center.x < .31:
            part = "FuelCap"
        if name == "ElectricalFuseBox" and part == "Housing" and center.x < .30:
            part = "HingedDoor"
        buckets[part].update(members)
    source_triangles = sum(len(f.vertices) - 2 for f in source.data.polygons if f.vertices[0] in indices)
    detail_pass = min(1, (budget - 100) / source_triangles)
    parts = {}

    for part, members in buckets.items():
        lo, hi = bounds([points[i] for i in members])
        pivot = Vector(PIVOTS.get(part, (lo + hi) / 2)) if part != "Housing" else base
        if part in {"LensCage", "GlassRings"}:
            pivot.x, pivot.y = -.290, -.005
        seal = part in {"TuningKnob", "VolumeKnob", "PowerSwitch", "BandSelector", "FuelCap",
                        "CrankShaft", "Handgrip", "SwitchA", "SwitchB", "SwitchC"}
        mat = mats["glass"] if part == "GlassRings" else mats["atlas"]
        obj = extract(source, part, members, pivot, scale, mat, detail_pass, seal)
        obj.parent = prop
        obj.location = to_model(pivot)
        parts[part] = obj

    def anchor(label, xyz, parent=prop):
        obj = empty(label, None, (0, 0, 0))
        obj.empty_display_size = .018
        place(obj, parent, to_model(xyz))
        return obj

    def label(part, xyz, facing, size, uv, parent=prop):
        return panel(part, parent, to_model(xyz), facing, (0, 0, 1),
                     size[0] * scale, size[1] * scale, mats["labels"], uv)

    def pointer(part, xyz, facing, height, parent=prop):
        return panel(part, parent, to_model(xyz), facing, (0, 0, 1),
                     .0035 * scale, height * scale, mats["needle"])

    if name == "WeatheredFireAxe":
        for vertex in parts["Housing"].data.vertices:
            fit_axe_handle(vertex.co)
        parts["Housing"].data.update()
        for label, height in (("MainGrip", .14), ("SupportGrip", .35)):
            point = Vector((-.137 + .262 * height, -.102 + .238 * height, height))
            fit_axe_handle(point)
            grip = empty(label, prop, point)
            grip.empty_display_size = .018
        blade = anchor("BladeQueryReference", (-.460, .081, .590))
        fit_axe_handle(blade.location)
    elif name == "VintageMaritimeRadio":
        facing = (1, .16, 0)
        label("FrequencyDial", (.053, -.075, .527), facing, (.193, .079), (0, 0, 512, 142))
        pointer("FrequencyNeedle", (.051, -.080, .527), facing, .062)
        anchor("TuningGrip", (.040, -.121, .466), parts["TuningKnob"])
        anchor("VolumeGrip", (.144, -.090, .450), parts["VolumeKnob"])
    elif name == "ReserveFuelJerrycan":
        label("FuelMarking", (.365, -.100, .546), (1, .10, 0), (.191, .070), (512, 0, 1024, 156))
        label("FuelServiceMarking", (.365, -.100, .406), (1, .10, 0), (.187, .052), (0, 438, 518, 562))
        anchor("CarryGrip", (.410, -.031, .607))
        anchor("CarrySupportGrip", (.433, -.045, .378))
        anchor("PourAnchor", (.271, -.048, .618), parts["PourOpening"])
    elif name == "FresnelLighthouseLens":
        rotor = anchor("RotatingLensAssembly", PIVOTS["RotationShaft"])
        for part in ("RotationShaft", "GlassRings", "LensCage"):
            obj = parts[part]
            bpy.context.view_layer.update()
            place(obj, rotor, obj.matrix_world.translation.copy())
        anchor("LampSource", (-.290, -.005, .286), rotor)
        anchor("ValveGrip", (-.178, -.064, .135), parts["ValveWheel"])
    elif name == "EmergencyHandCrankDynamo":
        shaft = parts["CrankShaft"]
        for part in ("CrankArm", "Handgrip"):
            bpy.context.view_layer.update()
            obj = parts[part]
            place(obj, shaft, obj.matrix_world.translation.copy())
        anchor("CrankRightGrip", (.157, -.084, .082), parts["Handgrip"])
        anchor("CrankLeftGrip", (.119, -.079, .084), parts["Handgrip"])
        label("GaugeFace", (-.095, -.041, .308), (1, 0, 0), (.068, .070), (6, 152, 246, 392))
        needle = anchor("GaugeNeedle", (-.095, -.045, .304))
        pointer("GaugePointerFace", (-.095, -.045, .318), (1, 0, 0), .026, needle)
    elif name == "ElectricalFuseBox":
        door = parts["HingedDoor"]
        anchor("DoorGrip", (.182, -.139, .179), door)
        label("DoorInscription", (.251, -.098, .180), (1, .80, 0), (.130, .157),
              (250, 241, 980, 420), door)
        for i, letter in enumerate("ABC"):
            x, y = .356 + i * .035, -.106 - i * .029
            anchor("Fuse" + letter + "Grip", (x, y, .199), parts["Fuse" + letter])
            anchor("Switch" + letter + "Grip", (x, y - .012, .117), parts["Switch" + letter])
            label("Circuit" + letter, (x, y, .247), (1, -.83, 0), (.032, .014),
                  (257 + i * 242, 161, 492 + i * 242, 229))

    bpy.ops.object.select_all(action="DESELECT")
    selected = [prop, *prop.children_recursive]
    for obj in selected:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = prop
    dest = ART / folder / "Models" / (folder + ".fbx")
    dest.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(dest), use_selection=True, object_types={"MESH", "EMPTY"},
                             bake_anim=False, path_mode="STRIP", use_custom_props=False)
    triangles = sum(len(f.vertices) - 2 for o in selected if o.type == "MESH" for f in o.data.polygons)
    vertices = sum(len(o.data.vertices) for o in selected if o.type == "MESH")
    bpy.context.view_layer.update()
    model_low, model_high = bounds([o.matrix_world @ v.co for o in selected if o.type == "MESH" for v in o.data.vertices])
    print(f"PRODUCTION {folder} {vertices} verts {triangles} tris XYZ {tuple(round(v, 3) for v in model_high-model_low)}", flush=True)
    return prop


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(REPO / SOURCE["SOURCE"]), use_image_search=False)
    source, = bpy.context.scene.objects
    positions = [source.matrix_world @ v.co for v in source.data.vertices]
    roots, islands = SOURCE["connectivity"](source.data)
    groups = SOURCE["separate_islands"](positions, roots, islands)
    mats = {
        "atlas": material("PropAtlas", ATLAS), "glass": material("PropGlass", ATLAS),
        "labels": material("PropLabels", LABELS), "needle": material("PropNeedle", color=(.6, .025, .015, 1)),
    }
    for i, (name, indices) in enumerate(groups.items()):
        prop = build_prop(source, name, set(indices), roots, islands, positions, mats)
        prop.location = (2.2 * (i % 3), 2.2 * (i // 3), 0)
    bpy.data.objects.remove(source, do_unlink=True)
    for data in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for resource in list(data):
            if resource.users == 0:
                data.remove(resource)
    for texture in bpy.data.images:
        if texture.source == "FILE":
            texture.pack()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "GameplayPropsProduction.blend"))


if __name__ == "__main__":
    main()
