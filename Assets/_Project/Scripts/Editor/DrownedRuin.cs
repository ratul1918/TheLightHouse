using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Turns the fitted Drowned into something the sea has had for years. Works on the bind pose, so the rig,
    /// weights and clips stay as they are: opens the jaw, sets eyes and teeth, starves the hands, adds tatters,
    /// weed and barnacles. The fitted meshes are the source and are never written.
    /// </summary>
    public static class DrownedRuin
    {
        const string Base = "Assets/_Project/Characters/Drowned/";

        // Metres in the shared bind pose. Measured on each face.
        readonly struct Face
        {
            internal readonly string Id;
            internal readonly float Eye, Spread, Mouth, Chin, Gape, Width, Hollow, Nose, Hem, Hand;
            internal readonly int Blind;
            internal readonly uint Seed;
            internal Face(string id, float eye, float spread, float mouth, float chin, float gape, float width, float hollow, float nose, int blind, float hem, uint seed, float hand)
            { Id = id; Eye = eye; Spread = spread; Mouth = mouth; Chin = chin; Gape = gape; Width = width; Hollow = hollow; Nose = nose; Blind = blind; Hem = hem; Seed = seed; Hand = hand; }
        }

        // Hand is the length from wrist to fingertip in metres, about eleven hundredths of each body's height.
        static readonly Face[] Faces =
        {
            new("Fisherman", 1.785f, .032f, 1.7176f, 1.668f, 17, .025f, .009f, 0, 0, 1.02f, 11, .196f),
            new("Deckhand", 1.781f, .031f, 1.7150f, 1.682f, 27, .023f, .008f, .012f, 1, 1.02f, 23, .200f),
            new("Merchant", 1.761f, .036f, 1.6770f, 1.640f, 16, .026f, .010f, 0, 0, .66f, 37, .190f),
            new("Passenger", 1.764f, .035f, 1.6930f, 1.655f, 24, .021f, .009f, 0, 0, .55f, 53, .186f),
            new("Undead", 1.787f, .033f, 1.7200f, 1.677f, 22, .023f, .006f, 0, 0, .98f, 71, .195f)
        };

        sealed class Body
        {
            internal readonly List<Vector3> P = new(), N = new();
            internal readonly List<Vector2> Uv = new();
            internal readonly List<BoneWeight> W = new();
            internal readonly List<Color> C = new();
            internal readonly List<float> Gore = new();
            internal List<int> T = new();
            internal bool Round;
            internal int Add(Vector3 p, Vector3 n, Vector2 uv, BoneWeight w, Color c, float gore)
            {
                P.Add(p); N.Add(n); Uv.Add(uv); W.Add(w); C.Add(c); Gore.Add(gore);
                return P.Count - 1;
            }
        }

        static readonly Color Eyeball = new(0, 1, 0, 0), Bone = new(0, 0, 1, 0), Weed = new(0, 0, 0, 1), Flesh = new(1, 0, 0, 0), Cloth = new(0, 0, 0, 0);

        [MenuItem("TheLightHouse/Characters/Ruin the Drowned")]
        public static void Run()
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/DrownedShallowsVisual.prefab");
            var skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x => x.name.Contains("LOD0"));
            foreach (var face in Faces) Sculpt(face, skin);
            AssetDatabase.SaveAssets();
        }

        static void Sculpt(Face face, SkinnedMeshRenderer skin)
        {
            string folder = Base + face.Id + "/Resources/";
            var source = AssetDatabase.LoadAssetAtPath<Mesh>(folder + face.Id + ".asset");
            var slot = skin.bones.Select((b, i) => (b.name, i)).ToDictionary(x => x.name, x => x.i);
            var names = skin.bones.Select(b => b.name).ToArray();
            var toRest = skin.transform.localToWorldMatrix;
            var body = new Body();
            var sv = source.vertices; var sn = source.normals; var su = source.uv; var sw = source.boneWeights;
            for (int i = 0; i < sv.Length; i++)
                body.Add(toRest.MultiplyPoint3x4(sv[i]), toRest.MultiplyVector(sn[i]).normalized, su[i], sw[i], Region(sw[i], names), 0);
            body.T = source.triangles.ToList();
            var random = new Unity.Mathematics.Random(face.Seed);

            if (face.Id == "Fisherman") OtherHand(body, slot, names);
            var handDirections = new Dictionary<string, (Vector3 wrist, Vector3 axis, float length)>();
            foreach (string side in new[] { "Left", "Right" }) handDirections[side] = Hand(body, names, side);

            if (face.Id == "Undead") Graft(body, skin, slot, names);

            // A coarse body is rounded as it is divided, and its arms hang instead of reaching out.
            bool coarse = sv.Length < 12000;
            if (coarse)
            {
                body.Round = true;
                for (int pass = 0; pass < 2; pass++) Refine(body, _ => .016f);
            }
            bool Fingers(Vector3 p) => coarse ? Mathf.Abs(p.x) > .37f && p.y < 1.12f : Mathf.Abs(p.x) > .74f;

            // Tessellate only what the sculpt has to bend.
            for (int pass = 0; pass < 4; pass++)
                Refine(body, m =>
                {
                    if (m.y > face.Chin - .03f && m.y < face.Eye + .04f && Mathf.Abs(m.x) < .08f && m.z > -.02f)
                        return Mathf.Abs(m.y - face.Mouth) < .02f && Mathf.Abs(m.x) < .045f ? .0021f : .0036f;
                    return Fingers(m) ? .0052f : 1;
                });

            var before = body.P.ToArray();
            float Front(float x, float y, float r) => body.P.Where(p => Mathf.Abs(p.x - x) < r && Mathf.Abs(p.y - y) < r).Select(p => p.z).DefaultIfEmpty(0).Max();
            float lipZ = Front(0, face.Mouth, .006f);
            float[] eyeZ = { Front(-face.Spread, face.Eye, .006f), Front(face.Spread, face.Eye, .006f) };
            var hinge = new Vector3(0, face.Eye - .035f, lipZ - .095f);

            // Open the lips, then let the jaw fall.
            var keep = new List<int>();
            for (int t = 0; t < body.T.Count; t += 3)
            {
                Vector3 a = body.P[body.T[t]], b = body.P[body.T[t + 1]], c = body.P[body.T[t + 2]], m = (a + b + c) / 3;
                bool Above(Vector3 p) => p.y > Lip(face, p.x);
                bool cut = Mathf.Abs(m.x) < face.Width && m.z > lipZ - .03f && Mathf.Abs(m.y - face.Mouth) < .012f &&
                           !(Above(a) == Above(b) && Above(b) == Above(c));
                if (!cut) { keep.Add(body.T[t]); keep.Add(body.T[t + 1]); keep.Add(body.T[t + 2]); }
            }
            body.T = keep;
            Quaternion fall = Quaternion.AngleAxis(face.Gape, Vector3.right);
            for (int i = 0; i < body.P.Count; i++)
            {
                var p = body.P[i];
                bool headed = p.y > face.Chin - .07f && Mathf.Abs(p.x) < .14f && body.C[i].r > 0;
                if (headed)
                {
                    float gore = 0;
                    // Sockets
                    for (int s = 0; s < 2; s++)
                    {
                        float x = s == 0 ? -face.Spread : face.Spread;
                        var d = new Vector2((p.x - x) / 1.25f, p.y - face.Eye);
                        float hole = Bell(d.magnitude, .0135f) * Ease(eyeZ[s] - .035f, eyeZ[s] - .012f, p.z);
                        bool blind = face.Blind == s + 1;
                        p.z -= hole * (blind ? .021f : .0115f);
                        gore = Mathf.Max(gore, hole * (blind ? 1 : .72f));
                        // Cheek and temple fall in behind the bone.
                        float side = s == 0 ? -1 : 1;
                        var cheek = new Vector3(side * .043f, (face.Mouth + face.Eye) * .5f - .008f, p.z);
                        float sink = Bell(new Vector2(p.x - cheek.x, (p.y - cheek.y) * .8f).magnitude, .019f) * Ease(-.02f, .03f, p.z);
                        p -= new Vector3(side * .55f, 0, .8f) * (sink * face.Hollow);
                        float temple = Bell(new Vector2(p.y - face.Eye - .022f, (p.z - lipZ + .055f)).magnitude, .02f) * Ease(.04f, .06f, side * p.x);
                        p.x -= side * temple * face.Hollow * .8f;
                    }
                    float nose = face.Nose * Bell(new Vector2(p.x, p.y - Mathf.Lerp(face.Mouth, face.Eye, .5f)).magnitude, .012f) * Ease(lipZ - .01f, lipZ + .012f, p.z);
                    p.z -= nose;
                    if (face.Nose > 0) gore = Mathf.Max(gore, nose / face.Nose);
                    float jaw = Jaw(face, before[i], lipZ, hinge);
                    p = hinge + Quaternion.Slerp(Quaternion.identity, fall, jaw) * (p - hinge);
                    float ring = Bell(new Vector2(before[i].x * .75f, before[i].y - Lip(face, before[i].x)).magnitude, .0085f) * Ease(lipZ - .03f, lipZ - .01f, before[i].z);
                    body.Gore[i] = Mathf.Max(gore, ring * .95f);
                }
                foreach (var side in handDirections)
                {
                    if (Mathf.Sign(p.x) != (side.Key == "Left" ? -1 : 1) || body.C[i].r <= 0 || (coarse ? !Fingers(p) : Mathf.Abs(p.x) < .6f)) continue;
                    var (wrist, axis, length) = side.Value;
                    float along = Vector3.Dot(p - wrist, axis) / length;
                    if (along < -.1f) continue;
                    float finger = Ease(.42f, .7f, along);
                    p -= body.N[i] * (Mathf.Lerp(.0011f, .0021f, finger) * Ease(0, .25f, along));
                }
                body.P[i] = p;
            }
            Renormal(body, before);

            int skinCount = body.P.Count;
            var head = new BoneWeight { boneIndex0 = slot["Head"], weight0 = 1 };
            for (int s = 0; s < 2; s++)
                if (face.Blind != s + 1) Ball(body, new Vector3(s == 0 ? -face.Spread : face.Spread, face.Eye, eyeZ[s] - .0212f), .0122f, head);
            Mouth(body, face, lipZ, hinge, fall, head, ref random);
            foreach (var side in handDirections.Values) Claws(body, skinCount, side, ref random);
            Growth(body, skinCount, face, names, ref random);
            foreach (string side in new[] { "Left", "Right" }) Fit(body, face, slot, names, side, toRest, source.bindposes, handDirections[side].axis);

            if (body.P.Any(p => float.IsNaN(p.x + p.y + p.z)) || body.P.Count > 200000) throw new System.InvalidOperationException(face.Id + " came out broken: " + body.P.Count + " vertices");
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var back = skin.transform.worldToLocalMatrix;
            mesh.SetVertices(body.P.Select(p => back.MultiplyPoint3x4(p)).ToArray());
            mesh.SetNormals(body.N.Select(n => back.MultiplyVector(n).normalized).ToArray());
            mesh.SetUVs(0, body.Uv);
            mesh.SetUVs(1, body.P.Select((p, i) => new Vector4(p.x, p.y, p.z, body.Gore[i])).ToArray());
            mesh.SetColors(body.C);
            mesh.SetTriangles(body.T, 0);
            mesh.boneWeights = body.W.ToArray();
            mesh.bindposes = source.bindposes;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.Optimize();
            DrownedWardrobeBake.Save(mesh, folder + face.Id + "Ruin.asset");
            Dress(face, folder);
            Debug.Log($"RUIN {face.Id} {mesh.vertexCount} vertices {body.T.Count / 3} triangles");
        }

        static void Dress(Face face, string folder)
        {
            string file = folder + face.Id + "Ruin.mat";
            var old = AssetDatabase.LoadAssetAtPath<Material>(folder + face.Id + ".mat");
            var material = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (!material)
            {
                material = new Material(Shader.Find("TheLightHouse/Harrow Flesh"));
                AssetDatabase.CreateAsset(material, file);
            }
            foreach (string map in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" }) material.SetTexture(map, old.GetTexture(map));
            Noises(material);
            material.SetFloat("_Smoothness", .38f);
            material.SetFloat("_Seed", face.Seed);
            // Without a normal map the paint is the only detail there is, so keep it and emboss it.
            bool flat = !old.GetTexture("_BumpMap");
            material.SetFloat("_Relief", flat ? 1.6f : 0);
            material.SetFloat("_Painted", flat ? .72f : 0);
            EditorUtility.SetDirty(material);
            foreach (string map in new[] { "_BaseMap", "_BumpMap" })
            {
                if (!old.GetTexture(map)) continue;
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(old.GetTexture(map)));
                if (importer.maxTextureSize >= 4096) continue;
                importer.maxTextureSize = 4096;
                importer.SaveAndReimport();
            }
        }

        internal static void Noises(Material material)
        {
            material.SetTexture("_Grain", Grain());
            material.SetTexture("_Cloud", Cloud());
        }

        /// <summary>Three octaves of soft noise over sixteen cells, tiling.</summary>
        static Texture3D Cloud()
        {
            const string File = "Assets/_Project/Shaders/HarrowCloud.asset";
            const int Size = 96, Cells = 16;
            var volume = AssetDatabase.LoadAssetAtPath<Texture3D>(File);
            if (volume) return volume;
            var random = new Unity.Mathematics.Random(4711);
            var sum = new float[Size * Size * Size];
            int cells = Cells;
            foreach (float strength in new[] { .53f, .28f, .19f })
            {
                var lattice = new float[cells * cells * cells];
                for (int i = 0; i < lattice.Length; i++) lattice[i] = random.NextFloat();
                float At(int x, int y, int z) => lattice[x % cells + cells * (y % cells + cells * (z % cells))];
                (int, float) Cell(int i) { float v = (i + .5f) * cells / Size; int c = (int)v; float f = v - c; return (c, f * f * (3 - 2 * f)); }
                for (int z = 0, n = 0; z < Size; z++)
                    for (int y = 0; y < Size; y++)
                        for (int x = 0; x < Size; x++, n++)
                        {
                            var (a, u) = Cell(x); var (b, v) = Cell(y); var (c, w) = Cell(z);
                            float Row(int j, int k) => Mathf.Lerp(At(a, b + j, c + k), At(a + 1, b + j, c + k), u);
                            sum[n] += strength * Mathf.Lerp(Mathf.Lerp(Row(0, 0), Row(1, 0), v), Mathf.Lerp(Row(0, 1), Row(1, 1), v), w);
                        }
                cells *= 2;
            }
            volume = new Texture3D(Size, Size, Size, TextureFormat.R16, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            volume.SetPixelData(sum.Select(s => (ushort)Mathf.RoundToInt(Mathf.Clamp01(s) * 65535)).ToArray(), 0);
            volume.Apply(false, false);
            AssetDatabase.CreateAsset(volume, File);
            return volume;
        }

        /// <summary>One small tiling volume of random values. Sampling it is far cheaper than hashing per pixel.</summary>
        internal static Texture3D Grain()
        {
            const string File = "Assets/_Project/Shaders/HarrowGrain.asset";
            const int Size = 32;
            var volume = AssetDatabase.LoadAssetAtPath<Texture3D>(File);
            if (volume) return volume;
            var random = new Unity.Mathematics.Random(1897);
            var values = new ushort[Size * Size * Size];
            for (int i = 0; i < values.Length; i++) values[i] = Mathf.FloatToHalf(random.NextFloat());
            volume = new Texture3D(Size, Size, Size, TextureFormat.RHalf, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            volume.SetPixelData(values, 0);
            volume.Apply(false, false);
            AssetDatabase.CreateAsset(volume, File);
            return volume;
        }

        static Color Region(BoneWeight w, string[] names)
        {
            float Of(params string[] parts)
            {
                float sum = 0;
                foreach (var (bone, weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                    if (parts.Any(names[bone].Contains)) sum += weight;
                return sum;
            }
            float bare = Of("Head", "Neck", "Hand", "Thumb", "Index", "LowerArm", "LowerLeg") + .6f * Of("Chest", "Shoulder");
            return new Color(Mathf.Clamp01(bare), 0, 0, 0);
        }

        /// <summary>His right hand arrived with a lump of tackle moulded into the back of it. It becomes a mirror of the left.</summary>
        static void OtherHand(Body body, Dictionary<string, int> slot, string[] names)
        {
            const float Cut = .738f, Under = .698f;
            var kept = new List<int>(); var added = new List<int>();
            var map = new Dictionary<int, int>();
            int Swap(int bone) => slot.TryGetValue(names[bone].Replace("Left", "Right"), out int other) ? other : bone;
            int Take(int i)
            {
                if (map.TryGetValue(i, out int at)) return at;
                Vector3 p = body.P[i], n = body.N[i];
                var w = body.W[i];
                w.boneIndex0 = Swap(w.boneIndex0); w.boneIndex1 = Swap(w.boneIndex1); w.boneIndex2 = Swap(w.boneIndex2); w.boneIndex3 = Swap(w.boneIndex3);
                return map[i] = body.Add(new Vector3(-p.x, p.y, p.z), new Vector3(-n.x, n.y, n.z), body.Uv[i], w, body.C[i], body.Gore[i]);
            }
            for (int t = 0; t < body.T.Count; t += 3)
            {
                int a = body.T[t], b = body.T[t + 1], c = body.T[t + 2];
                float High(float s) => Mathf.Max(s * body.P[a].x, s * body.P[b].x, s * body.P[c].x);
                if (High(1) <= Cut) { kept.Add(a); kept.Add(b); kept.Add(c); }
                if (-High(1) >= Under) added.AddRange(new[] { a, c, b });
            }
            // What is left of the old hand must not grow nails: tuck it out of sight inside the wrist.
            var used = new HashSet<int>(kept);
            for (int i = 0; i < body.P.Count; i++) if (body.P[i].x > Cut && !used.Contains(i)) body.P[i] = new Vector3(Cut, body.P[i].y, body.P[i].z);
            foreach (int i in added) kept.Add(Take(i));
            body.T = kept;
        }

        /// <summary>This body arrived with its fingers fused and torn off. It gets the deckhand's hands.</summary>
        static void Graft(Body body, SkinnedMeshRenderer skin, Dictionary<string, int> slot, string[] names)
        {
            var donor = AssetDatabase.LoadAssetAtPath<Mesh>(Base + "Deckhand/Resources/Deckhand.asset");
            var toRest = skin.transform.localToWorldMatrix;
            var dv = donor.vertices; var dn = donor.normals; var dt = donor.triangles;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 elbow = new(side * .296f, 1.293f, -.015f), wrist = new(side * .430f, 1.073f, .048f), tip = new(side * .50f, .935f, .10f);
                var arm = (wrist - elbow).normalized;
                var own = Enumerable.Range(0, body.P.Count).Where(i => Mathf.Sign(body.P[i].x) == side && body.C[i].r > .3f && Mathf.Abs(body.P[i].x) > .34f && body.P[i].y < 1.2f).ToArray();
                var cut = new HashSet<int>(own.Where(i => Vector3.Dot(body.P[i] - wrist, arm) > .022f));
                var kept = new List<int>();
                for (int t = 0; t < body.T.Count; t += 3)
                    if (!cut.Contains(body.T[t]) && !cut.Contains(body.T[t + 1]) && !cut.Contains(body.T[t + 2]))
                        kept.AddRange(new[] { body.T[t], body.T[t + 1], body.T[t + 2] });
                body.T = kept;
                // The skeleton's wrist sits below the real one. Hold the stump and the new wrist to the forearm, or they part when the hand turns.
                int fore = slot[side < 0 ? "LeftLowerArm" : "RightLowerArm"];
                foreach (int i in own) if (Vector3.Dot(body.P[i] - wrist, arm) > -.05f) body.W[i] = new BoneWeight { boneIndex0 = fore, weight0 = 1 };
                foreach (int i in own) body.Gore[i] = Mathf.Max(body.Gore[i], Ease(-.03f, 0, Vector3.Dot(body.P[i] - wrist, arm)) * .8f);

                Vector3 patch = wrist - arm * .06f + Vector3.right * side * .03f;
                var uv = body.Uv[own.Where(i => !cut.Contains(i)).OrderBy(i => (body.P[i] - patch).sqrMagnitude).First()];
                // The wrist is where the forearm ends, whatever the skeleton says.
                var ring = own.Where(i => Mathf.Abs(Vector3.Dot(body.P[i] - wrist, arm)) < .035f).Select(i => body.P[i]).ToArray();
                var centre = ring.Length == 0 ? wrist : ring.Aggregate(Vector3.zero, (a, b) => a + b) / ring.Length;
                centre -= arm * Vector3.Dot(centre - wrist, arm);
                var from = skin.bones[slot[side < 0 ? "LeftHand" : "RightHand"]].position;
                var hang = (tip - wrist).normalized;
                var turn = Quaternion.FromToRotation(Vector3.right * side, hang);
                // The donor's thumb points up. On a hanging arm it belongs in front.
                turn = Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.ProjectOnPlane(turn * Vector3.up, hang), Vector3.ProjectOnPlane(Vector3.forward, hang), hang), hang) * turn;
                int palm = slot[side < 0 ? "LeftHand" : "RightHand"];
                var map = new Dictionary<int, int>();
                int Take(int i)
                {
                    if (map.TryGetValue(i, out int at)) return at;
                    var p = toRest.MultiplyPoint3x4(dv[i]);
                    float near = 1 - Ease(-.01f, .03f, side * (p.x - from.x));
                    var at_ = centre + turn * (p - from) * .86f;
                    float held = Ease(.02f, .075f, Vector3.Dot(at_ - wrist, arm));
                    var weights = held <= 0 ? new BoneWeight { boneIndex0 = fore, weight0 = 1 } : held >= 1 ? new BoneWeight { boneIndex0 = palm, weight0 = 1 }
                        : new BoneWeight { boneIndex0 = held > .5f ? palm : fore, weight0 = Mathf.Max(held, 1 - held), boneIndex1 = held > .5f ? fore : palm, weight1 = Mathf.Min(held, 1 - held) };
                    return map[i] = body.Add(at_, turn * toRest.MultiplyVector(dn[i]).normalized, uv, weights, new Color(1, .25f, 0, 0), near * .85f);
                }
                for (int t = 0; t < dt.Length; t += 3)
                {
                    bool Out(int i) => side * toRest.MultiplyPoint3x4(dv[i]).x > side * from.x - .042f;
                    if (Out(dt[t]) && Out(dt[t + 1]) && Out(dt[t + 2])) { body.T.Add(Take(dt[t])); body.T.Add(Take(dt[t + 1])); body.T.Add(Take(dt[t + 2])); }
                }
            }
        }

        static float Ease(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));
        static float Bell(float distance, float radius) => Mathf.Exp(-distance * distance / (2 * radius * radius));
        static float Lip(Face face, float x) => face.Mouth - x * x * 2.2f;

        static float Jaw(Face face, Vector3 p, float lipZ, Vector3 hinge)
        {
            float x = Mathf.Abs(p.x), below = Lip(face, p.x) - p.y;
            float band = .0004f + .045f * Ease(face.Width * .7f, face.Width * 1.9f, x);
            float drop = Mathf.Clamp01(below / band);
            return drop * drop * (3 - 2 * drop) * Ease(face.Chin - .055f, face.Chin - .012f, p.y) * Ease(hinge.z + .012f, hinge.z + .06f, p.z);
        }

        static (Vector3, Vector3, float) Hand(Body body, string[] names, string side)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < body.P.Count; i++)
            {
                string bone = names[body.W[i].boneIndex0];
                if (bone.StartsWith(side) && (bone.Contains("Hand") || bone.Contains("Index") || bone.Contains("Thumb"))) points.Add(body.P[i]);
            }
            // Reaching arms are measured outward, hanging ones down their own length.
            var shoulder = new Vector3(side == "Left" ? -.17f : .17f, 1.55f, 0);
            var down = (points.Aggregate(Vector3.zero, (a, b) => a + b) / points.Count - shoulder).normalized;
            var tips = points.OrderByDescending(p => down.y < -.7f ? Vector3.Dot(p - shoulder, down) : Mathf.Abs(p.x)).ToArray();
            Vector3 Mean(IEnumerable<Vector3> set) { var a = set.ToArray(); return a.Aggregate(Vector3.zero, (x, y) => x + y) / a.Length; }
            Vector3 tip = Mean(tips.Take(20)), wrist = Mean(tips.Skip(tips.Length - 40));
            return (wrist, (tip - wrist).normalized, (tip - wrist).magnitude);
        }

        static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 100000);

        static void Refine(Body body, System.Func<Vector3, float> target)
        {
            var middle = new Dictionary<(int, int), int>();
            var shared = new Dictionary<Vector3Int, Vector3>();
            if (body.Round)
                for (int i = 0; i < body.P.Count; i++) { var k = Key(body.P[i]); shared.TryGetValue(k, out var n); shared[k] = n + body.N[i]; }
            int Split(int a, int b)
            {
                var m = (body.P[a] + body.P[b]) / 2;
                if (body.Round)
                {
                    // Pull the new point onto the curve both ends describe. Seams share one normal so they stay shut.
                    Vector3 na = shared[Key(body.P[a])].normalized, nb = shared[Key(body.P[b])].normalized;
                    if (Vector3.Dot(na, nb) > .35f)
                        m -= (na * Vector3.Dot(m - body.P[a], na) + nb * Vector3.Dot(m - body.P[b], nb)) * .3f;
                }
                if ((body.P[a] - body.P[b]).magnitude < target(m)) return -1;
                var key = a < b ? (a, b) : (b, a);
                if (middle.TryGetValue(key, out int at)) return at;
                return middle[key] = body.Add(m, (body.N[a] + body.N[b]).normalized, (body.Uv[a] + body.Uv[b]) / 2,
                    Mix(body.W[a], body.W[b]), (body.C[a] + body.C[b]) / 2, 0);
            }
            var output = new List<int>();
            void Tri(int a, int b, int c) { output.Add(a); output.Add(b); output.Add(c); }
            for (int t = 0; t < body.T.Count; t += 3)
            {
                int a = body.T[t], b = body.T[t + 1], c = body.T[t + 2];
                int ab = Split(a, b), bc = Split(b, c), ca = Split(c, a);
                int n = (ab < 0 ? 0 : 1) + (bc < 0 ? 0 : 1) + (ca < 0 ? 0 : 1);
                if (n == 0) { Tri(a, b, c); continue; }
                if (n == 3) { Tri(a, ab, ca); Tri(ab, b, bc); Tri(ca, bc, c); Tri(ab, bc, ca); continue; }
                // Rotate so the split edges lead.
                while (!(n == 1 ? ab >= 0 : ab >= 0 && bc >= 0)) (a, b, c, ab, bc, ca) = (b, c, a, bc, ca, ab);
                if (n == 1) { Tri(a, ab, c); Tri(ab, b, c); }
                else { Tri(ab, b, bc); Tri(a, ab, bc); Tri(a, bc, c); }
            }
            body.T = output;
        }

        static BoneWeight Mix(BoneWeight a, BoneWeight b)
        {
            var sum = new Dictionary<int, float>();
            void Add(int bone, float w) { if (w > 0) { sum.TryGetValue(bone, out float o); sum[bone] = o + w; } }
            Add(a.boneIndex0, a.weight0); Add(a.boneIndex1, a.weight1); Add(a.boneIndex2, a.weight2); Add(a.boneIndex3, a.weight3);
            Add(b.boneIndex0, b.weight0); Add(b.boneIndex1, b.weight1); Add(b.boneIndex2, b.weight2); Add(b.boneIndex3, b.weight3);
            var top = sum.OrderByDescending(x => x.Value).Take(4).ToArray();
            float all = top.Sum(x => x.Value);
            (int, float) At(int i) => i < top.Length ? (top[i].Key, top[i].Value / all) : (0, 0);
            var r = new BoneWeight();
            (r.boneIndex0, r.weight0) = At(0); (r.boneIndex1, r.weight1) = At(1); (r.boneIndex2, r.weight2) = At(2); (r.boneIndex3, r.weight3) = At(3);
            return r;
        }

        static void Renormal(Body body, Vector3[] before)
        {
            var sums = new Dictionary<Vector3Int, Vector3>();
            for (int t = 0; t < body.T.Count; t += 3)
            {
                int a = body.T[t], b = body.T[t + 1], c = body.T[t + 2];
                // Millimetre triangles: scale up or Vector3.normalized rounds them to zero.
                var n = Vector3.Cross(body.P[b] - body.P[a], body.P[c] - body.P[a]) * 1e6f;
                foreach (int i in new[] { a, b, c }) { var k = Key(before[i]); sums.TryGetValue(k, out var s); sums[k] = s + n; }
            }
            for (int i = 0; i < before.Length; i++)
            {
                float moved = Ease(.0004f, .002f, (body.P[i] - before[i]).magnitude);
                if (moved > 0 && sums.TryGetValue(Key(before[i]), out var n) && n.sqrMagnitude > 0)
                    body.N[i] = Vector3.Slerp(body.N[i], n.normalized, moved);
            }
        }

        static void Ball(Body body, Vector3 centre, float radius, BoneWeight w)
        {
            const int Rings = 10, Sides = 16;
            int start = body.P.Count;
            for (int r = 0; r <= Rings; r++)
                for (int s = 0; s <= Sides; s++)
                {
                    float polar = Mathf.PI * .62f * r / Rings, turn = 2 * Mathf.PI * s / Sides;
                    var n = new Vector3(Mathf.Sin(polar) * Mathf.Cos(turn), Mathf.Sin(polar) * Mathf.Sin(turn), Mathf.Cos(polar));
                    body.Add(centre + n * radius, n, new Vector2(n.x, n.y) * .5f + Vector2.one * .5f, w, Eyeball, 0);
                }
            Grid(body, start, Rings, Sides);
        }

        static void Grid(Body body, int start, int rows, int columns)
        {
            for (int r = 0; r < rows; r++)
                for (int s = 0; s < columns; s++)
                {
                    int a = start + r * (columns + 1) + s, b = a + columns + 1;
                    body.T.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
        }

        static void Mouth(Body body, Face face, float lipZ, Vector3 hinge, Quaternion fall, BoneWeight w, ref Unity.Mathematics.Random random)
        {
            // Throat: the inside of a bag behind the lips.
            const int Rings = 7, Sides = 18;
            int start = body.P.Count;
            var centre = new Vector3(0, face.Mouth, lipZ - .017f);
            for (int r = 0; r <= Rings; r++)
                for (int s = 0; s <= Sides; s++)
                {
                    float polar = Mathf.PI * .5f * r / Rings, turn = 2 * Mathf.PI * s / Sides;
                    var n = new Vector3(Mathf.Sin(polar) * Mathf.Cos(turn), Mathf.Sin(polar) * Mathf.Sin(turn), -Mathf.Cos(polar));
                    var p = centre + Vector3.Scale(n, new Vector3(face.Width + .002f, .007f, .046f));
                    p.z -= p.x * p.x * 14;
                    // The floor of the mouth goes down with the jaw.
                    p = hinge + Quaternion.Slerp(Quaternion.identity, fall, Ease(.25f, -.75f, n.y)) * (p - hinge);
                    body.Add(p, -n, Vector2.zero, w, Flesh, 1);
                }
            Grid(body, start, Rings, Sides);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 11; i++)
                {
                    if (random.NextFloat() < .16f) continue;
                    float u = (i - 5) / 5f, arc = u * 1.15f;
                    float radius = face.Width * .92f;
                    var root = new Vector3(Mathf.Sin(arc) * radius, 0, lipZ - .0065f - (1 - Mathf.Cos(arc)) * radius * 1.15f);
                    var facing = new Vector3(Mathf.Sin(arc), 0, Mathf.Cos(arc));
                    float up = row == 0 ? 1 : -1, length = random.NextFloat(.0062f, .0098f) * (Mathf.Abs(i - 5) == 3 ? 1.25f : 1);
                    root.y = Lip(face, root.x) + up * .0045f;
                    Tooth(body, root, facing, Vector3.down * up, length, random.NextFloat(.0019f, .0025f), random.NextFloat(-.18f, .18f), w,
                        row == 0 ? null : p => hinge + fall * (p - hinge));
                }
        }

        static void Tooth(Body body, Vector3 root, Vector3 facing, Vector3 down, float length, float half, float lean, BoneWeight w, System.Func<Vector3, Vector3> move)
        {
            const int Rows = 4, Sides = 7;
            var side = Vector3.Cross(facing, down).normalized;
            down = (down + side * lean).normalized;
            int start = body.P.Count;
            for (int r = 0; r <= Rows; r++)
                for (int s = 0; s <= Sides; s++)
                {
                    float v = r / (float)Rows, turn = 2 * Mathf.PI * s / Sides, taper = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(v, 4))) * Mathf.Lerp(.8f, 1, v);
                    var n = side * Mathf.Cos(turn) + facing * Mathf.Sin(turn);
                    var p = root + down * (v * length) + side * (Mathf.Cos(turn) * half * taper) + facing * (Mathf.Sin(turn) * half * .62f * taper);
                    if (move != null) p = move(p);
                    body.Add(p, n, new Vector2(.5f, v), w, Bone, .75f * (1 - v));
                }
            Grid(body, start, Rows, Sides);
        }

        /// <summary>Brings a hand to its true size about the wrist and lets the fingers hang half closed.</summary>
        static void Fit(Body body, Face face, Dictionary<string, int> slot, string[] names, string side, Matrix4x4 toRest, Matrix4x4[] binds, Vector3 axis)
        {
            float out_ = side == "Left" ? -1 : 1;
            float Held(BoneWeight w)
            {
                float sum = 0;
                foreach (var (bone, weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                    if (names[bone].StartsWith(side) && new[] { "Hand", "Index", "Thumb" }.Any(names[bone].Contains)) sum += weight;
                return sum;
            }
            // The reef weed that hangs from a sleeve is not part of the hand.
            var held = Enumerable.Range(0, body.P.Count).Select(i => body.C[i].a > .5f ? 0 : Held(body.W[i])).ToArray();
            var wrist = face.Id == "Undead" ? new Vector3(out_ * .430f, 1.073f, .048f)
                : toRest.MultiplyPoint3x4(binds[slot[side + "Hand"]].inverse.GetColumn(3));
            var own = Enumerable.Range(0, body.P.Count).Where(i => held[i] > .5f && body.C[i].b < .5f).ToArray();
            for (int pass = 0; pass < 3; pass++)
            {
                var tip = own.OrderByDescending(i => Vector3.Dot(body.P[i] - wrist, axis)).Take(12).Aggregate(Vector3.zero, (a, i) => a + body.P[i]) / Mathf.Min(12, own.Length);
                axis = (tip - wrist).normalized;
            }
            // The Undead is measured from the skeleton's wrist too, a little below the real one.
            float below = Mathf.Max(0, Vector3.Dot(toRest.MultiplyPoint3x4(binds[slot[side + "Hand"]].inverse.GetColumn(3)) - wrist, axis));
            float length = own.Max(i => Vector3.Dot(body.P[i] - wrist, axis)), scale = (face.Hand + below) / length;
            // Deckhand and Fisherman were modelled with their palms forward, the rest with the thumb forward.
            var back = face.Id is "Deckhand" or "Fisherman" ? Vector3.back : axis.y < -.7f ? Vector3.right * out_ : Vector3.up;
            var palm = -Vector3.ProjectOnPlane(back, axis).normalized;
            const float Knuckle = .50f, Close = 46 * Mathf.Deg2Rad;
            for (int i = 0; i < body.P.Count; i++)
            {
                if (held[i] <= 0) continue;
                var from = body.P[i] - wrist;
                float along = Vector3.Dot(from, axis) / length, bent = Mathf.Max(0, along - Knuckle);
                var to = from;
                if (bent > 0)
                {
                    float rate = Close / (1 - Knuckle), angle = bent * rate, deep = Vector3.Dot(from, palm);
                    var turn = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.Cross(axis, palm));
                    to = from - axis * (bent * length) - palm * deep
                        + (axis * Mathf.Sin(angle) + palm * (1 - Mathf.Cos(angle))) * (length / rate) + turn * palm * deep;
                    body.N[i] = Vector3.Slerp(body.N[i], turn * body.N[i], held[i]).normalized;
                }
                body.P[i] = wrist + Vector3.Lerp(from, to * scale, held[i]);
            }
            Debug.Log($"HAND {face.Id} {side} {length * 100:F1} cm to {(face.Hand + below) * 100:F1} cm");
        }

        static void Claws(Body body, int count, (Vector3 wrist, Vector3 axis, float length) hand, ref Unity.Mathematics.Random random)
        {
            float side = Mathf.Sign(hand.wrist.x);
            var own = Enumerable.Range(0, count).Where(i => Mathf.Sign(body.P[i].x) == side && body.C[i].r > .4f &&
                Vector3.Dot(body.P[i] - hand.wrist, hand.axis) > hand.length * .3f).ToArray();
            var tips = new List<int>();
            foreach (int i in own.OrderByDescending(i => Vector3.Dot(body.P[i] - hand.wrist, hand.axis)))
            {
                if (tips.Count == 5) break;
                if (tips.Any(t => (body.P[t] - body.P[i]).magnitude < .0125f)) continue;
                float reach = Vector3.Dot(body.P[i] - hand.wrist, hand.axis);
                if (own.Any(j => (body.P[j] - body.P[i]).magnitude < .013f && Vector3.Dot(body.P[j] - hand.wrist, hand.axis) > reach + .0002f)) continue;
                tips.Add(i);
            }
            foreach (int tip in tips)
            {
                var near = own.Where(j => (body.P[j] - body.P[tip]).magnitude < .02f).Select(j => body.P[j]).ToArray();
                var middle = near.Aggregate(Vector3.zero, (a, b) => a + b) / near.Length;
                var along = (body.P[tip] - middle).normalized;
                // Nails sit on the back of the finger and hook toward the palm.
                var backside = Vector3.ProjectOnPlane(hand.axis.y < -.7f ? Vector3.right * side : Vector3.up, along).normalized;
                var across = Vector3.Cross(along, backside);
                float length = random.NextFloat(.012f, .021f);
                const int Rows = 5, Sides = 6;
                int start = body.P.Count;
                for (int r = 0; r <= Rows; r++)
                    for (int s = 0; s <= Sides; s++)
                    {
                        float v = r / (float)Rows, turn = 2 * Mathf.PI * s / Sides, width = .0037f * (1 - v * .93f);
                        var n = across * Mathf.Cos(turn) + backside * Mathf.Sin(turn);
                        var p = body.P[tip] + along * (v * length - .0065f) + backside * (.0014f - v * v * length * .32f)
                            + across * (Mathf.Cos(turn) * width) + backside * (Mathf.Sin(turn) * width * .5f);
                        body.Add(p, n, new Vector2(0, v), body.W[tip], Bone, .55f + .4f * v);
                    }
                Grid(body, start, Rows, Sides);
            }
        }

        static void Growth(Body body, int count, Face face, string[] names, ref Unity.Mathematics.Random random)
        {
            var trunk = Enumerable.Range(0, count).Where(i => Mathf.Abs(body.P[i].x) < .36f && body.P[i].y > face.Hem && body.P[i].y < 1.62f && body.C[i].r < .75f).ToArray();
            // Arms are modelled straight out. Weed rooted on a sleeve would swing level when the arm hangs.
            bool Sleeve(int bone) => new[] { "Arm", "Hand", "Index", "Thumb" }.Any(names[bone].Contains);
            float OnArm(BoneWeight w) => (Sleeve(w.boneIndex0) ? w.weight0 : 0) + (Sleeve(w.boneIndex1) ? w.weight1 : 0) +
                (Sleeve(w.boneIndex2) ? w.weight2 : 0) + (Sleeve(w.boneIndex3) ? w.weight3 : 0);
            trunk = trunk.Where(i => OnArm(body.W[i]) < .12f).ToArray();
            var high = trunk.Where(i => body.P[i].y > 1.40f && body.N[i].y > .1f).ToArray();
            // Follow the cloth down so the strand bends with the chest and never cuts through it.
            void Strand(int from, float length, float width, Color colour, bool textured, uint wave)
            {
                const float Step = .022f;
                int rows = Mathf.Max(3, Mathf.RoundToInt(length / Step));
                var at = body.P[from];
                var outward = body.N[from]; var weight = body.W[from];
                int start = body.P.Count;
                for (int r = 0; r <= rows; r++)
                {
                    float v = r / (float)rows;
                    if (r > 0)
                    {
                        var goal = at + Vector3.down * Step + new Vector3(Mathf.Sin(wave + r * 1.3f), 0, Mathf.Cos(wave * 2 + r)) * .003f;
                        int best = -1; float closest = .0016f;
                        foreach (int i in trunk)
                        {
                            float d = (body.P[i] - goal).sqrMagnitude;
                            if (d < closest) { closest = d; best = i; }
                        }
                        if (best >= 0)
                        {
                            outward = Vector3.Slerp(outward, body.N[best], .5f).normalized; weight = body.W[best];
                            float depth = Vector3.Dot(goal - body.P[best], body.N[best]);
                            goal += body.N[best] * Mathf.Clamp(.007f - depth, 0, .02f);
                        }
                        at = goal;
                    }
                    var flat = Vector3.ProjectOnPlane(outward, Vector3.up).normalized;
                    if (flat.sqrMagnitude < .5f) flat = Vector3.forward;
                    var across = Quaternion.AngleAxis(Mathf.Sin(wave + r * .9f) * 34, Vector3.up) * Vector3.Cross(Vector3.up, flat);
                    float half = width * .5f * (1 - .85f * v * v) * (1 + .3f * Mathf.Sin(r * 2.1f + wave));
                    for (int s = 0; s < 2; s++)
                        body.Add(at + outward * .004f + across * (s == 0 ? -half : half), flat,
                            textured ? body.Uv[from] + new Vector2(s * .008f, v * .03f) : new Vector2(s, v * length * 9), weight, colour, 0);
                }
                Grid(body, start, rows, 1);
            }
            for (int k = 0; k < 9; k++) Strand(high[random.NextInt(high.Length)], random.NextFloat(.16f, .52f), random.NextFloat(.010f, .021f), Weed, false, random.NextUInt(100));
            // Rags along every edge the cloth ends at.
            var hem = Enumerable.Range(0, count).Where(i => Mathf.Abs(body.P[i].x) < .3f && Mathf.Abs(body.P[i].y - face.Hem) < .025f && body.N[i].y < .5f).ToArray();
            if (hem.Length > 0)
                for (int k = 0; k < 16; k++) Strand(hem[random.NextInt(hem.Length)], random.NextFloat(.07f, .2f), random.NextFloat(.014f, .034f), Cloth, true, random.NextUInt(100));

            for (int k = 0; k < 7; k++)
            {
                int seed = high[random.NextInt(high.Length)];
                var colony = trunk.Where(i => (body.P[i] - body.P[seed]).magnitude < .04f).ToArray();
                for (int b = 0; b < 9; b++)
                {
                    int i = colony[random.NextInt(colony.Length)];
                    float radius = random.NextFloat(.0032f, .0075f), height = radius * random.NextFloat(.8f, 1.4f);
                    var n = body.N[i]; var x = Vector3.Cross(n, Mathf.Abs(n.y) > .9f ? Vector3.right : Vector3.up).normalized; var y = Vector3.Cross(n, x);
                    const int Sides = 7;
                    int start = body.P.Count;
                    for (int r = 0; r < 4; r++)
                        for (int s = 0; s <= Sides; s++)
                        {
                            float turn = 2 * Mathf.PI * s / Sides, ridge = 1 + .16f * (s % 2);
                            float wide = r == 0 ? 1.1f : r == 1 ? .62f : r == 2 ? .44f : .1f, tall = r == 0 ? -.1f : r == 3 ? .45f : 1;
                            var ring = x * Mathf.Cos(turn) + y * Mathf.Sin(turn);
                            body.Add(body.P[i] + ring * (radius * wide * ridge) + n * (height * tall), (ring + n * .5f).normalized, new Vector2(s, tall), body.W[i], new Color(0, 0, .55f, 0), r == 3 ? .9f : 0);
                        }
                    Grid(body, start, 3, Sides);
                }
            }
        }
    }
}
