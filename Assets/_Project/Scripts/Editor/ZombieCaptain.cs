using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Crane's night form. The model came as one closed surface standing with its arms down and its head bowed, and
    /// with no skeleton. This gives it bones where its joints are, weights, a strip-by-strip coat and a Humanoid avatar,
    /// then puts it in the boss prefab without touching the objects that the scenes refer to.
    /// </summary>
    public static class ZombieCaptain
    {
        const string Art = "Assets/_Project/Art/Characters/ThomasCrane_Zombie/";
        const string Model = Art + "Models/Crane Zombie Source.fbx";
        const string Boss = "Assets/_Project/Prefabs/Characters/ThomasCraneBossVisual.prefab";
        const float Height = 1.94f, Middle = -.028f;
        const int Strips = 8;

        sealed class Bone
        {
            internal string Name; internal int Parent; internal Vector3 At, Rest; internal Quaternion Turn = Quaternion.identity;
        }

        // Joints of the model as it stands, as fractions of its height. x grows to his right.
        static readonly Vector3[] Shoulder = { new(-.133f,.786f,.004f), new(.078f,.786f,.020f) }, Elbow = { new(-.176f,.640f,.008f), new(.114f,.640f,.038f) },
            Wrist = { new(-.212f,.486f,.060f), new(.146f,.482f,.078f) }, Hip = { new(-.082f,.512f,.046f), new(.022f,.512f,.056f) },
            Knee = { new(-.108f,.275f,.044f), new(.032f,.275f,.080f) }, Ankle = { new(-.116f,.068f,.030f), new(.063f,.068f,.066f) },
            Toe = { new(-.134f,.018f,.092f), new(.090f,.018f,.130f) };
        static readonly float[][] FingerZ = { new[] { .086f, .076f, .066f, .055f }, new[] { .101f, .090f, .079f, .067f } };
        static readonly string[] Sides = { "Left", "Right" }, Fingers = { "Index", "Middle", "Ring", "Little" }, Joints = { "Proximal", "Intermediate", "Distal" };

        [MenuItem("TheLightHouse/Characters/Rig the Zombie Captain")]
        public static void Run()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            importer.isReadable = true;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var filter = AssetDatabase.LoadAssetAtPath<GameObject>(Model).GetComponentInChildren<MeshFilter>();
            var source = Object.Instantiate(filter.sharedMesh);
            var into = filter.transform.localToWorldMatrix;
            var points = source.vertices.Select(v => into.MultiplyPoint3x4(v)).ToArray();
            var normals = source.normals.Select(n => into.MultiplyVector(n).normalized).ToArray();
            var triangles = source.triangles;

            var bones = Skeleton(points);
            var weights = Weigh(points, triangles, bones);
            weights = DrownedWardrobeBake.Relax(weights, points, triangles, bones.Count, 4);
            var binds = bones.Select(b => Matrix4x4.TRS(Metres(b.At), b.Turn, Vector3.one).inverse).ToArray();

            source.vertices = points.Select(Metres).ToArray();
            source.normals = normals;
            source.RecalculateTangents();
            MeshLodUtility.GenerateMeshLods(source, 4);
            var details = Enumerable.Range(0, source.lodCount).Select(i => Level(source, i)).ToArray();
            Debug.Log("ZOMBIE CAPTAIN levels " + string.Join(" ", details.Select(d => d.Length / 3)));
            var near = Part(source, details.First(d => d.Length / 3 < 60000), weights, binds, "Zombie Captain");
            var far = Part(source, details.First(d => d.Length / 3 < 16000), weights, binds, "Zombie Captain Far");
            Speak(near, bones);
            Eyes(near, bones);
            System.IO.Directory.CreateDirectory(Art + "Meshes");
            foreach (var mesh in new[] { near, far }) DrownedWardrobeBake.Save(mesh, Art + "Meshes/" + mesh.name + ".asset");
            Dress(bones, new[] { near, far });
            importer.isReadable = false;
            importer.SaveAndReimport();
            AssetDatabase.SaveAssets();
            CaptainMouth.Run();
        }

        static Vector3 Metres(Vector3 p) => new Vector3(p.x - Middle, p.y, p.z - .03f) * Height;

        static int[] Level(Mesh mesh, int level)
        {
            var range = mesh.GetLod(0, level);
            var all = new List<int>();
            using var data = Mesh.AcquireReadOnlyMeshData(mesh);
            var raw = data[0];
            if (raw.indexFormat == IndexFormat.UInt16) { var a = raw.GetIndexData<ushort>(); for (uint i = 0; i < range.indexCount; i++) all.Add(a[(int)(range.indexStart + i)]); }
            else { var a = raw.GetIndexData<uint>(); for (uint i = 0; i < range.indexCount; i++) all.Add((int)a[(int)(range.indexStart + i)]); }
            return all.ToArray();
        }

        static Mesh Part(Mesh source, int[] triangles, BoneWeight[] weights, Matrix4x4[] binds, string name)
        {
            var used = triangles.Distinct().OrderBy(i => i).ToArray();
            var slot = new Dictionary<int, int>();
            for (int i = 0; i < used.Length; i++) slot[used[i]] = i;
            T[] Pick<T>(T[] all) => used.Select(i => all[i]).ToArray();
            var mesh = new Mesh { name = name, indexFormat = used.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = Pick(source.vertices); mesh.normals = Pick(source.normals); mesh.tangents = Pick(source.tangents); mesh.uv = Pick(source.uv);
            mesh.triangles = triangles.Select(i => slot[i]).ToArray();
            mesh.boneWeights = Pick(weights);
            mesh.bindposes = binds;
            mesh.RecalculateBounds();
            return mesh;
        }

        static List<Bone> Skeleton(Vector3[] points)
        {
            var bones = new List<Bone>();
            int Add(string name, int parent, Vector3 at, Quaternion? turn = null)
            {
                bones.Add(new Bone { Name = name, Parent = parent, At = at, Turn = turn ?? Quaternion.identity });
                return bones.Count - 1;
            }
            Quaternion Toward(Vector3 rest, Vector3 from, Vector3 to) => Quaternion.FromToRotation(rest, to - from);
            int hips = Add("Hips", -1, new(Middle, .535f, .046f));
            int spine = Add("Spine", hips, new(Middle, .600f, .046f)), chest = Add("Chest", spine, new(Middle, .690f, .040f));
            int neck = Add("Neck", chest, new(-.030f, .812f, .034f), Quaternion.Euler(9, 0, 0));
            Add("Head", neck, new(-.030f, .862f, .052f), Quaternion.Euler(21, 0, 0));
            for (int s = 0; s < 2; s++)
            {
                string side = Sides[s];
                float sign = s == 0 ? -1 : 1;
                var outward = Vector3.right * sign;
                int shoulder = Add(side + "Shoulder", chest, new(Middle + .030f * sign, .782f, .030f));
                int arm = Add(side + "UpperArm", shoulder, Shoulder[s], Toward(outward, Shoulder[s], Elbow[s]));
                int fore = Add(side + "LowerArm", arm, Elbow[s], Toward(outward, Elbow[s], Wrist[s]));
                float hx = Wrist[s].x, hz = Wrist[s].z;
                Vector3 Knuckle(int f) => new(hx + .004f * sign, .462f + (f == 3 ? .004f : 0), FingerZ[s][f]);
                int hand = Add(side + "Hand", fore, Wrist[s], Toward(outward, Wrist[s], (Knuckle(1) + Knuckle(2)) * .5f));
                for (int f = 0; f < 4; f++)
                {
                    var k = new[] { Knuckle(f), new Vector3(hx + .006f * sign, .446f + (f == 3 ? .006f : 0), FingerZ[s][f]),
                        new Vector3(hx - .004f * sign, .431f + (f == 3 ? .008f : 0), FingerZ[s][f] - .002f), new Vector3(hx - .018f * sign, .416f + (f == 3 ? .012f : 0), FingerZ[s][f] - .004f) };
                    int parent = hand;
                    for (int j = 0; j < 3; j++) parent = Add(side + Fingers[f] + Joints[j], parent, k[j], Toward(outward, k[j], k[j + 1]));
                }
                var thumb = new[] { new Vector3(hx - .008f * sign, .478f, hz + .014f), new Vector3(hx - .019f * sign, .463f, hz + .025f), new Vector3(hx - .024f * sign, .450f, hz + .028f), new Vector3(hx - .025f * sign, .438f, hz + .028f) };
                int last = hand;
                for (int j = 0; j < 3; j++) last = Add(side + "Thumb" + Joints[j], last, thumb[j], Toward(new Vector3(.80f * sign, -.18f, .57f), thumb[j], thumb[j + 1]));
                int leg = Add(side + "UpperLeg", hips, Hip[s], Toward(Vector3.down, Hip[s], Knee[s]));
                int shin = Add(side + "LowerLeg", leg, Knee[s], Toward(Vector3.down, Knee[s], Ankle[s]));
                var way = Vector3.ProjectOnPlane(Toe[s] - Ankle[s], Vector3.up);
                var yaw = Quaternion.LookRotation(way);
                int foot = Add(side + "Foot", shin, Ankle[s], yaw);
                Add(side + "Toes", foot, Toe[s], yaw);
            }
            // Strips of the coat. Each follows the outer surface below the belt.
            for (int i = 0; i < Strips; i++)
            {
                Vector3 Surface(float y)
                {
                    var way = Way(i);
                    var centre = new Vector3(Middle, y, .046f);
                    float best = 0;
                    foreach (var p in points)
                    {
                        if (Mathf.Abs(p.y - y) > .016f) continue;
                        var off = new Vector3(p.x - centre.x, 0, p.z - centre.z);
                        if (off.magnitude > .01f && Vector3.Dot(off.normalized, way) > .93f) best = Mathf.Max(best, Vector3.Dot(off, way));
                    }
                    return centre + way * Mathf.Max(best, .06f);
                }
                int top = Add("Coat" + i + "Top", hips, Surface(.525f));
                Add("Coat" + i + "Middle", top, Surface(.32f));
            }
            // The avatar needs a man standing with his arms out and his head up.
            for (int i = 0; i < bones.Count; i++)
            {
                var b = bones[i];
                var from = b.Parent < 0 ? null : bones[b.Parent];
                b.Rest = from == null ? Metres(b.At) : from.Rest + Quaternion.Inverse(from.Turn) * (Metres(b.At) - Metres(from.At));
            }
            return bones;
        }

        // His face, level and in metres: where a head-on look at the rest pose finds the eyes and the mouth.
        static readonly Vector2 RightEye = new(.036f, 1.806f), LeftEye = new(-.034f, 1.806f), Mouth = new(.009f, 1.731f);

        static Vector3[] Face(Mesh mesh, Bone head) =>
            mesh.vertices.Select(v => head.Rest + Quaternion.Inverse(head.Turn) * (v - Metres(head.At))).ToArray();

        /// <summary>The jaw drops and the lips move for the few words he says in this form.</summary>
        static void Speak(Mesh mesh, List<Bone> bones)
        {
            var head = bones.Single(b => b.Name == "Head");
            var face = Face(mesh, head);
            float front = face.Where(v => Mathf.Abs(v.x - Mouth.x) < .012f && Mathf.Abs(v.y - Mouth.y) < .012f).Max(v => v.z);
            void Shape(string name, Func<Vector2, float, float, Vector3> move)
            {
                var offsets = new Vector3[face.Length];
                for (int i = 0; i < face.Length; i++)
                {
                    float x = face[i].x - Mouth.x, y = face[i].y - Mouth.y;
                    float near = Ease(front - .060f, front - .022f, face[i].z) * (1 - Ease(.030f, .062f, Mathf.Abs(x))) * (1 - Ease(-.055f, -.085f, y));
                    float chin = near * Ease(.0015f, -.0035f, y), lip = near * (1 - Ease(.016f, .038f, Mathf.Abs(x))) * (1 - Ease(.005f, .022f, Mathf.Abs(y)));
                    offsets[i] = head.Turn * move(new(x, y), chin, lip);
                }
                mesh.AddBlendShapeFrame(name, 100, offsets, null, null);
            }
            Shape("SpeechOpen", (at, chin, lip) => new(0, .0012f * lip - .015f * chin, -.003f * chin));
            Shape("SpeechRound", (at, chin, lip) => new(-at.x * .26f * lip, 0, .0045f * lip));
            Shape("LipWide", (at, chin, lip) => new(at.x * .18f * lip, .0016f * lip, 0));
            Shape("LipPress", (at, chin, lip) => new(0, -at.y * .3f * lip, -.0012f * lip));
        }

        /// <summary>Paints a small cold light into both sockets, found on the surface instead of in the picture.</summary>
        static void Eyes(Mesh mesh, List<Bone> bones)
        {
            const int Size = 2048;
            var face = Face(mesh, bones.Single(b => b.Name == "Head"));
            var uv = mesh.uv; var triangles = mesh.triangles;
            var glow = new float[Size * Size];
            foreach (var eye in new[] { LeftEye, RightEye })
            {
                bool Socket(Vector3 v) => (new Vector2(v.x, v.y) - eye).magnitude < .016f && v.z > .05f;
                // Under the peak of the cap, which hangs in front of him.
                float depth = face.Where(v => (new Vector2(v.x, v.y) - eye).magnitude < .007f && v.z > .05f).Select(v => v.z).DefaultIfEmpty(0).Min();
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    if (!Socket(face[a]) && !Socket(face[b]) && !Socket(face[c])) continue;
                    Vector2 p = uv[a] * Size, q = uv[b] * Size, r = uv[c] * Size;
                    float area = (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
                    if (Mathf.Abs(area) < 1e-4f) continue;
                    var low = Vector2.Min(p, Vector2.Min(q, r)); var high = Vector2.Max(p, Vector2.Max(q, r));
                    if ((high - low).magnitude > 200) continue;
                    for (int y = Mathf.Max(0, (int)low.y - 1); y <= Mathf.Min(Size - 1, high.y + 1); y++)
                        for (int x = Mathf.Max(0, (int)low.x - 1); x <= Mathf.Min(Size - 1, high.x + 1); x++)
                        {
                            float v = ((x - p.x) * (r.y - p.y) - (y - p.y) * (r.x - p.x)) / area, w = ((q.x - p.x) * (y - p.y) - (q.y - p.y) * (x - p.x)) / area;
                            if (v < -.06f || w < -.06f || v + w > 1.06f) continue;
                            var at = face[a] + (face[b] - face[a]) * v + (face[c] - face[a]) * w;
                            if (Mathf.Abs(at.z - depth) > .016f) continue;
                            float away = new Vector2((at.x - eye.x) / 1.25f, (at.y - eye.y) * 1.25f).magnitude;
                            float value = (1 - Ease(.0016f, .0046f, away)) + .12f * (1 - Ease(.003f, .011f, away));
                            glow[y * Size + x] = Mathf.Max(glow[y * Size + x], Mathf.Min(1, value));
                        }
                }
                Debug.Log($"ZOMBIE CAPTAIN eye {eye} depth {depth} lit {glow.Count(g => g > .3f)}");
            }
            var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
            picture.SetPixels(glow.Select(g => new Color(g, g, g)).ToArray());
            string file = Art + "Textures/Crane_Zombie_eyes.png";
            System.IO.File.WriteAllBytes(file, picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(file);
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            importer.sRGBTexture = false; importer.maxTextureSize = Size; importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Zombie Captain.mat");
            material.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file));
            material.SetColor("_EmissionColor", new Color(.18f, .83f, 1.75f) * 1.6f);
            // The paint is a clean navy that shines electric under a lamp. Salt and rot have taken most of the colour.
            material.SetColor("_BaseColor", new Color(.86f, .74f, .58f));
            material.SetFloat("_Relief", 1.1f);
            material.SetFloat("_Smoothness", .36f);
            EditorUtility.SetDirty(material);
        }

        static Vector3 Way(int strip) { float a = (strip + .5f) / Strips * 2 * Mathf.PI; return new(Mathf.Sin(a), 0, Mathf.Cos(a)); }
        static float Ease(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        static BoneWeight[] Weigh(Vector3[] points, int[] triangles, List<Bone> bones)
        {
            var slot = bones.Select((b, i) => (b.Name, i)).ToDictionary(x => x.Name, x => x.i);
            // Find each limb by walking the surface from its end, so cloth lying next to it is never taken for it.
            var ids = new Dictionary<Vector3Int, int>();
            var weld = new int[points.Length];
            var at = new List<Vector3>();
            for (int i = 0; i < points.Length; i++)
            {
                var key = Vector3Int.RoundToInt(points[i] * 100000);
                if (!ids.TryGetValue(key, out weld[i])) { ids[key] = weld[i] = at.Count; at.Add(points[i]); }
            }
            var ring = Enumerable.Range(0, at.Count).Select(_ => new List<int>()).ToArray();
            for (int i = 0; i < triangles.Length; i += 3)
                for (int k = 0; k < 3; k++) { int a = weld[triangles[i + k]], b = weld[triangles[i + (k + 1) % 3]]; ring[a].Add(b); ring[b].Add(a); }
            bool[] Flood(Vector3 seed, Func<Vector3, bool> inside)
            {
                var found = new bool[at.Count];
                int first = Enumerable.Range(0, at.Count).Where(i => inside(at[i])).OrderBy(i => (at[i] - seed).sqrMagnitude).First();
                var next = new Stack<int>(); next.Push(first); found[first] = true;
                while (next.Count > 0) foreach (int j in ring[next.Pop()]) if (!found[j] && inside(at[j])) { found[j] = true; next.Push(j); }
                return found;
            }
            float Gap(Vector3 p, Vector3 a, Vector3 b) { var d = b - a; return (p - a - d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)).magnitude; }
            var arms = new bool[2][]; var legs = new bool[2][];
            for (int s = 0; s < 2; s++)
            {
                int side = s;
                arms[s] = Flood(new(Wrist[s].x, .43f, Wrist[s].z + .015f), p => p.y < .635f && (p.x - Middle) * (side == 0 ? -1 : 1) > .09f);
                legs[s] = Flood(new(Ankle[s].x, .05f, Ankle[s].z), p => p.y < .385f);
                // Go on up the thigh, but never back down the lining of the coat.
                var thigh = Flood(new(Knee[s].x, .386f, Knee[s].z + .045f), p => p.y > .37f && p.y < .53f && Gap(p, Hip[side], Knee[side]) < .072f);
                for (int i = 0; i < thigh.Length; i++) legs[s][i] |= thigh[i] && at[i].y >= .385f;
                Debug.Log($"ZOMBIE CAPTAIN {Sides[s]} arm {arms[s].Count(x => x)} leg {legs[s].Count(x => x)} of {at.Count}, coat in leg {Enumerable.Range(0, at.Count).Count(i => legs[side][i] && at[i].y < .38f && Mathf.Min(Gap(at[i], Hip[side], Knee[side]), Gap(at[i], Knee[side], Ankle[side])) > .1f && at[i].y > .1f)}");
            }

            var result = new BoneWeight[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var p = points[i];
                int w = weld[i], s = p.x < Middle ? 0 : 1;
                string side = Sides[s];
                float sign = s == 0 ? -1 : 1, x = (p.x - Middle) * sign;
                var parts = new Dictionary<int, float>();
                void Add(string bone, float weight) { if (weight > .0001f) { parts.TryGetValue(slot[bone], out float old); parts[slot[bone]] = old + weight; } }

                float arm = arms[s][w] ? 1 : p.y < .635f ? 0 : Ease(.082f, .124f, x) * (1 - Ease(.80f, .835f, p.y));
                if (arm > 0)
                {
                    float lower = 1 - Ease(.615f, .665f, p.y);
                    bool palm = arms[s][w] && (p.y < .4640f || p.y < .492f && Mathf.Abs(p.x - Wrist[s].x) < .0185f && Mathf.Abs(p.z - Wrist[s].z - .010f) < .026f);
                    float yoke = Ease(.735f, .80f, p.y) * (1 - Ease(.112f, .150f, x));
                    if (!palm) { Add(side + "UpperArm", arm * (1 - lower) * (1 - yoke)); Add(side + "Shoulder", arm * (1 - lower) * yoke); Add(side + "LowerArm", arm * lower); }
                    else
                    {
                        var thumb = bones[slot[side + "ThumbProximal"]].At; var thumbEnd = bones[slot[side + "ThumbDistal"]].At;
                        bool isThumb = p.y < .474f && (p.x - Wrist[s].x) * sign < -.0125f && p.y > .436f && p.y > .4735f + (p.x - Wrist[s].x) * sign * 1.6f - .012f;
                        if (isThumb)
                        {
                            float mid = 1 - Ease(.460f, .468f, p.y), end = 1 - Ease(.446f, .453f, p.y);
                            Add(side + "ThumbProximal", 1 - mid); Add(side + "ThumbIntermediate", mid * (1 - end)); Add(side + "ThumbDistal", mid * end);
                        }
                        else
                        {
                            int f = Enumerable.Range(0, 4).OrderBy(k => Mathf.Abs(p.z - FingerZ[s][k])).First();
                            float up = f == 3 ? .005f : 0;
                            float digit = 1 - Ease(.457f + up, .468f + up, p.y), mid = 1 - Ease(.441f + up, .451f + up, p.y), end = 1 - Ease(.427f + up, .435f + up, p.y);
                            Add(side + "Hand", 1 - digit);
                            Add(side + Fingers[f] + "Proximal", digit * (1 - mid)); Add(side + Fingers[f] + "Intermediate", digit * mid * (1 - end)); Add(side + Fingers[f] + "Distal", digit * mid * end);
                        }
                    }
                }
                float rest = 1 - arm;
                if (rest > 0)
                {
                    int leg = legs[0][w] && legs[1][w] ? s : legs[0][w] ? 0 : legs[1][w] ? 1 : -1;
                    if (leg >= 0)
                    {
                        string name = Sides[leg];
                        float thigh = 1 - Ease(.455f, .53f, p.y), shin = 1 - Ease(.245f, .305f, p.y), foot = 1 - Ease(.060f, .098f, p.y);
                        float tip = p.y < .06f ? Ease(Toe[leg].z - .012f, Toe[leg].z + .016f, p.z) : 0;
                        Add("Hips", rest * (1 - thigh)); Add(name + "UpperLeg", rest * thigh * (1 - shin)); Add(name + "LowerLeg", rest * thigh * shin * (1 - foot));
                        Add(name + "Foot", rest * thigh * shin * foot * (1 - tip)); Add(name + "Toes", rest * thigh * shin * foot * tip);
                    }
                    else if (p.y < .545f)
                    {
                        float loose = 1 - Ease(.485f, .54f, p.y), low = 1 - Ease(.24f, .40f, p.y);
                        float turn = Mathf.Repeat(Mathf.Atan2(p.x - Middle, p.z - .046f) / (2 * Mathf.PI), 1) * Strips - .5f;
                        int a = Mathf.FloorToInt(turn); float between = turn - a;
                        Add("Hips", rest * (1 - loose));
                        foreach (var (strip, share) in new[] { ((a + Strips) % Strips, 1 - between), ((a + 1) % Strips, between) })
                        { Add("Coat" + strip + "Top", rest * loose * share * (1 - low)); Add("Coat" + strip + "Middle", rest * loose * share * low); }
                    }
                    else
                    {
                        // The head is inside the collar. The collar stays on his shoulders when he turns to look.
                        float front = Mathf.Lerp(.062f, .092f, Mathf.InverseLerp(.84f, .90f, p.y));
                        float reach = new Vector2((p.x + .031f) / .054f, (p.z - front) / .058f).magnitude;
                        float nape = p.z < .045f ? .013f : 0;
                        float head = Mathf.Max(Ease(.905f + nape, .915f + nape, p.y), Ease(.832f, .846f, p.y) * (1 - Ease(1.0f, 1.12f, reach)));
                        // The peak of his cap and the hair at his temples go with it.
                        head = Mathf.Max(head, Mathf.Max(Ease(.868f, .878f, p.y) * Ease(.046f, .056f, p.z), Ease(.880f, .886f, p.y) * Ease(.115f, .125f, p.z)));
                        float throat = (1 - head) * Ease(.79f, .825f, p.y) * (1 - Ease(.85f, 1.1f, reach));
                        float body = rest * (1 - head - throat), spine = Ease(.560f, .625f, p.y), chest = Ease(.635f, .715f, p.y);
                        float yoke = Ease(.045f, .10f, x) * Ease(.735f, .79f, p.y) * (1 - Ease(.825f, .85f, p.y));
                        Add("Head", rest * head); Add("Neck", rest * throat);
                        Add("Hips", body * (1 - spine)); Add("Spine", body * spine * (1 - chest)); Add("Chest", body * spine * chest * (1 - yoke)); Add(side + "Shoulder", body * spine * chest * yoke);
                    }
                }
                var best = parts.OrderByDescending(k => k.Value).Take(4).ToArray();
                float sum = best.Sum(k => k.Value);
                BoneWeight packed = default;
                for (int k = 0; k < best.Length; k++)
                {
                    float value = best[k].Value / sum;
                    if (k == 0) { packed.boneIndex0 = best[k].Key; packed.weight0 = value; }
                    else if (k == 1) { packed.boneIndex1 = best[k].Key; packed.weight1 = value; }
                    else if (k == 2) { packed.boneIndex2 = best[k].Key; packed.weight2 = value; }
                    else { packed.boneIndex3 = best[k].Key; packed.weight3 = value; }
                }
                result[i] = packed;
            }
            return result;
        }

        static void Dress(List<Bone> bones, Mesh[] meshes)
        {
            var root = PrefabUtility.LoadPrefabContents(Boss);
            try
            {
                var animator = root.GetComponentInChildren<Animator>(true);
                var rig = animator.transform;
                var skins = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(s => s.name).ToArray();
                foreach (var skin in skins) skin.transform.SetParent(rig, false);
                foreach (Transform child in rig.Cast<Transform>().ToArray())
                    if (!skins.Any(s => s.transform == child)) Object.DestroyImmediate(child.gameObject);
                rig.localPosition = Vector3.zero; rig.localRotation = Quaternion.identity; rig.localScale = Vector3.one;

                var made = new Transform[bones.Count];
                for (int i = 0; i < bones.Count; i++)
                {
                    made[i] = new GameObject(bones[i].Name).transform;
                    made[i].SetParent(bones[i].Parent < 0 ? rig : made[bones[i].Parent], false);
                    made[i].position = rig.TransformPoint(bones[i].Rest);
                    made[i].rotation = rig.rotation;
                }
                var human = HumanTrait.BoneName.Select(n => (n, bone: n.Replace(" ", ""))).Where(n => bones.Any(b => b.Name == n.bone))
                    .Select(n => new HumanBone { humanName = n.n, boneName = n.bone, limit = new HumanLimit { useDefaultValues = true } }).ToArray();
                var skeleton = new[] { rig }.Concat(made).Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
                var avatar = AvatarBuilder.BuildHumanAvatar(rig.gameObject, new HumanDescription { human = human, skeleton = skeleton,
                    upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f, armStretch = .05f, legStretch = .05f, feetSpacing = 0 });
                if (!avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("The captain needs a valid Humanoid avatar.");
                avatar.name = "Zombie Captain Avatar";
                string file = Art + "Zombie Captain Avatar.asset";
                var kept = AssetDatabase.LoadAssetAtPath<Avatar>(file);
                if (kept) { EditorUtility.CopySerialized(avatar, kept); avatar = kept; } else AssetDatabase.CreateAsset(avatar, file);
                animator.avatar = avatar;

                var material = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Zombie Captain.mat");
                for (int i = 0; i < 2; i++)
                {
                    var skin = skins[i];
                    skin.transform.localPosition = Vector3.zero; skin.transform.localRotation = Quaternion.identity; skin.transform.localScale = Vector3.one;
                    skin.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Art + "Meshes/" + meshes[i].name + ".asset");
                    skin.bones = made;
                    skin.rootBone = made[0];
                    skin.sharedMaterials = new[] { material };
                    // In the space of the hips, wide enough for a raised arm.
                    skin.localBounds = new Bounds(new Vector3(0, -.02f, 0) * Height, new Vector3(1.3f, 1.25f, 1.3f) * Height);
                }
                var coat = rig.GetComponent<CoatTails>() ? rig.GetComponent<CoatTails>() : rig.gameObject.AddComponent<CoatTails>();
                var fields = new SerializedObject(coat);
                fields.FindProperty("ankleHeight").floatValue = Ankle[0].y * Height;
                fields.FindProperty("thigh").floatValue = .135f;
                var strips = fields.FindProperty("strips");
                strips.arraySize = Strips;
                for (int i = 0; i < Strips; i++)
                {
                    int top = bones.FindIndex(b => b.Name == "Coat" + i + "Top");
                    var strip = strips.GetArrayElementAtIndex(i);
                    strip.FindPropertyRelative("Top").objectReferenceValue = made[top];
                    strip.FindPropertyRelative("Middle").objectReferenceValue = made[top + 1];
                    var down = bones[top + 1].At - bones[top].At;
                    strip.FindPropertyRelative("Hem").vector3Value = down * (Height * .92f);
                }
                fields.ApplyModifiedPropertiesWithoutUndo();
                root.GetComponent<LODGroup>().RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(root, Boss);
                Debug.Log($"ZOMBIE CAPTAIN {made.Length} bones, {human.Length} human, near {meshes[0].vertexCount}/{meshes[0].triangles.Length / 3} far {meshes[1].vertexCount}/{meshes[1].triangles.Length / 3}, avatar scale {animator.humanScale}");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
