"""Blender FBX round-trip check, launched with --background --factory-startup."""

import bpy
import csv
from pathlib import Path

root = Path(__file__).resolve().parents[3]
models = root / "Assets/_Project/Art/Props/LivingEnvironment/Models"
with (root / "tools/living-environment/meshes.csv").open() as source:
    for row in csv.DictReader(source):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        name = row["model"]
        bpy.ops.import_scene.fbx(filepath=str(models / (name + ".fbx")))
        (obj,) = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
        mesh = obj.data
        mesh.calc_loop_triangles()
        vertices = [obj.matrix_world @ vertex.co for vertex in mesh.vertices]
        lower = [min(v[i] for v in vertices) for i in range(3)]
        upper = [max(v[i] for v in vertices) for i in range(3)]
        target = [float(row[key]) for key in ("width_m", "depth_m", "height_m")]
        assert all(
            abs(upper[i] - lower[i] - target[i]) < max(0.005, 0.05 * target[i])
            for i in range(3)
        ), name
        assert abs(lower[2]) < 0.0001 and obj.location.length < 0.0001, name
        assert len(mesh.loop_triangles) == int(row["runtime_triangles"]), name
        assert len(mesh.uv_layers) == 1 and all(
            0 <= c <= 1.00001 for uv in mesh.uv_layers.active.data for c in uv.uv
        ), name
        print(
            f"FBX PASS {name} {len(mesh.loop_triangles)} triangles, UVs and grounded metric bounds",
            flush=True,
        )
