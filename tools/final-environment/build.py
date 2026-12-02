"""Build the editable Harrow Rock environment modules and their Unity FBX exports."""
import math
from pathlib import Path
from random import Random

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "Assets/_Project/Art/FinalEnvironment/Models"
OUTPUT.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.scene.unit_settings.system = "METRIC"


def finish(obj, name, material=None, bevel=0):
    obj.name = name
    if material:
        obj.data.materials.append(material)
    if bevel:
        modifier = obj.modifiers.new("Worn edges", "BEVEL")
        modifier.width = bevel
        modifier.segments = 2
        modifier = obj.modifiers.new("Weighted face normals", "WEIGHTED_NORMAL")
        modifier.keep_sharp = True
    return obj


def box(name, center, dimensions, material=None, bevel=.015):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    obj = bpy.context.object
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(obj, name, material, bevel)


def cylinder(name, start, end, radius, material, sides=16):
    a, b = Vector(start), Vector(end)
    axis = b - a
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=axis.length, location=(a + b) / 2)
    obj = bpy.context.object
    obj.rotation_euler = axis.to_track_quat("Z", "Y").to_euler()
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    return finish(obj, name, material)


def pipe(name, points, radius, material):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.bevel_depth = radius
    curve.bevel_resolution = 2
    curve.resolution_u = 5
    spline = curve.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for point, coordinate in zip(spline.bezier_points, points):
        point.co = coordinate
        point.handle_left_type = point.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.convert(target="MESH")
    obj.data.materials.append(material)


def material(name, color, metallic, roughness):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    return mat


def export(name, objects):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(OUTPUT / (name + ".fbx")), use_selection=True,
                             object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
                             bake_anim=False, add_leaf_bones=False, mesh_smooth_type="OFF")


def generator():
    enamel = material("Diesel Enamel", (.16, .21, .17), .25, .65)
    iron = material("Diesel Iron", (.105, .099, .085), .55, .58)
    rubber = material("Diesel Rubber", (.041, .043, .037), .04, .78)
    brass = material("Diesel Brass", (.38, .24, .097), .6, .48)
    cream = material("Diesel Porcelain", (.66, .57, .41), 0, .55)
    box("Bund drip tray", (0, 0, .055), (1.96, .96, .11), iron)
    for x in (-.72, .72):
        box("Engine skid", (x, 0, .15), (.26, .86, .12), iron)
        for y in (-.34, .34):
            cylinder("Foundation bolt", (x, y, .21), (x, y, .245), .034, brass, 6)
    box("Cast crankcase", (-.29, 0, .43), (1.04, .61, .46), enamel, .045)
    box("Cylinder head", (-.31, 0, .805), (.91, .51, .28), enamel, .035)
    for index in range(7):
        z = .63 + index * .041
        box("Cast cooling fin", (-.32, 0, z), (.93, .58, .019), iron, .007)
    box("Rocker cover", (-.32, 0, .989), (.91, .46, .13), enamel, .04)
    cylinder("Dynamo casing", (.18, 0, .51), (.86, 0, .51), .31, enamel, 24)
    for x, radius in ((.23, .33), (.78, .33), (.89, .21)):
        cylinder("Alternator bearing flange", (x, 0, .51), (x+.037, 0, .51), radius, iron, 20)
    for y in (-1, 1):
        box("Starter instrument housing", (.61, y*.294, .785), (.51, .17, .40), enamel, .025)
        box("Recessed switch plate", (.61, y*.386, .785), (.42, .022, .32), iron)
        cylinder("Meter bezel", (.52, y*.40, .842), (.52, y*.425, .842), .076, brass)
        cylinder("Porcelain meter face", (.52, y*.426, .842), (.52, y*.431, .842), .062, cream)
        box("Meter pointer", (.53, y*.435, .845), (.053, .007, .010), rubber, 0)
        cylinder("Starter selector", (.72, y*.40, .807), (.72, y*.456, .807), .046, brass, 12)
        box("Black selector grip", (.72, y*.463, .811), (.108, .027, .032), rubber, .009)
        for i in range(6):
            box("Ventilation slot", (.31+i*.082, y*.296, .405), (.045, .014, .13), rubber, .004)
        pipe("Copper injector feed", [(-.76, y*.31, .53), (-.69, y*.32, .89), (-.48, y*.19, 1.049)], .016, brass)
        pipe("Starter cable", [(.8, y*.27, .637), (.86, y*.33, .24), (.49, y*.38, .155)], .024, rubber)
    pipe("Exhaust manifold", [(-.70, .11, .91), (-.79, .15, 1.11), (-.92, .15, 1.15), (-.92, .15, 1.43)], .048, iron)
    cylinder("Silencer", (-.92, .15, 1.15), (-.92, .15, 1.40), .078, iron)
    cylinder("Exhaust collar", (-.92, .15, 1.40), (-.92, .15, 1.44), .064, brass)
    cylinder("Filler cap", (-.52, -.02, 1.04), (-.52, -.02, 1.089), .061, brass)
    return list(bpy.context.scene.objects)


def rock(name, seed, sides):
    random = Random(seed)
    radii = [random.uniform(.76, 1.21) for _ in range(sides)]
    vertices = []
    for height, weight, offset in ((-.49, .71, -.14), (-.27, 1, -.07), (-.08, 1.03, 0),
                                    (.025, .86, .035), (.29, .80, .13), (.46, .45, .20)):
        for i in range(sides):
            angle = i * math.tau / sides
            x = math.cos(angle) * radii[i] * weight
            y = math.sin(angle) * radii[i] * weight
            vertices.append((x*.5 + offset, y*.43, height + .17*x + random.uniform(-.055, .055)))
    faces = [tuple(range(sides - 1, -1, -1))]
    for ring in range(5):
        for i in range(sides):
            a = ring * sides + i
            b = ring * sides + (i + 1) % sides
            faces.extend(((a, b, b+sides), (a, b+sides, a+sides)))
    faces.append(tuple(range(5*sides, 6*sides)))
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    uv = mesh.uv_layers.new()
    for polygon in mesh.polygons:
        axes = sorted(range(3), key=lambda axis: abs(polygon.normal[axis]))[:2]
        for index in polygon.loop_indices:
            coordinate = vertices[mesh.loops[index].vertex_index]
            uv.data[index].uv = [coordinate[axis] + .5 for axis in axes]
    return obj


engine = generator()
export("DieselGenerator", engine)
modules = [
    (rock("Stratified Shelf A", 92, 11), "StratifiedShelfA"),
    (rock("Stratified Shelf B", 221, 9), "StratifiedShelfB"),
    (rock("Stratified Shelf C", 48, 7), "StratifiedShelfC"),
    (box("Beveled Unit Timber", (0, 0, 0), (1, 1, 1), bevel=.115), "BeveledTimber"),
]
for obj, export_name in modules:
    export(export_name, [obj])

# Keep the engine assembled and display the source modules alongside it.
for index, (obj, _) in enumerate(modules):
    obj.location = (-1.8 + index * 1.2, 1.8, .5)
bpy.ops.object.select_all(action="DESELECT")
bpy.ops.wm.save_as_mainfile(filepath=str(Path(__file__).with_name("HarrowRockEnvironment.blend")))
