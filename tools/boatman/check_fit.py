"""Measure seated coat clearance and boot contact at authored sample frames."""
import math
from pathlib import Path
import sys

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from build import DECK_TOP, ROLES, SEATED_ROLES, SEAT_HALF_DEPTH, SEAT_TOP, SEAT_YAW, foot_cycle, seat_depth

bpy.ops.wm.open_mainfile(filepath=str(Path(__file__).with_name("Boatman.blend")))
scene = bpy.context.scene
rig = bpy.data.objects["Boatman Armature"]
body = bpy.data.objects["Boatman Skin"]
garment = body.data.attributes["FerryCoat"].data
body.data.calc_loop_triangles()
coat_faces = [tuple(t.vertices) for t in body.data.loop_triangles
              if sum(garment[i].value > .1 for i in t.vertices) >= 2]
boots = {}
for side in ("Left", "Right"):
    group = body.vertex_groups[side + "Foot"].index
    feet = [v for v in body.data.vertices if any(g.group == group and g.weight > .98 for g in v.groups)]
    rest_min = min(v.co.z for v in feet)
    boots[side] = [v.index for v in feet if v.co.z < rest_min + .025]


def bench_overlap(vertices):
    polygon = [(v.x*math.cos(SEAT_YAW)+v.y*math.sin(SEAT_YAW), seat_depth(v), v.z) for v in vertices]
    # Clip against the inner volume so skimming the seat top counts as contact.
    for axis, bound, sign in ((0,-.72,1),(0,.72,-1),(1,-SEAT_HALF_DEPTH+.002,1),
                              (1,SEAT_HALF_DEPTH-.002,-1),(2,SEAT_TOP-.083,1),(2,SEAT_TOP-.003,-1)):
        if not polygon:
            return False
        output = []
        for a, b in zip(polygon, polygon[1:]+polygon[:1]):
            da, db = (a[axis]-bound)*sign, (b[axis]-bound)*sign
            if da >= 0:
                output.append(a)
            if (da >= 0) != (db >= 0):
                t = da / (da-db)
                output.append(tuple(x+(y-x)*t for x,y in zip(a,b)))
        polygon = output
    return bool(polygon)


for role in ROLES:
    action = bpy.data.actions["Boatman_" + role]
    rig.animation_data.action = action
    first, last = (round(frame) for frame in action.frame_range)
    frames = last - first
    contacts = []
    swing_heights = []
    overlaps = []
    for step in range(frames+1):
        scene.frame_set(first+step)
        bpy.context.view_layer.update()
        posed = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
        vertices = [posed.matrix_world @ v.co for v in posed.data.vertices]
        if role in SEATED_ROLES:
            overlaps.append(sum(bench_overlap([vertices[i] for i in t]) for t in coat_faces))
        for side, shift in (("Left", 0), ("Right", .5)):
            height = min(vertices[i].z for i in boots[side]) - DECK_TOP
            walking = role in {"Walk", "LanternWalk"}
            if walking and foot_cycle((step/frames+shift)%1)[1] > 0:
                swing_heights.append(height)
            else:
                contacts.append(height)
    swing = f", swing peak {max(swing_heights)*1000:.1f} mm" if swing_heights else ""
    print(f"{role}: contact {min(contacts)*1000:.1f} to {max(contacts)*1000:.1f} mm"
          f"{swing}, max coat/bench intersections {max(overlaps,default=0)}", flush=True)
    assert min(contacts) > -.006 and max(contacts) < .012, f"{role} lost planted contact"
    assert not any(overlaps), f"{role} coat intersects the bench"
