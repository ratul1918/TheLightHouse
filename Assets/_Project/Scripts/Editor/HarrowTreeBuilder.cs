using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>
    /// Brings in what tools/art/harrow_trees.py grew. Meshes are written in place, so the prefab, its collider and every
    /// chapter keep their references.
    /// </summary>
    static class HarrowTreeBuilder
    {
        const string Folder = "Assets/_Project/Resources/HarrowBanyan/", Dress = "Assets/_Project/Resources/HarrowDress/";
        const string Pictures = "Assets/_Project/Art/Environment/Textures/Vegetation/";

        [MenuItem("TheLightHouse/Environment/Rebuild Keeper Banyan")]
        internal static void Run()
        {
            Grow("Banyan");
            Grow("Distant");
            var bark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Environment/Materials/Vegetation/Trunk.mat");
            var skin = AssetDatabase.LoadAssetAtPath<Material>(Folder + "SaltDarkened.mat");
            EditorUtility.CopySerialized(bark, skin);
            skin.name = "SaltDarkened";
            skin.SetFloat("_Mapping", 5);
            skin.SetTextureScale("_BaseMap", new Vector2(.9f, .5f));
            skin.SetColor("_BaseColor", new Color(.52f, .56f, .56f));
            skin.SetFloat("_BumpScale", 1);
            skin.SetFloat("_Gain", 1.9f);
            skin.SetFloat("_Response", .3f);
            skin.SetFloat("_Smoothness", .12f);
            EditorUtility.SetDirty(skin);

            var foliage = Shader.Find("TheLightHouse/Harrow Foliage");
            var spray = AssetDatabase.LoadAssetAtPath<Material>(Folder + "Spray.mat");
            if (!spray) AssetDatabase.CreateAsset(spray = new Material(foliage), Folder + "Spray.mat");
            Leaf(spray, foliage, "BanyanSpray", new Color(.62f, .62f, .55f));
            Leaf(AssetDatabase.LoadAssetAtPath<Material>(Dress + "pine_tree_01.mat"), foliage, "PineBough", new Color(.80f, .82f, .72f));
            Leaf(AssetDatabase.LoadAssetAtPath<Material>(Dress + "pine_sapling_medium.mat"), foliage, "PineBough", new Color(.72f, .78f, .66f));
            Leaf(AssetDatabase.LoadAssetAtPath<Material>(Dress + "fir_tree_01.mat"), foliage, "FirBough", new Color(.66f, .72f, .62f));

            var path = Folder + "KeeperBanyan.prefab";
            var prefab = PrefabUtility.LoadPrefabContents(path);
            foreach (var part in prefab.GetComponentsInChildren<MeshRenderer>(true)) part.sharedMaterials = new[] { skin, spray };
            PrefabUtility.SaveAsPrefabAsset(prefab, path);
            PrefabUtility.UnloadPrefabContents(prefab);
            AssetDatabase.SaveAssets();
        }

        static void Leaf(Material mat, Shader shader, string picture, Color tint)
        {
            var path = Pictures + picture + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = .4f;
            importer.maxTextureSize = 1024;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path));
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Cutoff", .4f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
        }

        static void Grow(string id)
        {
            using var file = new BinaryReader(File.OpenRead($"Temp/HarrowTrees/{id}.bin"));
            int points = file.ReadInt32(), wood = file.ReadInt32(), corners = file.ReadInt32(), leaves = file.ReadInt32();
            Vector3 Point() => new(file.ReadSingle(), file.ReadSingle(), file.ReadSingle());
            var vertices = new Vector3[points + corners];
            var normals = new Vector3[points + corners];
            var uv = new Vector2[points + corners];
            for (int i = 0; i < points; i++) vertices[i] = Point();
            int[] Faces(int count, int from)
            {
                var list = new int[count * 3];
                for (int i = 0; i < list.Length; i++) list[i] = file.ReadInt32() + from;
                return list;
            }
            var trunk = Faces(wood, 0);
            for (int i = 0; i < corners; i++) vertices[points + i] = Point();
            for (int i = 0; i < corners; i++) normals[points + i] = Point();
            for (int i = 0; i < corners; i++) uv[points + i] = new Vector2(file.ReadSingle(), file.ReadSingle());
            var crown = Faces(leaves, points);

            // Turn the wood outward, whichever way the surface was walked.
            double volume = 0;
            for (int i = 0; i < trunk.Length; i += 3)
                volume += Vector3.Dot(vertices[trunk[i]], Vector3.Cross(vertices[trunk[i + 1]], vertices[trunk[i + 2]]));
            if (volume < 0)
                for (int i = 0; i < trunk.Length; i += 3) (trunk[i], trunk[i + 1]) = (trunk[i + 1], trunk[i]);
            Debug.Log($"{id}: {wood} wood and {leaves} leaf triangles, enclosed {volume / 6:F1} cubic metres.");

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + id + ".asset");
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.subMeshCount = 2;
            mesh.vertices = vertices;
            mesh.SetTriangles(trunk, 0);
            mesh.SetTriangles(crown, 1);
            mesh.RecalculateNormals();
            var smooth = mesh.normals;
            for (int i = 0; i < corners; i++) smooth[points + i] = normals[points + i];
            mesh.normals = smooth;
            mesh.uv = uv;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
        }
    }
}
