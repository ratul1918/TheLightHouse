using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    internal static class ShorelineBake
    {
        internal const string Folder = "Assets/_Project/Art/Island/";
        internal const string Water = Folder + "Harrow Surf.mat";

        internal static void Apply(bool bake)
        {
            var settings = AssetDatabase.LoadAssetAtPath<IslandArrivalSettings>("Assets/_Project/Settings/IslandArrivalSettings.asset");
            var filters = SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<MeshFilter>()).ToArray();
            var terrain = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            var timber = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/FinalEnvironment/Baked/Beveled Timber Unit.asset");
            Physics.SyncTransforms();

            void Bind(string role, string label, Func<MeshFilter, Mesh> build)
            {
                var group = filters.Where(f => f.name == role).ToArray();
                if (group.Length == 0) throw new InvalidOperationException($"Missing shoreline anchor {role}");
                string path = Folder + label + ".asset";
                Mesh mesh;
                if (bake)
                {
                    mesh = build(group[0]);
                    mesh.name = label;
                    mesh = ArchitectureMeshBuilder.Persist(mesh, path);
                }
                else mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (!mesh) throw new InvalidOperationException($"Missing shoreline geometry for {role}");
                foreach (var filter in group) filter.sharedMesh = mesh;
            }

            var deck = GameObject.Find("Continuous Dock Deck").GetComponent<BoxCollider>().bounds;
            Bind("Open Sea", "Nearshore Grid", _ => CoastalWaterBake.Grid(settings));
            Bind("Dock Mooring Pile", "Set Pile", f => DockJoinery.Pile(f.transform, timber, settings));
            Bind("Dock Bearer", "Pier Stringer", f => DockJoinery.Stringer(f.transform, timber, deck));
            Bind("Dock Shore Transition", "Shore Landing", f => DockJoinery.Landing(f.transform, timber, deck, settings));
            for (int i = 0; i < 4; i++)
                Bind($"Driftwood Plank {i}", $"Pier Tie {i}", f => DockJoinery.Tie(f.transform, timber, deck));
            for (int i = 4; i < 6; i++)
                Bind($"Driftwood Plank {i}", $"Beached Timber {i}", f => DockJoinery.Driftwood(f.transform, timber, terrain));
            Bind("Coastal Road Track", "Road Shoulder", f => RoadShoulder(f.GetComponent<MeshCollider>().sharedMesh, terrain));
            Bind("Eroded approach scree", "Cove Shingle", _ => TidalShingle.Bake(terrain, settings));

            if (bake) CoastalWaterBake.BakeMaterial(settings, filters);
            var water = AssetDatabase.LoadAssetAtPath<Material>(Water);
            if (!water) throw new InvalidOperationException("Missing waterline material");
            GameObject.Find("Open Sea").GetComponent<MeshRenderer>().sharedMaterial = water;
        }

        static Mesh RoadShoulder(Mesh track, MeshCollider terrain)
        {
            var v = new List<Vector3>(track.vertices);
            var faces = new List<int>(track.triangles);
            // The road is a raised strip, five vertices per section. Turn the exposed edge down into the bank.
            var edge = new List<int> { 4, 3, 2, 1 };
            for (int k = 0; k < track.vertexCount; k += 5) edge.Add(k);
            int previous = -1;
            foreach (int k in edge)
            {
                var p = v[k];
                var foot = p + (k is > 0 and <= 4 ? Vector3.back : Vector3.left) * .28f;
                if (!terrain.Raycast(new Ray(foot + Vector3.up * 5, Vector3.down), out var hit, 12))
                    throw new InvalidOperationException("Missing terrain at the cart road");
                foot.y = Mathf.Min(p.y,hit.point.y) - .12f;
                int i = v.Count;
                v.Add(foot);
                if (previous >= 0) faces.AddRange(new[] { previous, i-1, i, previous, i, k });
                previous = k;
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
