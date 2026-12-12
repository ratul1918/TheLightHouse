"""Render the account portrait with Blender 4.5 bpy from the original Crane mesh."""
from pathlib import Path
import bpy
from mathutils import Vector

project = Path(__file__).resolve().parents[2]
art = project / "Assets/_Project/Art/Characters/ThomasCrane_Boss"
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(art / "Models/ThomasCrane_Boss.fbx"))
mesh = next(o for o in bpy.context.scene.objects if o.type == "MESH")
mesh.data.transform(mesh.matrix_world)
mesh.matrix_world.identity()
bottom = min(v.co.z for v in mesh.data.vertices)
height = max(v.co.z for v in mesh.data.vertices) - bottom
for v in mesh.data.vertices:
    v.co.z -= bottom
    v.co /= height

material = bpy.data.materials.new("Cold lantern")
material.use_nodes = True
nodes = material.node_tree.nodes
links = material.node_tree.links
surface = nodes.get("Principled BSDF")
surface.inputs["Roughness"].default_value = .41
mesh.data.materials.clear()
mesh.data.materials.append(material)

def texture(filename):
    node = nodes.new("ShaderNodeTexImage")
    node.image = bpy.data.images.load(str(art / "Textures" / filename))
    return node.outputs["Color"]

links.new(texture("Crane_Boss_BaseColor.png"), surface.inputs["Base Color"])
links.new(texture("Crane_Boss_Eyes.png"), surface.inputs["Emission Strength"])
surface.inputs["Emission Color"].default_value = (.18, .83, 1.75, 1)

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.samples = 10
scene.cycles.use_denoising = True
scene.render.film_transparent = True
scene.render.resolution_x = 768
scene.render.resolution_y = 1024
target = Vector((0, 0, .835))

def aim(obj):
    obj.rotation_euler = (target - obj.location).to_track_quat('-Z', 'Y').to_euler()

bpy.ops.object.camera_add(location=(.52, -1.4, .94))
scene.camera = bpy.context.object
aim(scene.camera)
scene.camera.data.type = 'ORTHO'
scene.camera.data.ortho_scale = .38
for position, color, power in [
    ((-.28, .1, 1.17), (.5, .79, 1), 6),
    ((.35, .19, 1.02), (.29, .58, .75), 2),
    ((-.24, -.42, .95), (.95, .73, .52), 1.2)
]:
    bpy.ops.object.light_add(type='AREA', location=position)
    lamp = bpy.context.object
    aim(lamp)
    lamp.data.energy = power
    lamp.data.color = color
    lamp.data.size = .24
scene.render.filepath = str(project / 'Assets/_Project/Resources/Interface/CranePortrait.png')
bpy.ops.render.render(write_still=True)
