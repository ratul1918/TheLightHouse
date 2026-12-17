using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class CoastalRockMeshes
    {
        internal const string Path = "Assets/_Project/Art/Island/Coastal Rocks.asset";

        internal static bool IsAnchor(string name) => name is "Shore Boulder" or "Dock Shore Rock" ||
            name.StartsWith("Embankment Rock ", StringComparison.Ordinal);

        internal static void Fit(Transform arrival, IslandArrivalSettings settings)
        {
            var terrain = arrival.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            var profiles = new[] { "StratifiedShelfA", "StratifiedShelfB", "StratifiedShelfC" }
                .Select(name => AssetDatabase.LoadAllAssetsAtPath($"Assets/_Project/Art/FinalEnvironment/Models/{name}.fbx")
                    .OfType<Mesh>().Single()).ToArray();
            var anchors = arrival.GetComponentsInChildren<MeshFilter>(true).Where(f => IsAnchor(f.name))
                .OrderBy(f => f.transform.position.z).ThenBy(f => f.transform.position.x).ToArray();
            var existing = AssetDatabase.LoadAllAssetsAtPath(Path).OfType<Mesh>().ToDictionary(m => m.name);
            Physics.SyncTransforms();
            for (int i = 0; i < anchors.Length; i++)
            {
                var anchor = anchors[i].transform;
                var origin = anchor.position;
                if (!terrain.Raycast(new Ray(origin + Vector3.up * 20f, Vector3.down), out var hit, 40f))
                    throw new InvalidOperationException($"Missing terrain below {anchor.name} at {origin}");

                // The original sea-level pivots predate the ridge and the dredged dock.
                // Bake the vertical offset in mesh space so the authored transforms stay intact.
                var source = profiles[i % profiles.Length];
                var size = anchor.name.StartsWith("Embankment", StringComparison.Ordinal)
                    ? settings.bankRockSize : settings.shoreRockSize;
                float height = size.y * anchor.lossyScale.y;
                float bed = hit.point.y;
                float top = Mathf.Max(bed + height * .63f, settings.seaLevel + height * .42f);
                float bottom = bed - height * .37f;
                size.y = (top - bottom) / anchor.lossyScale.y;
                var offset = anchor.InverseTransformVector(Vector3.up * ((top + bottom) * .5f - origin.y));
                var bounds = source.bounds;
                var scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
                var part = new CombineInstance
                {
                    mesh = source,
                    transform = Matrix4x4.TRS(offset - Vector3.Scale(bounds.center, scale), Quaternion.identity, scale)
                };

                string key = i == 0 ? "Coastal Rocks" : $"Coastal Rock {i:00}";
                if (!existing.TryGetValue(key, out var mesh))
                {
                    mesh = new Mesh { name = key };
                    if (i == 0) AssetDatabase.CreateAsset(mesh, Path);
                    else AssetDatabase.AddObjectToAsset(mesh, Path);
                }
                mesh.Clear();
                mesh.CombineMeshes(new[] { part });
                EditorUtility.SetDirty(mesh);
                anchors[i].sharedMesh = mesh;
            }
        }
    }
}
