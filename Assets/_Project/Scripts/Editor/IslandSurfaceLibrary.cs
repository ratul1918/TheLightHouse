using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class IslandSurfaceLibrary
    {
        internal const string Root = "Assets/_Project/Art/Environment";
        const string Maps = Root + "/Textures";
        const string Survey = Maps + "/Terrain/Habitat.png";
        enum Mapping { Mesh, Planar, Deck, Upright, Shaft, Bark, AlongBoard }

        [MenuItem("TheLightHouse/Environment/Rebuild Surface Library")]
        public static void Rebuild()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                if (EditorSceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act1.unity");
                IslandSurfaceMask.Bake(Survey);
            }
            finally
            {
                if (setup.Length > 0 && !string.IsNullOrEmpty(setup[0].path))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            var ground = Create("Terrain/Island", "TheLightHouse/Harrow Ground");
            ground.SetFloat("_Coverage", IslandSurfaceMask.Coverage);
            ground.SetTexture("_Habitat", Load(Survey));
            foreach (var role in new[] { "Terrain/Litter", "Terrain/Moss", "Terrain/Verge", "Terrain/Trail", "Terrain/Soil", "Coastal/Strand", "Stone/Gneiss" })
            {
                string key = "_" + Path.GetFileName(role);
                ground.SetTexture(key, Map(role, "Base"));
                ground.SetTexture(key + "N", Map(role, "Normal"));
                ground.SetTexture(key + "M", Map(role, "Mask"));
            }

            Finish("Wood/Pier", "Wood/Larch", Mapping.Deck, 1.21f, .59f, 1.59f, .72f, .46f, 1, .08f, .15f);
            Finish("Wood/Posts", "Wood/Larch", Mapping.Upright, 1.45f, .86f, 1.38f, .68f, .59f, 1, .41f, .13f);
            Finish("Wood/Walkway", "Wood/Larch", Mapping.AlongBoard, 1.42f, .78f, 1.63f, .62f, .57f, 1, .25f, .12f);
            Finish("Wood/Cladding", "Wood/Distemper", Mapping.Upright, .54f, .51f, 1.05f, .76f, .69f, 1, .95f);
            Finish("Wood/Joinery", "Wood/Distemper", Mapping.Mesh, .51f, 1.32f, .87f, .75f, .68f, .38f, .48f);
            Finish("Wood/Interior", "Wood/Boards", Mapping.Planar, .66f, .66f, 2.09f, .75f, .71f, 0);
            Finish("Wood/Beams", "Wood/Larch", Mapping.Upright, 1.4f, .85f, 1.23f, .57f, .48f, 0);
            Finish("Coastal/Hawser", "Coastal/Hemp", Mapping.Planar, 4, 4, 1.24f, .67f, .39f, 1, .24f);
            Finish("Coastal/Tidal", "Stone/Gneiss", Mapping.Mesh, 2.3f, 1.42f, 1.64f, .79f, .86f, 1, -.18f);
            Finish("Coastal/Boulders", "Coastal/Outcrop", Mapping.Mesh, 1, 1, 1.18f, .76f, .74f, 1, -.21f, .11f);
            Finish("Stone/Tower", "Stone/Masonry", Mapping.Shaft, 1.4324f, .93f, 1.09f, .62f, .49f, 1, 1.16f, patina: .49f);
            Finish("Stone/Walls", "Stone/Masonry", Mapping.Planar, .48f, .48f, 1.12f, .61f, .48f, .83f, .87f, patina: .41f);
            Finish("Stone/Vault", "Stone/Masonry", Mapping.Planar, .52f, .52f, .94f, .64f, .49f, 0, -4.1f, patina: .41f);
            Finish("Stone/Court", "Architecture/Aggregate", Mapping.Planar, .37f, .37f, 1.06f, .7f, .87f, 1, -.12f);
            Finish("Stone/Slab", "Architecture/Aggregate", Mapping.Planar, .5f, .5f, 1.08f, .6f, .77f, 0);
            Finish("Architecture/Limewash", "Architecture/Lime", Mapping.Planar, .52f, .52f, .94f, .71f, .85f, 0);
            Finish("Architecture/Roof", "Architecture/Slate", Mapping.Planar, .63f, .69f, .83f, .64f, .57f, 1);
            Finish("Metal/SaltIron", "Metal/Iron", Mapping.Planar, 1.55f, 1.55f, .59f, .49f, .61f, 1, .23f);
            Finish("Metal/Steps", "Metal/Iron", Mapping.Mesh, 1.07f, 1.07f, .49f, .45f, .59f, 0);
            Finish("Metal/Diesel", "Metal/Enamel", Mapping.Planar, 1.11f, 1.11f, 1.47f, .45f, .71f, .34f);
            Finish("Metal/Bands", "Metal/Sheet", Mapping.Mesh, .54f, .54f, 1.17f, .29f, .56f, 1);
            Finish("Metal/Canopy", "Metal/Sheet", Mapping.Planar, .54f, .54f, .76f, .73f, .66f, 1);
            Finish("Vegetation/Trunk", "Vegetation/Bark", Mapping.Bark, .92f, .58f, 1.63f, .83f, .59f, .66f, .59f, .13f);
            Foliage();
            AssetDatabase.SaveAssets();
        }

        static void Finish(string role, string source, Mapping mapping, float u, float v, float gain,
            float bump, float response, float exposure, float tide = -10, float variation = 0, float patina = .28f)
        {
            var m = Create(role, "TheLightHouse/Maritime Lit");
            m.SetTexture("_BaseMap", Map(source, "Base"));
            m.SetTexture("_BumpMap", Map(source, "Normal"));
            m.SetTexture("_Mask", Map(source, "Mask"));
            m.SetTexture("_Deposit", Map("Stone/Gneiss", "Base"));
            m.SetTextureScale("_BaseMap", new Vector2(u, v));
            m.SetFloat("_Mapping", (int)mapping);
            m.SetFloat("_TowerWear", role switch {
                "Stone/Tower" or "Stone/Walls" or "Stone/Vault" => 1, "Metal/Steps" => 2, _ => 0 });
            m.SetFloat("_BumpScale", bump);
            m.SetFloat("_Response", response);
            m.SetFloat("_Smoothness", .3f);
            m.SetFloat("_Exposure", exposure);
            m.SetFloat("_Gain", gain);
            m.SetFloat("_Tide", tide);
            m.SetFloat("_Variation", variation);
            m.SetFloat("_Patina", patina);
            m.SetColor("_BaseColor", source switch
            {
                "Metal/Iron" => new Color(.84f,.91f,1),
                "Wood/Distemper" => new Color(.85f,.96f,1),
                "Architecture/Lime" => new Color(1,.91f,.83f),
                "Stone/Masonry" => new Color(.96f,.96f,1),
                "Stone/Gneiss" => new Color(.81f,.94f,1),
                "Vegetation/Bark" => new Color(.88f,.99f,1),
                "Architecture/Aggregate" => new Color(.9f,.97f,1),
                _ => Color.white
            });
        }

        static void Foliage()
        {
            const string source = "Vegetation/Spray";
            var m = Create("Vegetation/Needles", "Universal Render Pipeline/Lit");
            m.SetTexture("_BaseMap", Map(source, "Base"));
            m.SetTexture("_BumpMap", Map(source, "Normal"));
            m.SetFloat("_BumpScale", .38f);
            m.SetColor("_BaseColor", new Color(1.21f,1.36f,1.23f));
            m.SetTexture("_OcclusionMap", Map(source, "Mask"));
            m.SetTexture("_MetallicGlossMap", Map(source, "Mask"));
            m.SetFloat("_OcclusionStrength", .24f);
            m.SetFloat("_Smoothness", .34f);
            m.SetFloat("_AlphaClip", 1);
            m.SetFloat("_Cutoff", .38f);
            m.SetFloat("_Cull", 0);
            m.SetOverrideTag("RenderType","TransparentCutout");
            m.renderQueue = 2450;
            foreach (string keyword in new[] { "_NORMALMAP", "_OCCLUSIONMAP", "_METALLICSPECGLOSSMAP", "_ALPHATEST_ON" })
                m.EnableKeyword(keyword);
        }

        static Material Create(string role, string shaderName)
        {
            string path = $"{Root}/Materials/{role}.mat";
            var shader = Shader.Find(shaderName);
            if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException(shaderName);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Map(string role, string channel)
        {
            string legacy = role switch
            {
                "Terrain/Soil" => "CoastalRock", "Stone/Masonry" => "LighthouseStone",
                "Wood/Boards" => "WeatheredPlanks", "Architecture/Lime" => "WeatheredPlaster",
                "Metal/Sheet" => "RustedIron", _ => null
            };
            if (legacy != null && channel != "Mask")
                return Load($"Assets/_Project/Art/Textures/PBR/{legacy}/{legacy}_{(channel == "Base" ? "diff" : "nor")}.jpg");
            if (role == "Coastal/Outcrop" && channel == "Base")
                return Load("Assets/_Project/Art/Models/CoastalRock_01/coast_rocks_01_diff_1k.jpg");
            return Load($"{Maps}/{role}_{channel}.{(channel == "Mask" || role == "Vegetation/Spray" ? "png" : "jpg")}");
        }

        static Texture2D Load(string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return texture ? texture : throw new FileNotFoundException(path);
        }
    }
}
