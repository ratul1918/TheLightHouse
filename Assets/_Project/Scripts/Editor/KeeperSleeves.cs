using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Cuts Daniel's posed sleeves again: thinner toward the elbow, gathered at the cuff, in the waxed cotton drawn by
    /// tools/art/woven_cloth.py. The same run makes the jute of the sandbags. The posed sources are never changed.
    /// </summary>
    public static class KeeperSleeves
    {
        const string Art = "Assets/_Project/Art/Characters/DanielHale_FPV/", Cloth = "Assets/_Project/Art/Textures/Cloth/";
        const int Around = 56, Along = 84;

        [MenuItem("TheLightHouse/Characters/Tailor Daniel's Sleeves")]
        public static void Run()
        {
            foreach (string id in new[] { "waxed_cotton", "sack_jute" })
            {
                var normal = (TextureImporter)AssetImporter.GetAtPath(Cloth + id + "_normal.jpg");
                if (normal.textureType != TextureImporterType.NormalMap) { normal.textureType = TextureImporterType.NormalMap; normal.SaveAndReimport(); }
                var mask = (TextureImporter)AssetImporter.GetAtPath(Cloth + id + "_mask.png");
                if (mask.sRGBTexture) { mask.sRGBTexture = false; mask.SaveAndReimport(); }
            }
            Texture2D Map(string id, string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>(Cloth + id + "_" + kind);

            var coat = AssetDatabase.LoadAssetAtPath<Material>(Art + "PosedTorch/Oilskin.mat");
            coat.SetTexture("_BaseMap", Map("waxed_cotton", "color.jpg"));
            coat.SetTexture("_BumpMap", Map("waxed_cotton", "normal.jpg"));
            coat.EnableKeyword("_NORMALMAP");
            coat.SetFloat("_BumpScale", 1);
            coat.SetFloat("_Smoothness", .26f);
            coat.SetColor("_BaseColor", new Color(.43f, .42f, .44f));
            EditorUtility.SetDirty(coat);

            const string Bags = "Assets/_Project/Resources/HarrowDress/sack_jute.mat";
            var jute = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Resources/HarrowDress/forest_ground_04.mat")) { name = "sack_jute" };
            jute.SetTexture("_BaseMap", Map("sack_jute", "color.jpg"));
            jute.SetTexture("_BumpMap", Map("sack_jute", "normal.jpg"));
            jute.SetTexture("_Mask", Map("sack_jute", "mask.png"));
            jute.SetFloat("_BumpScale", 1.1f);
            jute.SetFloat("_Exposure", .18f);
            DrownedWardrobeBake.Save(jute, Bags);

            Fit("PosedHands/Sleeve", "PosedHands/DanielHands.prefab", .78f);
            Fit("PosedTorch/Oilskin", "PosedTorch/DanielTorch.prefab", .84f);
            AssetDatabase.SaveAssets();
        }

        static void Fit(string source, string prefab, float elbow)
        {
            var mesh = Cut(AssetDatabase.LoadAssetAtPath<Mesh>(Art + source + ".asset"), elbow);
            string file = Art + source + "Fine.asset";
            DrownedWardrobeBake.Save(mesh, file);
            mesh = AssetDatabase.LoadAssetAtPath<Mesh>(file);
            string name = source[(source.IndexOf('/') + 1)..];
            var root = PrefabUtility.LoadPrefabContents(Art + prefab);
            foreach (var part in root.GetComponentsInChildren<MeshFilter>(true))
                if (part.name == name) part.sharedMesh = mesh;
            PrefabUtility.SaveAsPrefabAsset(root, Art + prefab);
            PrefabUtility.UnloadPrefabContents(root);
        }

        static Mesh Cut(Mesh source, float elbow)
        {
            // The posed sleeve is a few rings across the arm. Each becomes a centre and a half width and height.
            var rings = source.vertices.GroupBy(p => Mathf.RoundToInt(p.z * 500)).OrderByDescending(g => g.Key).Select(g =>
            {
                float x0 = g.Min(p => p.x), x1 = g.Max(p => p.x), y0 = g.Min(p => p.y), y1 = g.Max(p => p.y);
                return (z: g.Average(p => p.z), at: new Vector2(x0 + x1, y0 + y1) * .5f, half: new Vector2(x1 - x0, y1 - y0) * .5f);
            }).ToArray();
            float front = rings[0].z, back = rings[^1].z, length = front - back;
            (Vector2 at, Vector2 half) Section(float z)
            {
                int k = 0;
                while (k < rings.Length - 2 && z < rings[k + 1].z) k++;
                float t = Mathf.InverseLerp(rings[k].z, rings[k + 1].z, z);
                return (Vector2.Lerp(rings[k].at, rings[k + 1].at, t), Vector2.Lerp(rings[k].half, rings[k + 1].half, t));
            }
            // The cloth is pushed up the arm, so it lies in slanting rolls that are close at the wrist and wide at the elbow.
            float Fold(float a, float s)
            {
                float slant = s * 62 + .9f * Mathf.Sin(a + 1.1f) + .55f * Mathf.Sin(2 * a - s * 21);
                float roll = Mathf.Pow(.5f + .5f * Mathf.Sin(slant), 1.7f) - .42f;
                float second = Mathf.Sin(s * 33 - 1.4f * Mathf.Cos(a - .6f) + 2.2f) * .5f;
                float where = .55f + .45f * Mathf.Sin(a * 1 + s * 9 + .7f);
                float fade = Mathf.SmoothStep(0, 1, s / .03f) * Mathf.Lerp(1, .6f, Mathf.Clamp01(s / .3f));
                return (.0044f * roll * where + .0026f * second) * fade;
            }
            var points = new List<Vector3>();
            var map = new List<Vector2>();
            var faces = new List<int>();
            for (int i = 0; i <= Along; i++)
            {
                // Closer rows near the wrist, where the folds are and where the eye is.
                float t = Mathf.Pow(i / (float)Along, 1.15f), s = t * length, z = front - s;
                var (at, half) = Section(z);
                half *= Mathf.Lerp(1, elbow, Mathf.SmoothStep(0, 1, t * 1.6f));
                for (int k = 0; k <= Around; k++)
                {
                    float a = k * 2 * Mathf.PI / Around, c = Mathf.Cos(a), d = Mathf.Sin(a), fold = Fold(a, s);
                    points.Add(new(at.x + c * (half.x + fold), at.y + d * (half.y + fold) - .006f * Mathf.Max(0, -d) * Mathf.Sin(Mathf.PI * t), z));
                    map.Add(new(k * 3f / Around, s * 9.5f));
                    if (i == Along || k == Around) continue;
                    int p = i * (Around + 1) + k, q = p + Around + 1;
                    faces.AddRange(new[] { p, p + 1, q, p + 1, q + 1, q });
                }
            }
            var mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetUVs(0, map);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            // Close the seam, and turn the faces out if they came out inside.
            var normals = mesh.normals;
            for (int i = 0; i <= Along; i++)
            {
                int a = i * (Around + 1), b = a + Around;
                normals[a] = normals[b] = (normals[a] + normals[b]).normalized;
            }
            int middle = Along / 2 * (Around + 1);
            if (normals[middle].x < 0)
            {
                faces.Reverse();
                mesh.SetTriangles(faces, 0);
                for (int i = 0; i < normals.Length; i++) normals[i] = -normals[i];
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
