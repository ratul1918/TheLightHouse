using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal sealed class IslandTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Project/Art/Environment/Textures/")) return;
            var importer = (TextureImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            bool normal = file.EndsWith("_Normal");
            bool cutout = file == "Spray_Base";
            bool survey = file == "Habitat";
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = file.EndsWith("_Base");
            importer.flipGreenChannel = false;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.maxTextureSize = file.EndsWith("_Mask") || file.StartsWith("Spray_") ||
                file.StartsWith("Verge_") || file.StartsWith("Hemp_") || file.StartsWith("Strand_") ||
                assetPath.Contains("/Metal/") || survey ? 512 : 1024;
            importer.wrapMode = survey || file.StartsWith("Spray_") ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            importer.anisoLevel = survey ? 1 : 4;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.alphaIsTransparency = cutout;
            importer.mipMapsPreserveCoverage = cutout;
            if (cutout) importer.alphaTestReferenceValue = .38f;
        }
    }
}
