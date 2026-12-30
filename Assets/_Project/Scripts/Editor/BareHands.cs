using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Finishes Daniel's four posed hands: rounder flesh, joints, knuckles and tendons in the mesh, and the
    /// coordinates the flesh shader needs to draw nails and creases. The posed sources are never changed.
    /// </summary>
    public static class BareHands
    {
        const string Folder = "Assets/_Project/Art/Characters/DanielHale_FPV/PosedHands/";
        const float Step = .002f;

        struct Digit
        {
            public Vector3 Tip, Focus;
            public bool Thumb;
            public Digit(float x, float y, float z, float fy, float fz, bool thumb = false, float fx = float.NaN)
            {
                Tip = new Vector3(x, y, z);
                Focus = new Vector3(float.IsNaN(fx) ? x : fx, fy, fz);
                Thumb = thumb;
            }
        }

        // Fingertips as posed, and a point on the palm side that each nail faces away from.
        static readonly Dictionary<string, Digit[]> Poses = new()
        {
            ["Reach"] = new Digit[] { new(-.038f,.007f,.086f,-.06f,.03f), new(-.013f,0,.080f,-.06f,.03f), new(.014f,-.008f,.074f,-.06f,.03f),
                new(.040f,-.014f,.067f,-.06f,.03f), new(-.070f,-.021f,.049f,-.04f,.06f,true,0) },
            ["Pinch"] = new Digit[] { new(-.038f,.001f,.085f,-.005f,.045f), new(-.015f,-.026f,.057f,-.015f,.02f), new(.006f,-.037f,.036f,-.015f,.02f),
                new(.026f,-.032f,.021f,-.015f,.02f), new(-.040f,-.020f,.084f,-.005f,.045f,true) },
            ["Haft"] = new Digit[] { new(-.005f,-.025f,-.008f,0,0), new(.008f,-.034f,-.005f,0,0), new(.031f,-.030f,.007f,0,0), new(-.025f,-.038f,.031f,0,0,true) },
            ["Brace"] = new Digit[] { new(-.004f,-.023f,-.003f,0,0), new(.010f,-.036f,.001f,0,0), new(.030f,-.030f,.008f,0,0), new(-.023f,-.038f,.031f,0,0,true) }
        };

        [MenuItem("TheLightHouse/Characters/Finish Daniel's hands")]
        public static void Run()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>(Folder.Replace("PosedHands", "PosedTorch") + "DanielTorch.mat");
            string file = Folder + "BareHand.mat";
            var fresh = new Material(source);
            fresh.SetFloat("_Bare", 1);
            fresh.EnableKeyword("_BARE_ON");
            fresh.SetFloat("_Relief", 0);
            DrownedWardrobeBake.Save(fresh, file);
            var skin = AssetDatabase.LoadAssetAtPath<Material>(file);

            Vector3[] knuckles = null;
            string prefab = Folder + "DanielHands.prefab";
            var root = PrefabUtility.LoadPrefabContents(prefab);
            foreach (var pose in Poses)
            {
                var mesh = Finish(AssetDatabase.LoadAssetAtPath<Mesh>(Folder + pose.Key + ".asset"), pose.Value, ref knuckles);
                string output = Folder + pose.Key + "Fine.asset";
                DrownedWardrobeBake.Save(mesh, output);
                var part = root.transform.Find(pose.Key);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = skin;
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
        }

        static Mesh Finish(Mesh source, Digit[] digits, ref Vector3[] knuckles)
        {
            var points = new List<Vector3>();
            var faces = new List<int>();
            Weld(source, points, faces);
            Smooth(points, faces, 10);
            Divide(points, faces);
            Smooth(points, faces, 6);
            var links = Links(points.Count, faces);
            var normals = Normals(points, faces);
            int count = points.Count;

            // Each vertex belongs to the fingertip it is nearest to along the skin.
            var near = Enumerable.Repeat(1f, count).ToArray();
            var owner = new int[count];
            var queue = new SortedSet<(float, int)>();
            for (int d = 0; d < digits.Length; d++)
            {
                int start = 0;
                for (int i = 1; i < count; i++)
                    if ((points[i] - digits[d].Tip).sqrMagnitude < (points[start] - digits[d].Tip).sqrMagnitude) start = i;
                near[start] = 0; owner[start] = d; queue.Add((0, start));
            }
            while (queue.Count > 0)
            {
                var (distance, i) = queue.Min;
                queue.Remove(queue.Min);
                if (distance > near[i]) continue;
                foreach (int j in links[i])
                {
                    float next = distance + (points[i] - points[j]).magnitude;
                    if (next >= near[j]) continue;
                    near[j] = next; owner[j] = owner[i]; queue.Add((next, j));
                }
            }

            var rest = new Vector4[count];
            var nail = new Vector4[count];
            var raise = new float[count];
            var found = new List<Vector3>();
            var joints = new float[digits.Length][];
            var axis = new Vector3[digits.Length];
            var up = new Vector3[digits.Length];
            var lines = new List<Vector3>[digits.Length];
            for (int d = 0; d < digits.Length; d++)
            {
                var line = lines[d] = new List<Vector3>();
                for (int k = 0; k < 40; k++)
                {
                    Vector3 sum = Vector3.zero; int n = 0;
                    Vector3 guess = line.Count > 1 ? line[^1] * 2 - line[^2] : digits[d].Tip;
                    for (int i = 0; i < count; i++)
                        if (owner[i] == d && Mathf.Abs(near[i] - k * Step) < Step && (line.Count < 4 || (points[i] - guess).magnitude < .015f)) { sum += points[i]; n++; }
                    if (n < 6) { if (k == 0) { line.Add(digits[d].Tip); continue; } break; }
                    line.Add(sum / n);
                }
                axis[d] = (line[2] - line[Mathf.Min(9, line.Count - 1)]).normalized;
                up[d] = Vector3.ProjectOnPlane(line[4] - digits[d].Focus, axis[d]).normalized;
                joints[d] = digits[d].Thumb ? new[] { Bend(line, .024f, .042f) } : new[] { Bend(line, .019f, .032f), Bend(line, .038f, .060f) };
                if (!digits[d].Thumb && line.Count > 31) found.Add(line[30] + (line[30] - line[24]).normalized * .024f);
            }
            // The palm is the same in every pose, so the open hand decides where the knuckles are.
            knuckles ??= found.ToArray();

            var wrist = new Vector3(.004f, .02f, -.125f);
            for (int i = 0; i < count; i++)
            {
                int d = owner[i];
                float s = near[i];
                int k = Mathf.Clamp(Mathf.RoundToInt(s / Step), 0, lines[d].Count - 1);
                Vector3 along = (lines[d][Mathf.Max(0, k - 3)] - lines[d][Mathf.Min(lines[d].Count - 1, k + 3)]).normalized;
                Vector3 back = Vector3.ProjectOnPlane(k < 9 ? up[d] : lines[d][k] - digits[d].Focus, along).normalized;
                bool finger = s < (digits[d].Thumb ? .058f : .066f);
                float dorsal = finger ? Vector3.Dot(normals[i], back) : normals[i].y;
                float from = joints[d].Select(j => s - j).OrderBy(Mathf.Abs).First();
                if (!finger) from = 1;

                Vector3 side = Vector3.Cross(up[d], axis[d]);
                Vector3 local = points[i] - digits[d].Tip;
                float wide = digits[d].Thumb ? .0076f : .0058f, tall = digits[d].Thumb ? .0135f : .0115f;
                Vector3 middle = lines[d][Mathf.Min(4, lines[d].Count - 1)];
                nail[i] = new Vector4(Vector3.Dot(points[i] - middle, side) / wide, (Vector3.Dot(-local, axis[d]) - .0008f) / tall, dorsal, from);
                // The fused grip hides its thumbnail against the first finger.
                if (digits[d].Thumb && digits[d].Focus.z == 0) nail[i].x = 9;
                rest[i] = new Vector4(points[i].x, points[i].y, points[i].z, s);

                if (finger)
                {
                    float bulge = Mathf.Exp(-from * from / (2 * .0045f * .0045f));
                    raise[i] += (bulge * .0009f - .0006f) * Mathf.Clamp01(s / .012f);
                    // The pad is full and the nail side is flat.
                    raise[i] += .0006f * Mathf.Clamp01(-dorsal) * Mathf.Exp(-Mathf.Pow((s - .010f) / .007f, 2));
                    raise[i] -= .0009f * Mathf.Clamp01(dorsal) * Mathf.Exp(-Mathf.Pow((s - .007f) / .006f, 2));
                }
                if (normals[i].y > 0)
                    foreach (var knuckle in knuckles)
                    {
                        Vector2 p = new(points[i].x, points[i].z), a = new(knuckle.x, knuckle.z), b = new(wrist.x, wrist.z);
                        float bump = (p - a).magnitude / .0065f;
                        raise[i] += .0021f * Mathf.Exp(-bump * bump) * normals[i].y;
                        float t = Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude;
                        if (t is < .04f or > .8f) continue;
                        float off = (p - Vector2.Lerp(a, b, t)).magnitude / .0026f;
                        raise[i] += .0010f * Mathf.Exp(-off * off) * normals[i].y * Mathf.Clamp01((.8f - t) * 3) * Mathf.Clamp01((t - .04f) * 12);
                    }
            }
            for (int pass = 0; pass < 3; pass++)
                raise = raise.Select((r, i) => (r + links[i].Average(j => raise[j])) * .5f).ToArray();
            for (int i = 0; i < count; i++) points[i] += normals[i] * raise[i];
            normals = Normals(points, faces);

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetTangents(normals.Select(n => { Vector3 t = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized; return new Vector4(t.x, t.y, t.z, 1); }).ToArray());
            mesh.SetUVs(0, new Vector2[count]);
            mesh.SetUVs(1, rest);
            mesh.SetUVs(2, nail);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        // Where the centre line of a digit turns the most.
        static float Bend(List<Vector3> line, float from, float to)
        {
            float best = (from + to) * .5f, most = 6;
            for (int k = Mathf.CeilToInt(from / Step); k <= to / Step && k + 4 < line.Count; k++)
            {
                float angle = Vector3.Angle(line[k] - line[k - 4], line[k + 4] - line[k]);
                if (angle > most) { most = angle; best = k * Step; }
            }
            return best;
        }

        static void Weld(Mesh mesh, List<Vector3> points, List<int> faces)
        {
            var seen = new Dictionary<Vector3Int, int>();
            var all = mesh.vertices;
            var map = new int[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                var key = Vector3Int.RoundToInt(all[i] * 200000);
                if (!seen.TryGetValue(key, out map[i])) { seen[key] = map[i] = points.Count; points.Add(all[i]); }
            }
            var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = map[t[i]], b = map[t[i + 1]], c = map[t[i + 2]];
                if (a != b && b != c && a != c) { faces.Add(a); faces.Add(b); faces.Add(c); }
            }
        }

        static void Divide(List<Vector3> points, List<int> faces)
        {
            var middles = new Dictionary<(int, int), int>();
            int Middle(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (middles.TryGetValue(key, out int m)) return m;
                points.Add((points[a] + points[b]) * .5f);
                return middles[key] = points.Count - 1;
            }
            var old = faces.ToArray();
            faces.Clear();
            for (int i = 0; i < old.Length; i += 3)
            {
                int a = old[i], b = old[i + 1], c = old[i + 2], x = Middle(a, b), y = Middle(b, c), z = Middle(c, a);
                faces.AddRange(new[] { a, x, z, x, b, y, z, y, c, x, y, z });
            }
        }

        static int[][] Links(int count, List<int> faces)
        {
            var sets = new HashSet<int>[count];
            for (int i = 0; i < count; i++) sets[i] = new HashSet<int>();
            for (int i = 0; i < faces.Count; i += 3)
                for (int k = 0; k < 3; k++) { int a = faces[i + k], b = faces[i + (k + 1) % 3]; sets[a].Add(b); sets[b].Add(a); }
            return sets.Select(s => s.ToArray()).ToArray();
        }

        // Alternating passes round the facets off without thinning the fingers.
        static void Smooth(List<Vector3> points, List<int> faces, int passes)
        {
            var links = Links(points.Count, faces);
            var next = new Vector3[points.Count];
            for (int pass = 0; pass < passes * 2; pass++)
            {
                float weight = pass % 2 == 0 ? .55f : -.57f;
                for (int i = 0; i < next.Length; i++)
                {
                    next[i] = points[i];
                    if (points[i].z < -.12f || links[i].Length == 0) continue;
                    Vector3 sum = Vector3.zero;
                    foreach (int j in links[i]) sum += points[j];
                    next[i] += (sum / links[i].Length - points[i]) * weight;
                }
                for (int i = 0; i < next.Length; i++) points[i] = next[i];
            }
        }

        static Vector3[] Normals(List<Vector3> points, List<int> faces)
        {
            var normals = new Vector3[points.Count];
            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(points[faces[i + 1]] - points[faces[i]], points[faces[i + 2]] - points[faces[i]]) * 1e6f;
                for (int k = 0; k < 3; k++) normals[faces[i + k]] += n;
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = normals[i].normalized;
            return normals;
        }
    }
}
