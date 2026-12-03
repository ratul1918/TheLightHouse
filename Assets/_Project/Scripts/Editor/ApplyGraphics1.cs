using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLightHouse.Editor
{
    public static class ApplyGraphics1
    {
        const string RootName = "[Graphics 1]";
        const string SettingsFolder = "Assets/_Project/Settings";
        const string MaterialFolder = "Assets/_Project/Materials/Graphics1";
        static readonly string[] ActScenes = {
            "Assets/_Project/Scenes/Act1.unity",
            "Assets/_Project/Scenes/Act2.unity",
            "Assets/_Project/Scenes/Act3.unity",
            "Assets/_Project/Scenes/Act4.unity",
            "Assets/_Project/Scenes/Act5.unity"
        };

        public static void Apply()
        {
            EnsureFolders();
            ConfigureMetalAndQuality();
            CreateAtmosphereSettings();
            CinematicVolumeSetup.SetupAllVolumes();
            Material fogMaterial = CreateMaterial(MaterialFolder + "/Fog.mat", "Universal Render Pipeline/Particles/Unlit", new Color(.08f, .11f, .14f, .08f));
            Material beamMaterial = CreateMaterial(MaterialFolder + "/LampBeam.mat", "TheLightHouse/Lamp Beam URP", new Color(1f, .85f, .60f, .16f));
            Mesh cone = CreateConeMesh();
            Sprite glow = CreateGlowSprite();
            foreach (string path in ActScenes)
                if (File.Exists(path)) ApplyToScene(path, fogMaterial, beamMaterial, cone, glow);
            ConfigureLightmapping();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Graphics 1 applied to Acts 1-5 with realistic maritime horror atmosphere and soft shadows.");
        }

        static void EnsureFolders()
        {
            Directory.CreateDirectory(SettingsFolder);
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory("Assets/_Project/Scenes");
            AssetDatabase.Refresh();
        }

        static void ConfigureMetalAndQuality()
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX, new[] { GraphicsDeviceType.Metal });
            var source = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            var mac = ClonePipeline(source, SettingsFolder + "/URP_Mac.asset", .90f, 35f, 8);
            var low = ClonePipeline(source, SettingsFolder + "/URP_Low.asset", .75f, 24f, 4);
            var ultra = GetOrCreatePipeline(source, SettingsFolder + "/URP_Ultra.asset");
            var ultraSettings = new SerializedObject(ultra);
            Set(ultraSettings, "m_ShadowDistance", 65f);
            Set(ultraSettings, "m_MainLightShadowmapResolution", 4096);
            Set(ultraSettings, "m_EnableLODCrossFade", false);
            ultraSettings.ApplyModifiedPropertiesWithoutUndo();

            var lowRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(
                SettingsFolder + "/URP_Low_Renderer.asset");
            if (!lowRenderer) throw new FileNotFoundException("Low quality requires URP_Low_Renderer.asset.");
            var lowSettings = new SerializedObject(low);
            lowSettings.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = lowRenderer;
            Set(lowSettings, "m_RequireOpaqueTexture", false);
            Set(lowSettings, "m_AdditionalLightShadowsSupported", false);
            Set(lowSettings, "m_MainLightShadowmapResolution", 1024);
            Set(lowSettings, "m_SoftShadowQuality", 1);
            lowSettings.ApplyModifiedPropertiesWithoutUndo();

            var mediumSettings = new SerializedObject(mac);
            Set(mediumSettings, "m_SoftShadowQuality", 2);
            Set(mediumSettings, "m_AdditionalLightsShadowResolutionTierHigh", 1024);
            mediumSettings.ApplyModifiedPropertiesWithoutUndo();
            Object qualityAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0];
            var quality = new SerializedObject(qualityAsset);
            SerializedProperty levels = quality.FindProperty("m_QualitySettings");
            int macIndex = EnsureQuality(levels, "Mac", mac, 8, 35f);
            EnsureQuality(levels, "Low", low, 4, 24f);
            EnsureQuality(levels, "Ultra", ultra, 2, 65f);
            quality.FindProperty("m_CurrentQuality").intValue = macIndex;
            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        static UniversalRenderPipelineAsset GetOrCreatePipeline(UniversalRenderPipelineAsset source, string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (!asset)
            {
                asset = Object.Instantiate(source);
                asset.name = Path.GetFileNameWithoutExtension(path);
                AssetDatabase.CreateAsset(asset, path);
            }
            return asset;
        }

        static UniversalRenderPipelineAsset ClonePipeline(UniversalRenderPipelineAsset source, string path,
            float renderScale, float shadowDistance, int lightLimit)
        {
            var asset = GetOrCreatePipeline(source, path);
            var serialized = new SerializedObject(asset);
            Set(serialized, "m_RenderScale", renderScale);
            Set(serialized, "m_SupportsHDR", true);
            Set(serialized, "m_ShadowDistance", shadowDistance);
            Set(serialized, "m_ShadowCascadeCount", 1);
            Set(serialized, "m_SoftShadowsSupported", true);
            Set(serialized, "m_AdditionalLightsPerObjectLimit", lightLimit);
            Set(serialized, "m_AdditionalLightShadowsSupported", true);
            Set(serialized, "m_MainLightShadowmapResolution", 2048);
            Set(serialized, "m_AdditionalLightsShadowmapResolution", 1024);
            Set(serialized, "m_EnableLODCrossFade", false);
            Set(serialized, "m_MSAA", 1);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static int EnsureQuality(SerializedProperty levels, string name, RenderPipelineAsset pipeline, int pixelLights, float shadowDistance)
        {
            int index = -1;
            for (int i = 0; i < levels.arraySize; i++)
                if (levels.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name) { index = i; break; }
            if (index < 0) { levels.InsertArrayElementAtIndex(levels.arraySize); index = levels.arraySize - 1; }
            SerializedProperty level = levels.GetArrayElementAtIndex(index);
            level.FindPropertyRelative("name").stringValue = name;
            level.FindPropertyRelative("pixelLightCount").intValue = pixelLights;
            level.FindPropertyRelative("shadows").intValue = 2; // All shadows
            level.FindPropertyRelative("shadowResolution").intValue = 2; // High
            level.FindPropertyRelative("shadowCascades").intValue = 1; // 1 cascade
            level.FindPropertyRelative("shadowDistance").floatValue = shadowDistance;
            level.FindPropertyRelative("antiAliasing").intValue = 0; // MSAA Off (camera SMAA active)
            level.FindPropertyRelative("enableLODCrossFade").boolValue = false;
            level.FindPropertyRelative("realtimeReflectionProbes").boolValue = false;
            level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
            return index;
        }

        static void CreateAtmosphereSettings()
        {
            string path = SettingsFolder + "/AtmosphereSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>(path);
            if (!settings) { settings = ScriptableObject.CreateInstance<AtmosphereSettings>(); AssetDatabase.CreateAsset(settings, path); }
            settings.blendSeconds = 3f;
            settings.dusk = Preset(new Color(.06f, .09f, .12f), .012f, new Color(.10f, .14f, .18f), new Color(.78f, .82f, .86f), .45f, .12f, 1f);
            settings.night = Preset(new Color(.035f, .055f, .075f), .016f, new Color(.05f, .08f, .11f), new Color(.50f, .65f, .75f), .25f, .06f, 1f);
            settings.storm = Preset(new Color(.035f, .05f, .07f), .022f, new Color(.035f, .05f, .07f), new Color(.40f, .52f, .62f), .18f, .05f, 1f);
            settings.finale = Preset(new Color(.04f, .055f, .075f), .025f, new Color(.04f, .055f, .07f), new Color(.45f, .55f, .68f), .20f, .05f, 1f);
            settings.dawn = Preset(new Color(.25f, .32f, .38f), .009f, new Color(.20f, .22f, .24f), new Color(.95f, .85f, .75f), .55f, .75f, 1f);
            EditorUtility.SetDirty(settings);
        }

        static AtmospherePreset Preset(Color fog, float density, Color ambient, Color sun, float intensity, float exposure, float weight) => new()
        {
            fogColor = fog,
            fogDensity = density,
            ambientColor = ambient,
            directionalLightColor = sun,
            directionalLightIntensity = intensity,
            skyboxExposure = exposure,
            postProcessWeight = weight
        };

        static void ApplyToScene(string path, Material fogMaterial, Material beamMaterial, Mesh cone, Sprite glow)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var settings = AssetDatabase.LoadAssetAtPath<AtmosphereSettings>(SettingsFolder + "/AtmosphereSettings.asset");
            var profiles = System.Array.ConvertAll(new[] { "Dusk", "Night", "Storm", "Finale", "Dawn" },
                name => AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{SettingsFolder}/Volume_{name}.asset"));
            ApplyToOpenScene(settings, profiles, fogMaterial, beamMaterial, cone, glow, false);
            ConfigureLightmapping();
            EditorSceneManager.SaveScene(scene, path);
        }

        static AtmosphereController ApplyToOpenScene(AtmosphereSettings settings, VolumeProfile[] profiles, Material fogMaterial, Material beamMaterial, Mesh cone, Sprite glow, bool mood)
        {
            var old = GameObject.Find(RootName);
            if (old) Object.DestroyImmediate(old);
            var root = new GameObject(RootName);
            var sun = GameObject.Find("Dusk Sun")?.GetComponent<Light>();
            if (!sun) sun = Object.FindObjectsByType<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun)
            {
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .85f;
                sun.shadowNormalBias = .2f;
                sun.shadowBias = .05f;
            }
            root.AddComponent<PerformanceHud>();
            var controller = root.AddComponent<AtmosphereController>();
            Set(controller, "settings", settings);
            Set(controller, "directionalLight", sun);
            var storm = Object.FindAnyObjectByType<StormController>(FindObjectsInactive.Include);
            Set(controller, "stormController", storm);
            Set(controller, "rain", Object.FindAnyObjectByType<ReferenceRain>());
            Set(controller, "wind", Object.FindAnyObjectByType<WindZone>());
            string[] names = { "Dusk", "Night", "Storm", "Finale", "Dawn" };
            string[] fields = { "duskVolume", "nightVolume", "stormVolume", "finaleVolume", "dawnVolume" };
            for (int i = 0; i < profiles.Length; i++)
            {
                var volumeObject = new GameObject(names[i] + " Volume");
                volumeObject.transform.SetParent(root.transform);
                var volume = volumeObject.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = i;
                volume.sharedProfile = profiles[i];
                volume.weight = i == 0 ? 1f : 0f;
                Set(controller, fields[i], volume);
            }
            AddFog(root.transform, fogMaterial);
            AddProbes(root.transform);
            AddWarmLights(root.transform);
            AddLampBeam(root.transform, beamMaterial, cone, glow);
            root.AddComponent<WetLookController>();
            foreach (Camera camera in Object.FindObjectsByType<Camera>())
            {
                var data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                camera.nearClipPlane = 0.15f;
            }
            MarkStaticGeometry();
            if (mood)
            {
                var switcher = root.AddComponent<MoodStateSwitcher>();
                Set(switcher, "atmosphere", controller);
            }
            return controller;
        }

        static void AddFog(Transform root, Material material)
        {
            var fogObject = new GameObject("Fog Cards");
            fogObject.transform.SetParent(root);
            var fog = fogObject.AddComponent<FogCards>();
            Set(fog, "fogMaterial", material);
            Vector3[] positions = { new(0, 1, -23), new(0, 1, -12), new(-8, .7f, 3) };
            var anchors = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                var anchor = new GameObject("Fog Anchor " + (i + 1));
                anchor.transform.SetParent(fogObject.transform);
                anchor.transform.position = positions[i];
                anchors[i] = anchor.transform;
            }
            SetArray(fog, "anchors", anchors);
        }

        static void AddProbes(Transform root)
        {
            Vector3[] centers = { new(0, 2, 0), new(0, 5, 6), new(0, 2, -12) };
            string[] names = { "Interior", "Lantern Room", "Courtyard" };
            for (int i = 0; i < centers.Length; i++)
            {
                var probes = new GameObject(names[i] + " Light Probes");
                probes.transform.SetParent(root);
                probes.transform.position = centers[i];
                var group = probes.AddComponent<LightProbeGroup>();
                group.probePositions = ProbeCube(new Vector3(5f, 2f, 5f));
                var reflection = probes.AddComponent<ReflectionProbe>();
                reflection.mode = ReflectionProbeMode.Baked;
                reflection.resolution = 128;
                reflection.size = new Vector3(12f, 6f, 12f);
                reflection.intensity = .65f;
            }
        }

        static Vector3[] ProbeCube(Vector3 extents) => new[] {
            new Vector3(-extents.x, -extents.y, -extents.z),
            new Vector3(extents.x, -extents.y, -extents.z),
            new Vector3(-extents.x, extents.y, -extents.z),
            new Vector3(extents.x, extents.y, -extents.z),
            new Vector3(-extents.x, -extents.y, extents.z),
            new Vector3(extents.x, -extents.y, extents.z),
            new Vector3(-extents.x, extents.y, extents.z),
            new Vector3(extents.x, extents.y, extents.z)
        };

        static void AddWarmLights(Transform root)
        {
            Vector3[] positions = { new(-4f, 2f, -3f), new(0f, 5.4f, 6f) };
            foreach (Vector3 position in positions)
            {
                var lightObject = new GameObject("Warm Lantern");
                lightObject.transform.SetParent(root);
                lightObject.transform.position = position;
                var light = lightObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .75f, .45f);
                light.range = 5f;
                light.intensity = 1.6f;
                light.shadows = LightShadows.Soft;
                var flicker = lightObject.AddComponent<FlickerLight>();
                Set(flicker, "target", light);
            }
        }

        static void AddLampBeam(Transform root, Material material, Mesh cone, Sprite glow)
        {
            LampController lamp = Object.FindAnyObjectByType<LampController>();
            if (!lamp) return;
            var visualObject = new GameObject("Lamp Beam Visual");
            visualObject.transform.SetParent(root);
            visualObject.transform.position = lamp.transform.position;
            var pivot = new GameObject("Beam Pivot");
            pivot.transform.SetParent(visualObject.transform, false);
            var spotObject = new GameObject("Beam Spot");
            spotObject.transform.SetParent(pivot.transform, false);
            spotObject.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);
            var spot = spotObject.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.spotAngle = 32f;
            spot.innerSpotAngle = 18f;
            spot.range = 35f;
            spot.color = new Color(1f, .85f, .60f);
            spot.shadows = LightShadows.Soft;
            spot.cookie = AssetDatabase.LoadAssetAtPath<Texture2D>(MaterialFolder + "/LampGlow.asset");

            var coneObject = new GameObject("Soft Beam Cone", typeof(MeshFilter), typeof(MeshRenderer));
            coneObject.transform.SetParent(pivot.transform, false);
            coneObject.GetComponent<MeshFilter>().sharedMesh = cone;
            coneObject.GetComponent<MeshRenderer>().sharedMaterial = material;

            var glowObject = new GameObject("Lamp Glow", typeof(SpriteRenderer));
            glowObject.transform.SetParent(visualObject.transform, false);
            var sprite = glowObject.GetComponent<SpriteRenderer>();
            sprite.sprite = glow;
            sprite.color = new Color(1f, .80f, .50f, .7f);
            glowObject.transform.localScale = Vector3.one * 1.5f;

            var visual = visualObject.AddComponent<LampBeamVisual>();
            Set(visual, "beamPivot", pivot.transform);
            Set(visual, "spotLight", spot);
            Set(visual, "coneRenderer", coneObject.GetComponent<Renderer>());
            Set(visual, "glowSprite", sprite);
        }

        static void MarkStaticGeometry()
        {
            foreach (MeshRenderer renderer in Object.FindObjectsByType<MeshRenderer>())
            {
                string name = renderer.gameObject.name.ToLowerInvariant();
                if (name.Contains("player") || name.Contains("door") || name.Contains("stalker") || name.Contains("drowned") || name.Contains("figure") || name.Contains("crane") || name.Contains("boat") || name.Contains("lamp")) continue;
                if (renderer.GetComponentInParent<Rigidbody>() || renderer.GetComponentInParent<CharacterController>()) continue;
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags | StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.NavigationStatic);
            }
        }

        static void ConfigureLightmapping()
        {
#pragma warning disable 618
            Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
            LightmapEditorSettings.lightmapper = SystemInfo.supportsComputeShaders ? LightmapEditorSettings.Lightmapper.ProgressiveGPU : LightmapEditorSettings.Lightmapper.ProgressiveCPU;
            LightmapEditorSettings.bakeResolution = 18f;
            LightmapEditorSettings.maxAtlasSize = 1024;
            LightmapEditorSettings.padding = 2;
#pragma warning restore 618
        }

        static GameObject Cube(string name, Vector3 position, Vector3 scale)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = scale;
            return cube;
        }

        static Material CreateMaterial(string path, string shaderName, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                Shader shader = Shader.Find(shaderName);
                material = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_BeamColor")) material.SetColor("_BeamColor", color);
            if (shaderName.Contains("Particles"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)RenderQueue.Transparent;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        static Mesh CreateConeMesh()
        {
            string path = MaterialFolder + "/LampCone.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (!mesh) { mesh = new Mesh { name = "Lamp Cone" }; AssetDatabase.CreateAsset(mesh, path); }
            else mesh.Clear();

            const int rings = 12;
            const int segments = 32;
            float length = 32f;
            float rStart = 0.35f;
            float rEnd = 7.5f;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float z = t * length;
                float radius = Mathf.Lerp(rStart, rEnd, t);

                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    float x = Mathf.Cos(angle) * radius;
                    float y = Mathf.Sin(angle) * radius;

                    vertices.Add(new Vector3(x, y, z));
                    normals.Add(new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), -(rEnd - rStart) / length).normalized);
                    uvs.Add(new Vector2(i / (float)segments, t));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                int rowA = r * (segments + 1);
                int rowB = (r + 1) * (segments + 1);
                for (int i = 0; i < segments; i++)
                {
                    int a = rowA + i;
                    int b = rowA + i + 1;
                    int c = rowB + i;
                    int d = rowB + i + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        static Sprite CreateGlowSprite()
        {
            string path = MaterialFolder + "/LampGlow.asset";
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite) return sprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Lamp Glow Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) / size * 2f - 1f, dy = (y + .5f) / size * 2f - 1f;
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            sprite.name = "Lamp Glow";
            AssetDatabase.AddObjectToAsset(sprite, texture);
            AssetDatabase.ImportAsset(path);
            return sprite;
        }

        static void Set(SerializedObject serialized, string name, float value) { var property = serialized.FindProperty(name); if (property != null) property.floatValue = value; }
        static void Set(SerializedObject serialized, string name, int value) { var property = serialized.FindProperty(name); if (property != null) property.intValue = value; }
        static void Set(SerializedObject serialized, string name, bool value) { var property = serialized.FindProperty(name); if (property != null) property.boolValue = value; }
        static void Set(Object target, string name, Object value) { var serialized = new SerializedObject(target); var property = serialized.FindProperty(name); if (property != null) { property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo(); } }
        static void SetArray(Object target, string name, Transform[] values) { var serialized = new SerializedObject(target); var property = serialized.FindProperty(name); property.arraySize = values.Length; for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; serialized.ApplyModifiedPropertiesWithoutUndo(); }
    }
}
