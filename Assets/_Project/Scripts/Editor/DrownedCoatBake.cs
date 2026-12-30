using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Fits the coated Drowned to the shared 34-bone rig. They were generated in an A-pose, so the bind
    /// skeleton is bent to meet the model instead of flattening its sleeves into a T-pose.
    /// </summary>
    public static class DrownedCoatBake
    {
        const string Base = "Assets/_Project/Characters/Drowned/";
        const float Height = 1.9f;

        readonly struct Body
        {
            internal readonly string Id;
            // Right-hand joints of the model, metres. The left side mirrors them.
            internal readonly Vector3 Shoulder, Wrist, Fingertip, Hip, Ankle, Head;
            internal readonly float SleeveRadius, LegRadius;
            internal Body(string id, Vector3 shoulder, Vector3 wrist, Vector3 fingertip, Vector3 hip, Vector3 ankle, Vector3 head,
                float sleeveRadius, float legRadius)
            {
                Id = id; Shoulder = shoulder; Wrist = wrist; Fingertip = fingertip; Hip = hip; Ankle = ankle; Head = head;
                SleeveRadius = sleeveRadius; LegRadius = legRadius;
            }
        }

        static readonly Body[] Bodies =
        {
            new("Merchant", new(.215f,1.52f,-.05f), new(.735f,1.295f,.055f), new(.917f,1.183f,.10f),
                new(.125f,.978f,-.03f), new(.205f,.141f,-.081f), new(0,1.655f,.03f), .095f, .125f),
            new("Passenger", new(.172f,1.54f,-.055f), new(.70f,1.33f,.035f), new(.88f,1.243f,.075f),
                new(.110f,.978f,-.03f), new(.133f,.141f,-.05f), new(0,1.660f,.005f), .075f, .085f),
            // Came with its own skeleton and weights, which are kept.
            new("Undead", new(.167f,1.559f,-.011f), new(.430f,1.073f,.048f), new(.50f,.935f,.10f),
                new(.100f,1.050f,.015f), new(.140f,.137f,-.085f), new(0,1.68f,.035f), 0, 0)
        };

        [MenuItem("TheLightHouse/Characters/Bake coated Drowned")]
        public static void Run()
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/DrownedShallowsVisual.prefab");
            var skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x => x.name.Contains("LOD0"));
            foreach (var body in Bodies) Bake(body, skin);
            AssetDatabase.SaveAssets();
        }

        static void Bake(Body body, SkinnedMeshRenderer skin)
        {
            string root = Base + body.Id + "/", path = root + "Drowned_" + body.Id + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.isReadable = true;
            importer.SaveAndReimport();
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var rigged = asset.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var model = rigged ? (Component)rigged : asset.GetComponentInChildren<MeshFilter>();
            var mesh = Object.Instantiate(rigged ? rigged.sharedMesh : ((MeshFilter)model).sharedMesh);
            var bones = skin.bones;
            var slot = bones.Select((b, i) => (b.name, i)).ToDictionary(x => x.name, x => x.i);
            var toModel = Matrix4x4.Scale(Vector3.one * Height) * model.transform.localToWorldMatrix;
            var toSkin = skin.transform.worldToLocalMatrix * toModel;
            var points = mesh.vertices.Select(v => toModel.MultiplyPoint3x4(v)).ToArray();
            var normalMatrix = toSkin.inverse.transpose;
            var vertices = mesh.vertices.Select(v => toSkin.MultiplyPoint3x4(v)).ToArray();
            var normals = mesh.normals.Select(n => normalMatrix.MultiplyVector(n).normalized).ToArray();
            var weights = new BoneWeight[vertices.Length];
            if (rigged) weights = Borrow(mesh.boneWeights, rigged.bones, slot);
            else for (int i = 0; i < weights.Length; i++) weights[i] = Weigh(body, points[i], slot);

            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.bindposes = Binds(body, skin, slot);
            weights = DrownedWardrobeBake.Relax(weights, vertices, mesh.triangles, bones.Length, rigged ? 1 : 7);
            mesh.boneWeights = weights;
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            string folder = root + "Resources/";
            if (!AssetDatabase.IsValidFolder(root + "Resources")) AssetDatabase.CreateFolder(root.TrimEnd('/'), "Resources");
            DrownedWardrobeBake.Save(mesh, folder + body.Id + ".asset");
            // Keep more of the face than of the coat, which hides its missing folds in the dark.
            var far = DrownedWardrobeBake.Distant(mesh, skin.transform, y => y > 1.56f ? 2 : 1);
            DrownedWardrobeBake.Save(far, folder + body.Id + "Far.asset");
            Dress(body.Id, root, folder);
            importer.isReadable = false;
            importer.SaveAndReimport();
            Debug.Log($"COAT {body.Id} {vertices.Length} vertices, {mesh.triangles.Length / 3} near and {far.triangles.Length / 3} far triangles");
        }

        /// <summary>Carries a generated skeleton's weights over to the shared rig, which has fewer bones.</summary>
        static BoneWeight[] Borrow(BoneWeight[] source, Transform[] bones, Dictionary<string, int> slot)
        {
            int Match(string name)
            {
                name = name.Replace("_", "");
                if (name.EndsWith("Eye")) name = "Head";
                if (name.StartsWith("NeckTwist")) name = "Neck";
                name = name.Replace("UpperChest", "Chest").Replace("Middle", "Index").Replace("Ring", "Index").Replace("Pinky", "Index").Replace("DistalEnd", "Distal").Replace("ToesEnd", "Toes");
                return slot[name];
            }
            var map = bones.Select(b => Match(b.name)).ToArray();
            return source.Select(w =>
            {
                var parts = new Dictionary<int, float>();
                foreach (var (bone, weight) in new[] { (w.boneIndex0, w.weight0), (w.boneIndex1, w.weight1), (w.boneIndex2, w.weight2), (w.boneIndex3, w.weight3) })
                    if (weight > 0) { parts.TryGetValue(map[bone], out float old); parts[map[bone]] = old + weight; }
                return Pack(parts);
            }).ToArray();
        }

        static void Dress(string id, string root, string folder)
        {
            Texture2D Map(string suffix, bool colour, bool normal)
            {
                string file = root + "Textures/" + id + "_" + suffix;
                var texture = (TextureImporter)AssetImporter.GetAtPath(file);
                if (!texture) return null;
                texture.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                texture.sRGBTexture = colour;
                texture.maxTextureSize = colour ? 2048 : 1024;
                texture.SaveAndReimport();
                return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
            }
            var colour = Map("basecolor.jpg", true, false);
            var bump = Map("normal.jpg", false, true);
            var metal = Map("metal.png", false, false);
            // The merchant keeps his material and its GUID. Only the pictures behind it changed.
            string file = folder + id + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(file)) return;
            AssetDatabase.CopyAsset(Base + "Merchant/Resources/Merchant.mat", file);
            var material = AssetDatabase.LoadAssetAtPath<Material>(file);
            material.SetTexture("_BaseMap", colour);
            material.SetTexture("_MainTex", colour);
            material.SetTexture("_BumpMap", bump);
            material.SetTexture("_MetallicGlossMap", metal);
            EditorUtility.SetDirty(material);
        }

        static Vector3 Side(Vector3 v, float side) => new(v.x * side, v.y, v.z);

        static Matrix4x4[] Binds(Body body, SkinnedMeshRenderer skin, Dictionary<string, int> slot)
        {
            var bones = skin.bones;
            var rest = bones.Select(b => b.position).ToArray();
            var at = (Vector3[])rest.Clone();
            var turn = Enumerable.Repeat(Quaternion.identity, bones.Length).ToArray();
            at[slot["Head"]] = body.Head;
            foreach (string name in new[] { "Left", "Right" })
            {
                float side = name == "Left" ? -1 : 1;
                int I(string bone) => slot[name + bone];
                Vector3 shoulder = Side(body.Shoulder, side), wrist = Side(body.Wrist, side), tip = Side(body.Fingertip, side);
                var sleeve = Quaternion.FromToRotation(rest[I("Hand")] - rest[I("UpperArm")], wrist - shoulder);
                float bend = (rest[I("LowerArm")] - rest[I("UpperArm")]).magnitude / (rest[I("Hand")] - rest[I("UpperArm")]).magnitude;
                at[I("UpperArm")] = shoulder;
                at[I("LowerArm")] = Vector3.Lerp(shoulder, wrist, bend);
                at[I("Hand")] = wrist;
                turn[I("UpperArm")] = turn[I("LowerArm")] = sleeve;
                var palm = Quaternion.FromToRotation(rest[I("IndexProximal")] - rest[I("Hand")], tip - wrist);
                turn[I("Hand")] = palm;
                foreach (string digit in new[] { "Thumb", "Index" })
                    foreach (string joint in new[] { "Proximal", "Intermediate", "Distal" })
                    {
                        int k = I(digit + joint);
                        at[k] = wrist + palm * (rest[k] - rest[I("Hand")]);
                        turn[k] = palm;
                    }
                Vector3 hip = Side(body.Hip, side), ankle = Side(body.Ankle, side);
                var leg = Quaternion.FromToRotation(rest[I("Foot")] - rest[I("UpperLeg")], ankle - hip);
                float knee = (rest[I("LowerLeg")] - rest[I("UpperLeg")]).magnitude / (rest[I("Foot")] - rest[I("UpperLeg")]).magnitude;
                at[I("UpperLeg")] = hip;
                at[I("LowerLeg")] = Vector3.Lerp(hip, ankle, knee);
                at[I("Foot")] = ankle;
                at[I("Toes")] = ankle + rest[I("Toes")] - rest[I("Foot")];
                turn[I("UpperLeg")] = turn[I("LowerLeg")] = leg;
            }
            return bones.Select((b, i) =>
                (Matrix4x4.TRS(at[i], turn[i], Vector3.one) * Matrix4x4.Translate(-rest[i]) * b.localToWorldMatrix).inverse *
                skin.transform.localToWorldMatrix).ToArray();
        }

        static float Ease(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        static BoneWeight Weigh(Body body, Vector3 p, Dictionary<string, int> slot)
        {
            var parts = new Dictionary<int, float>();
            void Add(string bone, float weight)
            {
                if (weight <= 0) return;
                parts.TryGetValue(slot[bone], out float old);
                parts[slot[bone]] = old + weight;
            }
            string near = p.x < 0 ? "Left" : "Right";
            var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);

            // Sleeve. Distance below its axis separates the armpit from the coat beside it.
            var axis = body.Wrist - body.Shoulder;
            float length = axis.magnitude;
            axis /= length;
            var offset = q - body.Shoulder;
            float along = Vector3.Dot(offset, axis);
            var down = Vector3.Cross(axis, Vector3.forward).normalized;
            if (down.y > 0) down = -down;
            float below = Vector3.Dot(offset, down);
            float arm = q.y < 1.05f ? 0 : Ease(-.03f, .13f, along) *
                Mathf.Max(1 - Ease(body.SleeveRadius * .75f, body.SleeveRadius * 1.6f, below), Ease(.20f, .27f, along));
            if (arm > 0)
            {
                float elbow = length * .518f;
                float lower = Ease(elbow - .08f, elbow + .08f, along), hand = Ease(length - .035f, length + .035f, along);
                Add(near + "UpperArm", arm * (1 - lower));
                Add(near + "LowerArm", arm * lower * (1 - hand));
                Add(near + "Hand", arm * lower * hand);
            }
            float trunk = 1 - arm;
            if (trunk <= 0) return Pack(parts);

            // Trunk.
            float legs = 1 - Ease(.70f, 1.0f, p.y);
            float spine = Ease(1.04f, 1.2f, p.y), chest = Ease(1.18f, 1.36f, p.y);
            float neck = Ease(1.5f, 1.6f, p.y) * (1 - Ease(.10f, .16f, q.x)), head = neck * Ease(1.585f, 1.67f, p.y);
            float yoke = Ease(.07f, .20f, q.x) * Ease(1.36f, 1.5f, p.y) * (1 - neck);
            Add("Hips", trunk * (1 - legs) * (1 - spine));
            Add("Spine", trunk * spine * (1 - chest));
            Add(near + "Shoulder", trunk * chest * yoke);
            Add("Chest", trunk * chest * (1 - yoke) * (1 - neck));
            Add("Neck", trunk * chest * (1 - yoke) * (neck - head));
            Add("Head", trunk * chest * (1 - yoke) * head);
            if (legs <= 0) return Pack(parts);

            // Cloth hangs between both thighs. A leg inside it belongs to one side.
            float drop = Mathf.InverseLerp(body.Hip.y, body.Ankle.y, p.y);
            var limb = Vector3.Lerp(body.Hip, body.Ankle, drop);
            float right = new Vector2(p.x - limb.x, p.z - limb.z).magnitude, left = new Vector2(p.x + limb.x, p.z - limb.z).magnitude;
            float share = Mathf.Pow(left, 4) / Mathf.Max(1e-9f, Mathf.Pow(left, 4) + Mathf.Pow(right, 4));
            bool boot = p.y < .4f;
            if (boot) share = p.x > 0 ? 1 : 0;
            float cloth = boot ? 0 : Ease(body.LegRadius, body.LegRadius * 1.25f, Mathf.Min(left, right));
            foreach (bool isRight in new[] { true, false })
            {
                float weight = trunk * legs * (isRight ? share : 1 - share);
                string side = isRight ? "Right" : "Left";
                float shin = (1 - Ease(.45f, .63f, p.y)) * (1 - cloth), foot = shin * (1 - Ease(.08f, .21f, p.y));
                float toe = p.y < .17f ? foot * Ease(body.Ankle.z + .13f, body.Ankle.z + .23f, p.z) : 0;
                Add(side + "UpperLeg", weight * (1 - shin));
                Add(side + "LowerLeg", weight * (shin - foot));
                Add(side + "Foot", weight * (foot - toe));
                Add(side + "Toes", weight * toe);
            }
            return Pack(parts);
        }

        static BoneWeight Pack(Dictionary<int, float> parts)
        {
            var best = parts.OrderByDescending(x => x.Value).Take(4).ToArray();
            float sum = best.Sum(x => x.Value);
            (int bone, float weight) Get(int i) => i < best.Length ? (best[i].Key, best[i].Value / sum) : (0, 0);
            var (a, wa) = Get(0); var (b, wb) = Get(1); var (c, wc) = Get(2); var (d, wd) = Get(3);
            return new BoneWeight { boneIndex0 = a, boneIndex1 = b, boneIndex2 = c, boneIndex3 = d, weight0 = wa, weight1 = wb, weight2 = wc, weight3 = wd };
        }
    }
}
