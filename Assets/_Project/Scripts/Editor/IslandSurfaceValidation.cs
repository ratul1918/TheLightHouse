using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class IslandSurfaceValidation
    {
        [MenuItem("TheLightHouse/QA/Check Island Surface Assignments")]
        public static void Run()
        {
            var checkedMaterials = new HashSet<Material>();
            WorldRepairAudit.ForEachAct(act =>
            {
                var scene = SceneManager.GetActiveScene();
                IslandSurfaceBindings.Apply(scene, batchIron: true);
                var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
                var surfaces = renderers.Where(r => r.sharedMaterial && AssetDatabase.GetAssetPath(r.sharedMaterial)
                    .StartsWith(IslandSurfaceLibrary.Root + "/Materials/")).ToArray();
                foreach (var r in renderers)
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (!m || !m.shader || m.shader.name == "Hidden/InternalErrorShader" || ShaderUtil.ShaderHasError(m.shader))
                            throw new InvalidOperationException($"Invalid material in Act {act}: {WorldRepairAudit.PathOf(r.transform)}");
                    }
                }
                foreach (var renderer in surfaces)
                {
                    var material = renderer.sharedMaterial;
                    if (checkedMaterials.Add(material)) ValidateMaps(material);
                }
                void Expect(string name, string finish, int count)
                {
                    int found = surfaces.Count(r => r.name == name && r.sharedMaterial.name == finish &&
                        r.enabled && r.gameObject.activeInHierarchy);
                    if (found != count) throw new InvalidOperationException($"Act {act}: {name} expected {count} {finish}, got {found}");
                }
                Expect("Dock Plank", "Pier", 36);
                Expect("Mooring Line", "Hawser", 8);
                Expect("PBR_LighthouseStone", "Tower", 1);
                Expect("Harrow Rock Island", "Island", 1);
                Expect("Harrow Rock Headland Trail", "Island", 1);
                Expect("Coastal Road Track", "Island", 1);
                Expect("Shore Boulder", "Tidal", 12);
                Expect("Dock Shore Rock", "Tidal", 4);
                Expect("Eroded headland outcrop", "Boulders", 23);
                Expect("Salt-worn cairn stone", "Boulders", 6);
                for (int i = 0; i < 22; i++) Expect($"Embankment Rock {i}", "Tidal", 1);
                ValidateCoast(surfaces, act);
                ValidateWaterline(renderers, act);
                Expect("Wind-bent coastal pine", "Trunk", 34);
                Expect("Pine needle crown", "Needles", 34);
                Expect("Wall South", "Cladding", 1);
                Expect("Cellar Stone Tread", "Slab", 30);
                if (act == 3) Expect("Diesel Enamel", "Diesel", 1);
                Debug.Log($"SURFACE PASS Act{act}: {surfaces.Length} assignments, " +
                    $"{surfaces.Count(r => r.enabled && r.gameObject.activeInHierarchy)} active, {renderers.Length} mesh renderers inspected.");
            });
            Debug.Log($"SURFACE LIBRARY PASS {checkedMaterials.Count} shared materials.");
        }

        static void ValidateCoast(MeshRenderer[] surfaces, int act)
        {
            var rocks = new HashSet<Mesh>();
            var pines = new HashSet<Mesh>();
            long triangles = 0;
            foreach (var r in surfaces)
            {
                bool stone = CoastalRockMeshes.IsAnchor(r.name);
                if (!stone && r.name is not ("Wind-bent coastal pine" or "Pine needle crown")) continue;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                if (!mesh || mesh.vertexCount == 0 || mesh.subMeshCount != 1 || mesh.GetIndexCount(0) == 0)
                    throw new InvalidOperationException($"Act {act}: missing geometry on {r.name}");
                triangles += mesh.GetIndexCount(0) / 3;
                if (stone)
                {
                    if (AssetDatabase.GetAssetPath(mesh) != CoastalRockMeshes.Path || !rocks.Add(mesh))
                        throw new InvalidOperationException($"Act {act}: incorrect fitted mesh on {r.name}");
                }
                else
                {
                    if (!mesh.name.StartsWith("Maritime Pine ", StringComparison.Ordinal))
                        throw new InvalidOperationException($"Act {act}: old tree geometry on {r.name}");
                    pines.Add(mesh);
                }
            }
            const int originalTriangles = 34 * (732 + 1254);
            if (rocks.Count != 38 || pines.Count != 6 || triangles > originalTriangles)
                throw new InvalidOperationException($"Act {act}: {rocks.Count} rocks, {pines.Count} pine meshes, {triangles} triangles");
            Debug.Log($"COAST PASS Act{act}: {rocks.Count} rocks, {pines.Count} shared pine meshes, {triangles}/{originalTriangles} triangles.");
        }

        static void ValidateWaterline(MeshRenderer[] renderers, int act)
        {
            MeshRenderer[] Require(string role, string label, int count)
            {
                var group = renderers.Where(r => r.enabled && r.gameObject.activeInHierarchy && r.name == role).ToArray();
                if (group.Length != count || group.Any(r => !r.TryGetComponent<MeshFilter>(out var filter)
                    || !filter.sharedMesh || filter.sharedMesh.name != label || filter.sharedMesh.vertexCount == 0))
                    throw new InvalidOperationException($"Act {act}: expected {count} fitted {label} meshes");
                return group;
            }

            var water = Require("Open Sea","Nearshore Grid",1).Single();
            var sea = water.sharedMaterial;
            if (!sea.IsKeywordEnabled("_COASTAL_SURF") || !sea.GetTexture("_Bed") || !sea.GetTexture("_Ripples"))
                throw new InvalidOperationException($"Act {act}: surf material or depth field missing");
            var land = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            var deck = GameObject.Find("Continuous Dock Deck").GetComponent<BoxCollider>().bounds;
            foreach (var pile in Require("Dock Mooring Pile","Set Pile",10))
            {
                if (!land.Raycast(new Ray(pile.bounds.center + Vector3.up * 5,Vector3.down),out var hit,12) ||
                    pile.bounds.min.y >= hit.point.y || pile.bounds.max.y <= deck.max.y)
                    throw new InvalidOperationException($"Act {act}: unsupported pile at {pile.transform.position}");
            }
            var ramp = Require("Dock Shore Transition","Shore Landing",1).Single();
            var boards = ramp.GetComponent<MeshFilter>().sharedMesh.vertices.Select(ramp.transform.TransformPoint).ToArray();
            if (Mathf.Abs(boards.Max(v => v.y) - deck.max.y) > .01f ||
                Mathf.Abs(boards.Min(v => v.z) - deck.max.z) > .04f)
                throw new InvalidOperationException($"Act {act}: landing does not meet the deck");
            Require("Dock Bearer","Pier Stringer",3);
            Require("Eroded approach scree","Cove Shingle",1);
            var road = Require("Coastal Road Track","Road Shoulder",1).Single();
            if (road.GetComponent<MeshCollider>().sharedMesh == road.GetComponent<MeshFilter>().sharedMesh)
                throw new InvalidOperationException($"Act {act}: visual shoulder used for collision");
            for (int i=0; i<6; i++)
                Require($"Driftwood Plank {i}",i < 4 ? $"Pier Tie {i}" : $"Beached Timber {i}",1);
            Debug.Log($"WATERLINE PASS Act{act}: 10 grounded piles, landing, stringers, ties, beach, road and surf.");
        }

        static void ValidateMaps(Material m)
        {
            var names = m.shader.name == "Universal Render Pipeline/Lit"
                ? new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" }
                : m.GetTexturePropertyNames();
            foreach (string key in names)
            {
                if (m.GetTexture(key) is not Texture2D map) throw new InvalidOperationException($"{m.name} missing {key}");
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(map));
                bool normal = key == "_BumpMap" || key.EndsWith("N");
                bool linear = normal || key.EndsWith("M") || key is "_Mask" or "_Habitat" or "_MetallicGlossMap" or "_OcclusionMap";
                if (!importer || importer.sRGBTexture == linear || normal && (importer.textureType != TextureImporterType.NormalMap ||
                    importer.flipGreenChannel || importer.convertToNormalmap) || !importer.mipmapEnabled ||
                    map.width > 1024 || map.height > 1024 || importer.textureCompression == TextureImporterCompression.Uncompressed)
                    throw new InvalidOperationException($"Invalid texture settings for {map.name}, {m.name}/{key}");
                Debug.Log($"SURFACE MAP {m.name} {key} {map.name} {map.width}x{map.height} {map.format} {map.mipmapCount} mips");
            }
        }
    }
}
