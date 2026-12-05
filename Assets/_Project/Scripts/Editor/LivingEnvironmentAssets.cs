using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class LivingEnvironmentAssets
    {
        internal const string DirectoryPath = "Assets/_Project/Art/Props/LivingEnvironment";
        const string AtlasPath = DirectoryPath + "/Textures/KeeperGoods.jpg";

        [MenuItem("TheLightHouse/Art/Prepare Keeper Goods Prefabs")]
        public static void Prepare()
        {
            var texture = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
            if (!texture) throw new FileNotFoundException("Keeper goods atlas is missing", AtlasPath);
            texture.mipmapEnabled = true;
            texture.isReadable = false;
            texture.maxTextureSize = 2048;
            texture.textureCompression = TextureImporterCompression.CompressedHQ;
            var desktop = texture.GetPlatformTextureSettings("Standalone");
            desktop.overridden = true;
            desktop.maxTextureSize = 2048;
            desktop.format = TextureImporterFormat.DXT1;
            texture.SetPlatformTextureSettings(desktop);
            texture.SaveAndReimport();

            string materialPath = DirectoryPath + "/Materials/KeeperGoods.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath));
            material.SetFloat("_Smoothness", .22f);
            EditorUtility.SetDirty(material);
            foreach (string file in Directory.GetFiles(DirectoryPath + "/Models", "*.fbx").OrderBy(path => path))
            {
                string path = file.Replace('\\','/');
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.addCollider = false;
                importer.isReadable = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var instance = Object.Instantiate(model);
                string name = Path.GetFileNameWithoutExtension(path);
                instance.name = name;
                try
                {
                    var renderer = instance.GetComponentsInChildren<MeshRenderer>().Single();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    foreach (Transform part in instance.GetComponentsInChildren<Transform>())
                        GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
                    var bounds = renderer.bounds;
                    if (Mathf.Abs(bounds.min.y) > .006f || bounds.size.y > 2f || bounds.size.y <= .001f)
                        throw new InvalidOperationException($"Inspect {name} model pivot or dimensions: {bounds:F4}");
                    PrefabUtility.SaveAsPrefabAsset(instance, $"{DirectoryPath}/Prefabs/{name}.prefab");
                }
                finally { Object.DestroyImmediate(instance); }
            }
            AssetDatabase.SaveAssets();
        }
    }
}
