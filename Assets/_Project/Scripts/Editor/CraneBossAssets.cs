using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class CraneBossAssets
    {
        private const string Art = "Assets/_Project/Art/Characters/ThomasCrane_Boss";
        private const string Boss = "Assets/_Project/Prefabs/Characters/ThomasCraneBossVisual.prefab";
        private const string Mist = "Assets/_Project/Prefabs/Characters/ThomasCraneTransformationMist.prefab";
        private const string Config = Art + "/Crane Form Settings.asset";

        // The night form itself comes from ZombieCaptain. This adds the mist and ties both to the actor.
        [MenuItem("TheLightHouse/Characters/Rebuild Crane's Night Form")]
        public static void Build()
        {
            ZombieCaptain.Run();
            SaveMist();
            if (!AssetDatabase.LoadAssetAtPath<CraneFormSettings>(Config))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CraneFormSettings>(), Config);
            AssetDatabase.SaveAssets();
            UpdateActorPrefab();
        }

        private static Material MaterialAt(string name, string shaderName)
        {
            string file = Art + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (material) return material;
            var shader = Shader.Find(shaderName);
            Require(shader, $"Missing shader {shaderName}.");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, file);
            return material;
        }

        private static void SaveMist()
        {
            var material = MaterialAt("Transformation Mist", "Universal Render Pipeline/Particles/Unlit");
            const string maskPath = Art + "/Materials/Mist Opacity.asset";
            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
            if (!mask)
            {
                const int size = 32;
                mask = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = (new Vector2(x, y) / (size - 1) - Vector2.one * .5f).magnitude * 2f;
                    float noise = Mathf.PerlinNoise(x * .22f, y * .22f);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - r), 1.7f) * Mathf.Lerp(.4f, 1f, noise);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
                mask.SetPixels32(pixels);
                mask.wrapMode = TextureWrapMode.Clamp;
                mask.Apply(false, true);
                AssetDatabase.CreateAsset(mask, maskPath);
            }
            material.SetTexture("_BaseMap", mask);
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);

            var root = new GameObject("Transformation Mist");
            try
            {
                var mist = root.AddComponent<ParticleSystem>();
                var main = mist.main;
                main.playOnAwake = false;
                main.loop = false;
                main.maxParticles = 25;
                main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .95f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(.05f, .32f);
                main.startSize = new ParticleSystem.MinMaxCurve(.65f, 1.35f);
                main.startColor = new Color(.10f, .14f, .18f, .44f);
                var emission = mist.emission;
                emission.enabled = false;
                var shape = mist.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = .46f;
                var fade = mist.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                    new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .24f), new GradientAlphaKey(0, 1) });
                fade.color = gradient;
                var renderer = root.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                PrefabUtility.SaveAsPrefabAsset(root, Mist);
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void Bind(GameObject root)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Boss);
            var mistPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Mist);
            var settings = AssetDatabase.LoadAssetAtPath<CraneFormSettings>(Config);
            if (!prefab || !mistPrefab || !settings) return;
            var visual = root.transform.Find("Visual_Boss")?.gameObject;
            if (!visual)
            {
                visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                visual.name = "Visual_Boss";
            }
            visual.SetActive(false);
            var mist = root.transform.Find("Transformation Mist")?.gameObject;
            if (!mist)
            {
                mist = (GameObject)PrefabUtility.InstantiatePrefab(mistPrefab, root.transform);
                mist.name = "Transformation Mist";
                mist.transform.localPosition = Vector3.up * 1.13f;
            }
            var forms = root.GetComponent<CraneForms>() ?? root.AddComponent<CraneForms>();
            var binding = new SerializedObject(forms);
            binding.FindProperty("bossVisual").objectReferenceValue = visual;
            var skins = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var renderers = binding.FindProperty("bossSkins");
            renderers.arraySize = skins.Length;
            for (int i = 0; i < skins.Length; i++) renderers.GetArrayElementAtIndex(i).objectReferenceValue = skins[i];
            binding.FindProperty("mist").objectReferenceValue = mist.GetComponent<ParticleSystem>();
            binding.FindProperty("settings").objectReferenceValue = settings;
            binding.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UpdateActorPrefab()
        {
            var path = ThomasCraneBinding.ActorPath;
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Bind(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
