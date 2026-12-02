"""Render the queued source actions and print sampled mesh bounds using Blender."""
from pathlib import Path
import sys
import math
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parent
output = Path(sys.argv[sys.argv.index("--")+1]) if "--" in sys.argv else Path("/tmp/boatman-previews")
output.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(ROOT / "Boatman.blend"))
scene = bpy.context.scene
rig = bpy.data.objects["Boatman Armature"]
body = bpy.data.objects["Boatman Skin"]
scene.render.engine = 'CYCLES'
scene.cycles.samples = 16
scene.render.resolution_x = 640
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.world = bpy.data.worlds.new("Preview Ambient")
scene.world.use_nodes = True
scene.world.node_tree.nodes["Background"].inputs[0].default_value = (.37,.39,.43,1)
bpy.ops.object.camera_add(location=(1.75,-4.6,1.72))
camera = bpy.context.object
camera.data.type = 'ORTHO'
camera.data.ortho_scale = 2.25
camera.rotation_euler = (Vector((0,0,.86))-camera.location).to_track_quat('-Z','Y').to_euler()
scene.camera = camera
bpy.ops.object.light_add(type='AREA', location=(.4,-3.0,3.1))
light = bpy.context.object
light.data.energy = 420
light.data.shape = 'DISK'
light.data.size = 3
light.rotation_euler = (Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,.005))
bpy.context.object.name = "Ground Clearance Reference"
yaw = math.radians(44)
bpy.ops.mesh.primitive_cube_add(size=1, location=(.02*math.sin(yaw),-.02*math.cos(yaw),.32))

seat = bpy.context.object
seat.name = "Ferry Thwart Reference"
seat.dimensions = (1.48,.36,.085)
seat.rotation_euler.z = yaw
for clip, frame in (("LanternHold", 36), ("Walk", 16), ("SittingIdle", 36), ("Pointing",40), ("Waving",36)):
    rig.animation_data.action = bpy.data.actions["Boatman_"+clip]
    scene.frame_set(frame)
    seat.hide_render = clip not in {"SittingIdle", "Pointing", "Waving"}
    bpy.context.view_layer.update()
    clone = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    points = [clone.matrix_world @ v.co for v in clone.data.vertices]
    print(clip, "mesh bounds", [(round(min(v[i] for v in points),3), round(max(v[i] for v in points),3)) for i in range(3)])
    scene.render.filepath = str(output / (clip + ".png"))
    bpy.ops.render.render(write_still=True)
