using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Gives Crane's night form a mouth that tears open and a brow that comes down. The model has closed lips,
    /// so the thin faces between them become the dark inside of the mouth when the jaw drops.
    /// </summary>
    public static class CaptainMouth
    {
        const string Boss = "Assets/_Project/Prefabs/Characters/ThomasCraneBossVisual.prefab", Art = "Assets/_Project/Art/Characters/ThomasCrane_Zombie/";
        static readonly Vector2 Mouth = new(.009f, 1.731f);
        static float Ease(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        [MenuItem("TheLightHouse/Characters/Give the Captain His Anger")]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(Boss);
            try
            {
                var skin = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).OrderBy(s => s.name).First();
                var mesh = skin.sharedMesh;
                Dark();
                if (mesh.GetBlendShapeIndex("Snarl") >= 0) { Debug.Log("CAPTAIN MOUTH is already there."); return; }
                Open(mesh, skin.bones);
                EditorUtility.SetDirty(mesh);
                skin.sharedMaterials = new[] { skin.sharedMaterials[0], Dark() };
                PrefabUtility.SaveAsPrefabAsset(root, Boss);
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>The living face only knows how to raise its brow. This draws it down and together.</summary>
        [MenuItem("TheLightHouse/Characters/Give Crane His Frown")]
        public static void Frown()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/Characters/ThomasCrane_Stalker/Meshes/Crane Hung Coat.asset");
            if (mesh.GetBlendShapeIndex("Scowl") >= 0) { Debug.Log("CRANE FROWN is already there."); return; }
            Readable(mesh, true);
            try
            {
                var points = mesh.vertices;
                var lift = new Vector3[points.Length];
                mesh.GetBlendShapeFrameVertices(mesh.GetBlendShapeIndex("BrowLift"), 0, lift, null, null);
                float most = lift.Max(v => v.magnitude);
                var up = lift.OrderByDescending(v => v.magnitude).First().normalized;
                var brow = Enumerable.Range(0, points.Length).Where(i => lift[i].magnitude > most * .15f).Select(i => points[i].x).ToArray();
                float middle = (brow.Min() + brow.Max()) * .5f, half = (brow.Max() - brow.Min()) * .5f;
                var offsets = new Vector3[points.Length];
                for (int i = 0; i < offsets.Length; i++)
                {
                    float share = lift[i].magnitude / most, x = (points[i].x - middle) / half, side = Mathf.Abs(x);
                    if (share <= .01f) continue;
                    float inner = 1 - Ease(.12f, .75f, side);
                    offsets[i] = share * (-.005f * (inner - .15f * (1 - inner)) * up - Vector3.right * (Mathf.Sign(x) * .003f * inner * Ease(0, .12f, side)));
                }
                mesh.AddBlendShapeFrame("Scowl", 100, offsets, null, null);
            }
            finally { Readable(mesh, false); }
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();
        }

        static void Readable(Mesh mesh, bool on)
        {
            var fields = new SerializedObject(mesh);
            fields.FindProperty("m_IsReadable").boolValue = on;
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material Dark()
        {
            string file = Art + "Materials/Captain Mouth.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(file);
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!material) AssetDatabase.CreateAsset(material = new Material(shader), file);
            // No lamp reaches the back of his throat.
            material.shader = shader;
            material.SetColor("_BaseColor", new Color(.010f, .003f, .003f));
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Open(Mesh mesh, Transform[] bones)
        {
            // His face as it stands at rest: level, and in metres from the floor.
            var bind = mesh.bindposes.Select(b => b.inverse).ToArray();
            Vector3 At(int i) => bind[i].GetColumn(3);
            Vector3 Rest(int i)
            {
                int parent = Array.IndexOf(bones, bones[i].parent);
                return parent < 0 ? At(i) : Rest(parent) + Quaternion.Inverse(bind[parent].rotation) * (At(i) - At(parent));
            }
            int head = Array.FindIndex(bones, b => b.name == "Head");
            var rest = Rest(head);
            var turn = bind[head].rotation;
            var face = mesh.vertices.Select(v => rest + Quaternion.Inverse(turn) * (v - At(head))).ToArray();
            float front = face.Where(v => Mathf.Abs(v.x - Mouth.x) < .012f && Mathf.Abs(v.y - Mouth.y) < .012f).Max(v => v.z);

            var offsets = new Vector3[face.Length];
            var lower = new float[face.Length];
            for (int i = 0; i < face.Length; i++)
            {
                float x = face[i].x - Mouth.x, y = face[i].y - Mouth.y, side = Mathf.Abs(x), sign = Mathf.Sign(x);
                float deep = Ease(front - .060f, front - .022f, face[i].z);
                float jaw = lower[i] = deep * (1 - Ease(.030f, .062f, side)) * (1 - Ease(-.055f, -.085f, y)) * Ease(.0015f, -.0035f, y);
                float lip = deep * Ease(-.0035f, .0015f, y) * (1 - Ease(.012f, .05f, y)) * (1 - Ease(.02f, .05f, side));
                float brow = Ease(front - .07f, front - .03f, face[i].z) * Ease(.078f, .088f, y) * (1 - Ease(.100f, .118f, y)) * (1 - Ease(.040f, .065f, side));
                float inner = 1 - Ease(.006f, .040f, side);
                offsets[i] = turn * (new Vector3(0, -.026f * jaw * (1 - .35f * Ease(.01f, .04f, side)), -.0065f * jaw) +
                    new Vector3(sign * .002f, .006f * (.55f + .45f * Ease(0, .02f, side)), .001f) * lip +
                    new Vector3(-sign * .004f, -.008f * (.35f + .65f * inner), .004f * inner) * brow);
            }
            mesh.AddBlendShapeFrame("Snarl", 100, offsets, null, null);

            var faces = mesh.triangles.Select((v, i) => (v, i)).GroupBy(t => t.i / 3, t => t.v).Select(g => g.ToArray());
            var split = faces.ToLookup(t => t.Max(v => lower[v]) - t.Min(v => lower[v]) > .5f);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(split[false].SelectMany(t => t).ToArray(), 0);
            mesh.SetTriangles(split[true].SelectMany(t => t).ToArray(), 1);
            Debug.Log($"CAPTAIN MOUTH {split[true].Count()} faces open, front {front:F3}");
        }
    }
}
