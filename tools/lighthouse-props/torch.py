"""Extract the hand torch and its mounting points from the supplied mini-game FBX."""
from pathlib import Path

import bmesh
import bpy
from mathutils import Matrix, Vector

REPO = Path(__file__).resolve().parents[2]
SOURCE = REPO / "Assets/_Project/Art/Characters/Props/Combined/Models/Lighthouse_Minigame_Collection.fbx"
DESTINATION = REPO / "Assets/_Project/Resources/TorchVisual/MaritimeTorch.fbx"
GRIP = Vector((.286, -.010, .512))
LENS = Vector((.283, -.011, .687))
SCALE = .77


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(SOURCE), use_image_search=False)
    model, = (obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    model.data.transform(model.matrix_world)
    model.matrix_world = Matrix.Identity(4)
    mesh = bmesh.new()
    mesh.from_mesh(model.data)
    # The torch occupies the fourth region of the top row, between lock and fuses.
    outside = [v for v in mesh.verts if not (.221 < v.co.x < .350 and v.co.z > .36)]
    bmesh.ops.delete(mesh, geom=outside, context="VERTS")
    assert 7200 < len(mesh.verts) < 8000
    mesh.to_mesh(model.data)
    mesh.free()
    model.data.transform(Matrix.Scale(SCALE, 4) @ Matrix.Translation(-GRIP))
    model.name = model.data.name = "TorchCasing"
    decimate = model.modifiers.new("Runtime topology", "DECIMATE")
    decimate.ratio = .39
    decimate.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = model
    bpy.ops.object.modifier_apply(modifier=decimate.name)

    for name, point in (("MainGrip", GRIP), ("Lens", LENS)):
        marker = bpy.data.objects.new(name, None)
        bpy.context.collection.objects.link(marker)
        marker.location = (point - GRIP) * SCALE
        marker.select_set(True)
    model.select_set(True)
    DESTINATION.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(DESTINATION), use_selection=True, axis_forward="-Z", axis_up="Y",
                             object_types={"MESH", "EMPTY"}, bake_anim=False, path_mode="STRIP")


if __name__ == "__main__":
    main()
