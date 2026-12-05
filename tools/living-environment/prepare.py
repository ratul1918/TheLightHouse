"""Run with Blender 4.5 in background. The saved blend retains the editable meshes and modifiers."""

from pathlib import Path
import bpy
import bmesh
import csv
from mathutils import Vector
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
ART = ROOT / "Assets/_Project/Art/Props/LivingEnvironment"
SOURCE = HERE / "Source/LivingEnvironment.fbx"
ATLAS = HERE / "Source/LivingEnvironment.fbm/LivingEnvironment_basecolor.jpg"
# Connected components in descending source vertex count. Dimensions are Blender XYZ metres.
PROPS = [
    ("Bed", (2.0, 1.04, 0.92), 2600),
    ("Table", (1.53, 0.88, 0.78), 2000),
    ("MeatAndPotatoes", (0.26, 0.25, 0.084), 1250),
    ("BreadPlate", (0.255, 0.24, 0.102), 1450),
    ("FishPlate", (0.285, 0.205, 0.067), 1200),
    ("VegetableStew", (0.22, 0.216, 0.091), 1480),
    ("FoldedBlanket", (0.59, 0.40, 0.135), 900),
    ("ProvisionShelf", (0.88, 0.37, 1.24), 2050),
    ("BurlapSack", (0.39, 0.30, 0.46), 850),
    ("CookingPot", (0.36, 0.26, 0.218), 950),
    ("Chair", (0.45, 0.47, 0.88), 1700),
    ("CoiledRope", (0.52, 0.42, 0.144), 1250),
    ("OilLantern", (0.16, 0.15, 0.30), 1900),
    ("Crate", (0.63, 0.49, 0.48), 800),
    ("Soup", (0.21, 0.205, 0.09), 1100),
    ("Ledger", (0.18, 0.23, 0.042), 600),
    ("Toolbox", (0.44, 0.24, 0.245), 960),
    ("Kettle", (0.23, 0.19, 0.235), 970),
    ("Barrel", (0.53, 0.53, 0.79), 850),
    ("Diary", (0.155, 0.196, 0.034), 600),
    ("BandageRoll", (0.101, 0.084, 0.06), 480),
    ("Gear", (0.142, 0.14, 0.024), 640),
    ("FryingPan", (0.395, 0.241, 0.074), 850),
    ("Compass", (0.069, 0.065, 0.078), 695),
    ("Cabinet", (0.87, 0.47, 1.39), 2000),
    ("CandleHolder", (0.122, 0.113, 0.219), 780),
    ("PreserveJar", (0.095, 0.095, 0.152), 620),
    ("PocketWatch", (0.055, 0.068, 0.014), 580),
    ("FoldedMap", (0.284, 0.18, 0.018), 550),
    ("EnamelMug", (0.124, 0.091, 0.091), 720),
    ("MedicineBottle", (0.054, 0.052, 0.128), 430),
    ("LooseNote", (0.128, 0.166, 0.006), 340),
    ("Wrench", (0.244, 0.057, 0.011), 550),
    (None, None, 0),
    ("Photograph", (0.12, 0.092, 0.003), 350),
    ("Axe", (0.285, 0.05, 0.52), 720),
    ("Key", (0.068, 0.026, 0.009), 320),
]


def build():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE))
    (source,) = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    bpy.context.view_layer.objects.active = source
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.mesh.separate(type="LOOSE")
    bpy.ops.object.mode_set(mode="OBJECT")
    parts = sorted(list(bpy.context.scene.objects), key=lambda o: -len(o.data.vertices))
    assert len(parts) == len(PROPS) and len(parts[33].data.vertices) == 3310
    bpy.ops.object.select_all(action="DESELECT")
    for o in (parts[12], parts[33]):
        o.select_set(True)
    bpy.context.view_layer.objects.active = parts[12]
    bpy.ops.object.join()
    atlas = bpy.data.images.load(str(ATLAS), check_existing=True)
    material = bpy.data.materials.new("Keeper Goods")
    material.use_nodes = True
    tex = material.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = atlas
    bsdf = material.node_tree.nodes.get("Principled BSDF")
    material.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.78
    atlas.pack()
    rows = []
    for rank, (name, dimensions, budget) in enumerate(PROPS):
        if not name:
            continue
        obj = parts[rank]
        obj.name = name
        mesh = obj.data
        mesh.name = name
        mesh.materials.clear()
        mesh.materials.append(material)
        bm = bmesh.new()
        bm.from_mesh(mesh)
        bmesh.ops.dissolve_degenerate(bm, edges=list(bm.edges), dist=1e-8)
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bm.to_mesh(mesh)
        bm.free()
        assert mesh.uv_layers.active
        # Several thin catalog objects were reconstructed leaning toward the viewer.
        # Level the broad face before setting dimensions so the back rests on the work surface.
        if name in {
            "Wrench",
            "Gear",
            "FoldedMap",
            "Photograph",
            "LooseNote",
            "PocketWatch",
            "Key",
            "Diary",
            "Ledger",
        }:
            coords = np.array([list(v.co) for v in mesh.vertices])
            _, axes = np.linalg.eigh(np.cov(coords.T))
            normal = Vector(axes[:, 0])
            if normal.z < 0:
                normal.negate()
            level = normal.rotation_difference(Vector((0, 0, 1)))
            for vertex in mesh.vertices:
                vertex.co = level @ vertex.co
        lo = Vector(tuple(min(v.co[i] for v in mesh.vertices) for i in range(3)))
        hi = Vector(tuple(max(v.co[i] for v in mesh.vertices) for i in range(3)))
        pivot = Vector(((hi.x + lo.x) / 2, (hi.y + lo.y) / 2, lo.z))
        for v in mesh.vertices:
            v.co = Vector(
                tuple(
                    (v.co[i] - pivot[i]) * dimensions[i] / (hi[i] - lo[i])
                    for i in range(3)
                )
            )
        mesh.calc_loop_triangles()
        source_tri = len(mesh.loop_triangles)
        dec = obj.modifiers.new("Production triangle budget", "DECIMATE")
        dec.ratio = min(1, budget / source_tri)
        dec.use_collapse_triangulate = True
        bpy.ops.object.select_all(action="DESELECT")
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        # Apply modifiers on an export copy and reseat the simplified base exactly on the support plane.
        export = obj.copy()
        export.data = obj.data.copy()
        bpy.context.collection.objects.link(export)
        obj.select_set(False)
        export.select_set(True)
        bpy.context.view_layer.objects.active = export
        bpy.ops.object.modifier_apply(modifier=dec.name)
        floor = min(v.co.z for v in export.data.vertices)
        for v in export.data.vertices:
            v.co.z -= floor
        export.data.calc_loop_triangles()
        triangles = len(export.data.loop_triangles)
        assert triangles > 0 and export.data.uv_layers.active
        export.data.name = name + " Runtime"
        bpy.ops.export_scene.fbx(
            filepath=str(ART / "Models" / f"{name}.fbx"),
            use_selection=True,
            object_types={"MESH"},
            axis_forward="-Z",
            axis_up="Y",
            apply_unit_scale=True,
            bake_space_transform=True,
            add_leaf_bones=False,
            bake_anim=False,
            path_mode="STRIP",
            use_metadata=False,
        )
        bpy.data.objects.remove(export, do_unlink=True)
        rows.append((name, rank, source_tri, triangles, *dimensions))
        # A spaced-out editable collection; the runtime FBXs always have zero translation.
        obj.location = (rank % 7 * 2.1, rank // 7 * 1.65, 0)
    bpy.ops.outliner.orphans_purge(do_recursive=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(HERE / "KeeperGoods.blend"), compress=True)
    with (HERE / "meshes.csv").open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(
            (
                "model",
                "component_rank",
                "source_triangles",
                "runtime_triangles",
                "width_m",
                "depth_m",
                "height_m",
            )
        )
        writer.writerows(rows)


if __name__ == "__main__":
    build()
