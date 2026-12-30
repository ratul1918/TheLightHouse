using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    /// <summary>Moves the living onto the flesh shader and lets their paint load at the size it was made.</summary>
    public static class LivingSkin
    {
        const string Art = "Assets/_Project/Art/Characters/";

        [MenuItem("TheLightHouse/Characters/Give the living skin")]
        public static void Run()
        {
            Dress("ThomasCrane_Stalker/Materials/Crane Coat and Skin.mat", .30f, 2.2f, .16f, .55f);
            Dress("ThomasCrane_Boss/Materials/Boss Coat and Skin.mat", .42f, 1.8f, .85f, .35f);
            Dress("Boatman/Materials/Boatman Cloth and Skin.mat", .28f, 2.0f, 0, .6f);
            Dress("DanielHale_FPV/PosedTorch/DanielTorch.mat", .40f, .25f, .05f, .6f);
            Dress("DanielHale_FPV/Materials/Daniel Oilskin and Hands.mat", .32f, .9f, .05f, .6f);
            // Daniel's clothes shipped with folds that nothing used.
            const string Watch = "Assets/_Project/Art/Watch/", Folds = Watch + "Daniel_idle_normal.jpg";
            var folds = (TextureImporter)AssetImporter.GetAtPath(Folds);
            if (folds.textureType != TextureImporterType.NormalMap) { folds.textureType = TextureImporterType.NormalMap; folds.SaveAndReimport(); }
            foreach (string part in new[] { "Skin", "Jacket", "Sweater", "Trousers", "Boots" })
            {
                var cloth = AssetDatabase.LoadAssetAtPath<Material>(Watch + part + ".mat");
                cloth.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folds));
                EditorUtility.SetDirty(cloth);
            }
            AssetDatabase.SaveAssets();
        }

        static void Dress(string file, float gloss, float relief, float pallor, float scatter)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Art + file);
            var glow = material.IsKeywordEnabled("_EMISSION") ? material.GetColor("_EmissionColor") : Color.black;
            material.shader = Shader.Find("TheLightHouse/Harrow Flesh");
            DrownedRuin.Noises(material);
            material.SetFloat("_Living", 1);
            material.EnableKeyword("_LIVING_ON");
            material.SetFloat("_Smoothness", gloss);
            material.SetFloat("_Relief", relief);
            material.SetFloat("_Pallor", pallor);
            material.SetFloat("_Scatter", scatter);
            material.SetColor("_EmissionColor", glow);
            EditorUtility.SetDirty(material);
            foreach (string map in new[] { "_BaseMap", "_BumpMap" })
            {
                var texture = material.GetTexture(map);
                if (!texture) continue;
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                var desktop = importer.GetPlatformTextureSettings("Standalone");
                if (importer.maxTextureSize >= 4096 && !(desktop.overridden && desktop.maxTextureSize < 4096)) continue;
                importer.maxTextureSize = 4096;
                if (desktop.overridden) { desktop.maxTextureSize = 4096; importer.SetPlatformTextureSettings(desktop); }
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
        }
    }
}
