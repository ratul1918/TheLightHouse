using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Old Crane's coat was tied to his shins, and one half of it to the wrong leg, so its hem flew out in a spike at
    /// every step. Hangs the skirt from the hips and the thigh on its own side. Trousers and boots are untouched.
    /// </summary>
    public static class CraneCoat
    {
        const string Model = "Assets/_Project/Art/Characters/ThomasCrane_Stalker/Models/Idle.fbx";
        const string Folder = "Assets/_Project/Art/Characters/ThomasCrane_Stalker/Meshes";

        [MenuItem("TheLightHouse/Characters/Hang Crane's Coat")]
        public static void Run()
        {
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentInChildren<SkinnedMeshRenderer>(true);
            var mesh = Object.Instantiate(skin.sharedMesh);
            Vector3[] points;
            int[] faces;
            using (var data = MeshUtility.AcquireReadOnlyMeshData(skin.sharedMesh))
            {
                using var at = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
                data[0].GetVertices(at);
                points = at.ToArray();
                using var corners = new NativeArray<int>(data[0].GetSubMesh(0).indexCount, Allocator.Temp);
                data[0].GetIndices(corners, 0);
                faces = corners.ToArray();
            }

            // The coat is the largest piece that is sewn together.
            var welded = new Dictionary<Vector3Int, int>();
            var id = points.Select(p =>
            {
                var key = Vector3Int.RoundToInt(p * 20000);
                if (!welded.TryGetValue(key, out int i)) welded[key] = i = welded.Count;
                return i;
            }).ToArray();
            var parent = Enumerable.Range(0, welded.Count).ToArray();
            int Root(int i) { while (parent[i] != i) i = parent[i] = parent[parent[i]]; return i; }
            for (int i = 0; i < faces.Length; i += 3)
            {
                parent[Root(id[faces[i]])] = Root(id[faces[i + 1]]);
                parent[Root(id[faces[i + 1]])] = Root(id[faces[i + 2]]);
            }
            int coat = Enumerable.Range(0, points.Length).GroupBy(i => Root(id[i])).OrderByDescending(g => g.Count()).First().Key;

            var bones = skin.bones.Select(b => b.name).ToList();
            int Bone(string name) => bones.FindIndex(b => b.EndsWith(name));
            int hips = Bone("Hips"), left = Bone("LeftUpLeg"), right = Bone("RightUpLeg");
            using var per = new NativeArray<byte>(mesh.GetBonesPerVertex(), Allocator.Temp);
            using var old = new NativeArray<BoneWeight1>(mesh.GetAllBoneWeights(), Allocator.Temp);
            var counts = new List<byte>();
            var weights = new List<BoneWeight1>();
            for (int v = 0, start = 0; v < points.Length; start += per[v++])
            {
                var own = new Dictionary<int, float>();
                for (int k = 0; k < per[v]; k++) own[old[start + k].boneIndex] = old[start + k].weight;
                float skirt = Root(id[v]) == coat ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.56f, .48f, points[v].y)) : 0;
                if (skirt > 0)
                {
                    foreach (int bone in own.Keys.ToArray()) own[bone] *= 1 - skirt;
                    // The hem follows the leg more than the seat does. The two halves share the seam at the back.
                    float leg = Mathf.Lerp(.35f, .72f, Mathf.InverseLerp(.52f, .30f, points[v].y));
                    float share = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.055f, .055f, points[v].x));
                    Add(hips, 1 - leg); Add(left, leg * (1 - share)); Add(right, leg * share);
                    void Add(int bone, float w) => own[bone] = own.GetValueOrDefault(bone) + w * skirt;
                }
                var kept = own.Where(w => w.Value > .001f).OrderByDescending(w => w.Value).Take(4).ToArray();
                float sum = kept.Sum(w => w.Value);
                counts.Add((byte)kept.Length);
                weights.AddRange(kept.Select(w => new BoneWeight1 { boneIndex = w.Key, weight = w.Value / sum }));
            }
            using var newCounts = new NativeArray<byte>(counts.ToArray(), Allocator.Temp);
            using var newWeights = new NativeArray<BoneWeight1>(weights.ToArray(), Allocator.Temp);
            mesh.SetBoneWeights(newCounts, newWeights);

            System.IO.Directory.CreateDirectory(Folder);
            string path = Folder + "/Crane Hung Coat.asset";
            DrownedWardrobeBake.Save(mesh, path);
            CaptainMouth.Frown();
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var prefab = PrefabUtility.LoadPrefabContents(ThomasCraneBinding.VisualPath);
            foreach (var body in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (body.sharedMesh == skin.sharedMesh || body.sharedMesh == saved || !body.sharedMesh) body.sharedMesh = saved;
            PrefabUtility.SaveAsPrefabAsset(prefab, ThomasCraneBinding.VisualPath);
            PrefabUtility.UnloadPrefabContents(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("COAT hung " + path);
        }
    }
}
