"""Separate the original Tripo collection while retaining its face-corner UVs.

Run from any directory:
  Blender -b --factory-startup --python-exit-code 1 --python tools/lighthouse-props/build.py
Optionally pass -- /path/to/new/output to build in an isolated directory.
"""
from collections import defaultdict
from hashlib import sha256
from pathlib import Path
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector
from mathutils.kdtree import KDTree


WORKSPACE = Path(__file__).resolve().parent
SOURCE = Path("Assets/_Project/Art/Characters/Props/Combined/Models/"
              "Lighthouse_Props_Collection.fbx")
SOURCE_HASH = "e9fdc4c49b6ea2060377702e267913d6810a4a8d99f3543c1de0cd75d040ac50"
ATLAS_NAME = "Lighthouse_Props_Collection_basecolor.jpg"
ATLAS_HASH = "da23cb0695b14140080814ef84d7fba8559eecea4d596d8a3041ef1c50bfb1fc"
MATERIAL_NAME = "LighthouseProps_Atlas"
# Original FBX vertex IDs picked on each silhouette. The door, its hardware and
# the crank grip are explicit because their projections border the adjacent prop.
PROPS = {
    "WeatheredFireAxe": (84,),
    "VintageMaritimeRadio": (2768,),
    "ReserveFuelJerrycan": (7502, 25583),
    "FresnelLighthouseLens": (492, 0, 188, 138, 1248),
    "EmergencyHandCrankDynamo": (1077, 1685, 4642, 20443, 5290, 5309, 5740),
    "ElectricalFuseBox": (5891, 7262, 5917, 5299, 5863, 5726, 5780, 5695),
}


def connectivity(mesh):
    roots = list(range(len(mesh.vertices)))

    def root(index):
        while roots[index] != index:
            roots[index] = roots[roots[index]]
            index = roots[index]
        return index

    for edge in mesh.edges:
        a, b = edge.vertices
        roots[root(b)] = root(a)

    by_vertex = [root(index) for index in range(len(roots))]
    islands = defaultdict(list)
    for index, island in enumerate(by_vertex):
        islands[island].append(index)
    return by_vertex, islands


def separate_islands(positions, by_vertex, islands):
    regions = {}
    locked = {}
    for name, seed_vertices in PROPS.items():
        seed_islands = {by_vertex[index] for index in seed_vertices}
        assert all(island not in locked for island in seed_islands)
        locked.update(dict.fromkeys(seed_islands, name))
        indices = [index for island in seed_islands for index in islands[island]]
        tree = KDTree(len(indices))
        for index in indices:
            pos = positions[index]
            tree.insert((pos.x, pos.z, 0), index)
        tree.balance()
        regions[name] = tree

    groups = defaultdict(list)
    for island, indices in islands.items():
        if island in locked:
            name = locked[island]
        else:
            projection = [(positions[index].x, positions[index].z, 0) for index in indices]
            name = min(regions, key=lambda name: sum(regions[name].find(p)[2] for p in projection))
        groups[name].extend(indices)
    return groups


def make_prop(source, name, indices, material):
    mesh = source.data.copy()
    edit = bmesh.new()
    edit.from_mesh(mesh)
    keep = set(indices)
    bmesh.ops.delete(edit, geom=[v for v in edit.verts if v.index not in keep], context="VERTS")
    edit.to_mesh(mesh)
    edit.free()

    mesh.transform(source.matrix_world)
    low = Vector(tuple(min(v.co[axis] for v in mesh.vertices) for axis in range(3)))
    high = Vector(tuple(max(v.co[axis] for v in mesh.vertices) for axis in range(3)))
    origin = (low + high) * 0.5
    origin.z = low.z
    mesh.transform(Matrix.Translation(-origin))
    mesh.update()
    mesh.name = name
    mesh.materials[0] = material

    prop = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(prop)
    prop.location = origin
    prop["Source layout position"] = list(origin)
    return prop


def face_corners(mesh, face, positions):
    uv = mesh.uv_layers.active.data
    return [(positions[mesh.loops[index].vertex_index], uv[index].uv)
            for index in face.loop_indices]


def check_faces(expected_mesh, expected_faces, expected_positions, actual, actual_positions):
    mesh = actual.data
    assert len(mesh.uv_layers) == 1 and len(mesh.materials) == 1, actual.name
    assert len(expected_faces) == len(mesh.polygons), actual.name
    for a, b in zip(expected_faces, mesh.polygons):
        ac = face_corners(expected_mesh, a, expected_positions)
        bc = face_corners(mesh, b, actual_positions)
        assert len(ac) == len(bc), (actual.name, a.index)
        assert any(all((p - q).length <= 2e-6 and (u - v).length <= 1e-7
                       for (p, u), (q, v) in zip(ac, bc[offset:] + bc[:offset]))
                   for offset in range(len(bc))), (actual.name, a.index)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    output = Path(args[0]).resolve() if args else WORKSPACE
    repo = next(parent for parent in (Path.cwd(), *WORKSPACE.parents) if (parent / SOURCE).is_file())
    raw = repo / SOURCE
    atlas = output / "Textures" / ATLAS_NAME
    if not atlas.exists() and output != WORKSPACE:
        atlas.parent.mkdir(parents=True, exist_ok=True)
        atlas.write_bytes((WORKSPACE / "Textures" / ATLAS_NAME).read_bytes())
    assert sha256(raw.read_bytes()).hexdigest() == SOURCE_HASH
    assert sha256(atlas.read_bytes()).hexdigest() == ATLAS_HASH
    models = output / "Models"
    models.mkdir(parents=True, exist_ok=True)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(raw), use_image_search=False)
    source, = (obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    mesh = source.data
    by_vertex, islands = connectivity(mesh)
    assert (len(mesh.vertices), len(mesh.polygons), len(islands)) == (27527, 28516, 321)
    positions = [source.matrix_world @ v.co for v in mesh.vertices]
    groups = separate_islands(positions, by_vertex, islands)
    assert sorted(index for indices in groups.values() for index in indices) == list(range(len(positions)))

    material = mesh.materials[0]
    material.name = MATERIAL_NAME
    image = bpy.data.images.load(str(atlas), check_existing=False)
    assert tuple(image.size) == (4096, 4096)
    texture, = (node for node in material.node_tree.nodes if node.type == "TEX_IMAGE")
    texture.image = image
    material.node_tree.nodes.active = texture
    props = []
    for name in PROPS:
        indices = groups[name]
        prop = make_prop(source, name, indices, material)
        props.append(prop)
        selected = set(indices)
        faces = [f for f in mesh.polygons if f.vertices[0] in selected]
        assert len(prop.data.vertices) == len(indices)
        check_faces(mesh, faces, positions, prop, [v.co + prop.location for v in prop.data.vertices])
        origin = prop.location.copy()
        prop.location = (0, 0, 0)
        bpy.ops.object.select_all(action="DESELECT")
        prop.select_set(True)
        bpy.context.view_layer.objects.active = prop
        path = models / f"{name}.fbx"
        bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, object_types={"MESH"},
                                 path_mode="RELATIVE", bake_anim=False)
        before = set(bpy.context.scene.objects)
        bpy.ops.import_scene.fbx(filepath=str(path), use_image_search=False)
        reimport, = set(bpy.context.scene.objects) - before
        assert reimport.type == "MESH" and reimport.name == name + ".001", reimport.name
        assert len(reimport.data.vertices) == len(indices)
        check_faces(mesh, faces, positions, reimport,
                    [(reimport.matrix_world @ v.co) + origin for v in reimport.data.vertices])
        imported_texture, = (node for node in reimport.data.materials[0].node_tree.nodes
                             if node.type == "TEX_IMAGE")
        assert imported_texture.image and tuple(imported_texture.image.size) == (4096, 4096)
        assert Path(bpy.path.abspath(imported_texture.image.filepath)).resolve() == atlas
        triangles = sum(len(face.vertices) - 2 for face in prop.data.polygons)
        size = tuple(round(d, 5) for d in prop.dimensions)
        count = len({by_vertex[index] for index in indices})
        print(f"PASS {name}: {len(indices)} vertices, {len(faces)} polygons, "
              f"{triangles} triangles, {count} islands, XYZ {size}", flush=True)
        bpy.data.objects.remove(reimport, do_unlink=True)
        prop.location = origin

    bpy.data.objects.remove(source, do_unlink=True)
    for item in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
        for block in list(item):
            if block.users == 0:
                item.remove(block)
    image.pack()
    image.filepath = f"//Textures/{ATLAS_NAME}"
    bpy.ops.object.select_all(action="DESELECT")
    for prop in props:
        prop.select_set(True)
    bpy.context.view_layer.objects.active = props[0]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=str(output / "LighthouseProps.blend"))
    print("PASS all 321 source islands and every source face kept; six FBXs reimported")


if __name__ == "__main__":
    main()
