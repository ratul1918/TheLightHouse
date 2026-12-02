using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class GameplayPropValidation
    {
        public static void StageAndValidate()
        {
            GameplayPropAssets.Build();
            GameplayPropScenePass.ApplyAll();
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                Capture();
            Run();
        }

        public static void RegenerateAndValidate()
        {
            BuildFullGameScenes.Build();
            Run();
        }

        [MenuItem("TheLightHouse/QA/Validate Gameplay Props")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            foreach (string name in GameplayPropAssets.Names)
            {
                var visual = Object.Instantiate(GameplayPropAssets.Load(name)).GetComponent<GameplayPropVisual>();
                var filters = visual.GetComponentsInChildren<MeshFilter>();
                var renderers = visual.GetComponentsInChildren<MeshRenderer>();
                Check(renderers.All(r => r.sharedMaterial && r.sharedMaterial.shader.name == "Universal Render Pipeline/Lit"), name);
                Check(!visual.GetComponentsInChildren<Animator>().Any(), name + " static articulation");
                int triangles = filters.Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3);
                int vertices = filters.Sum(f => f.sharedMesh.vertexCount);
                var bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Debug.Log($"PROP {name} {vertices} Unity vertices / {triangles} triangles / {renderers.Length} renderers / {bounds.size:F3} xyz meters");
                float intended = name switch
                {
                    "FireAxe" => .74f, "MaritimeRadio" => .212f, "FuelJerrycan" => .47f,
                    "FresnelBeacon" => 1.8f, "EmergencyDynamo" => .99f, _ => .50f
                };
                Check(Mathf.Abs(bounds.size.y - intended) < .05f, name + " imported meter scale");
                StartPresentation(visual);
                VerifyParts(name, visual);
                Object.DestroyImmediate(visual.gameObject);
            }

            for (int act = 1; act <= 5; act++)
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                Check(Object.FindAnyObjectByType<LampController>() && GameObject.Find("Production FresnelBeacon"), $"Act {act} beacon");
                Check(Object.FindAnyObjectByType<FlashlightController>(FindObjectsInactive.Include) && Object.FindAnyObjectByType<DanielViewmodel>(FindObjectsInactive.Include), $"Act {act} FPV");
                if (act is 1 or 5)
                    Check(Object.FindAnyObjectByType<BoatmanPresentation>(FindObjectsInactive.Include), $"Act {act} Boatman");
                if (act >= 2)
                    Check(Object.FindAnyObjectByType<CraneAnimation>(FindObjectsInactive.Include) &&
                          Object.FindAnyObjectByType<ShallowsPresentation>(FindObjectsInactive.Include), $"Act {act} Crane and Shallows");
                if (act >= 3) Check(GameObject.Find("Production EmergencyDynamo"), $"Act {act} dynamo");
                if (act == 4) Check(Object.FindAnyObjectByType<RadioSignalTracker>(), "Act 4 radio owner");
                if (act == 2)
                    Check(Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include)
                              .Count(item => item.ItemId == CampaignAxeEquipment.ItemId) == 1 &&
                          Object.FindAnyObjectByType<CampaignAxeEquipment>(), "one Act 2 axe pickup");
                if (act == 3)
                {
                    var equipment = Object.FindAnyObjectByType<CampaignAxeEquipment>();
                    var bindings = equipment ? new SerializedObject(equipment) : null;
                    Check(equipment && equipment.GetComponent<AxeCombat>() is { enabled: false } axe &&
                          bindings.FindProperty("combat").objectReferenceValue == axe &&
                          bindings.FindProperty("inventory").objectReferenceValue == equipment.GetComponent<Inventory>() &&
                          !Object.FindObjectsByType<Pickup>(FindObjectsInactive.Include)
                              .Any(item => item.ItemId == CampaignAxeEquipment.ItemId),
                        "Act 3 equips the carried axe without an additional world pickup");
                }
            }
            foreach (string path in new[] { "LighthouseProps_Color.jpg", "LighthouseProps_Labels.png" })
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Props/Shared/Textures/" + path);
                Debug.Log($"PROP TEXTURE {path}: {texture.width}x{texture.height}, {texture.format}, {texture.mipmapCount} mips, " +
                    $"{UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture)} bytes reported by Unity");
            }
            var story = CampaignPlaythroughVerifier.RunCampaignPlaythrough();
            Check(story.OverallSuccess && story.TotalBeatsChecked == 34, "canonical campaign");
            Check(SaveSystemHardeningTest.RunAllTests().AllPassed, "legacy and local saves");
            Debug.Log("GAMEPLAY PROP VALIDATION PASS");
        }

        static void VerifyParts(string name, GameplayPropVisual visual)
        {
            if (name == "MaritimeRadio")
            {
                var volume = visual.Anchor("VolumeKnob");
                var startVolume = volume.localRotation;
                var tuning = visual.Anchor("TuningKnob");
                var startTuning = tuning.localRotation;
                var needle = visual.Anchor("FrequencyNeedle");
                visual.SetFrequency(0f);
                var startNeedle = needle.position;
                visual.SetFrequency(1f);
                Check(Mathf.Abs(Vector3.Distance(needle.position, startNeedle) - .172f) < .003f && volume.localRotation == startVolume, "radio travel");
                Check(Quaternion.Angle(startTuning, tuning.localRotation) > 5f, "radio tuning knob");
                visual.SetVolume(1f);
                Check(Quaternion.Angle(volume.localRotation, startVolume) > 5f, "radio independent volume");
            }
            if (name == "FuelJerrycan")
            {
                RotationChanges(visual, "FuelCap", () => visual.SetCap(1f));
                Check(visual.Anchor("CarryGrip") && visual.Anchor("PourAnchor") && visual.Anchor("CarrySupportGrip"), "fuel anchors");
            }
            if (name == "FresnelBeacon")
            {
                RotationChanges(visual, "RotatingLensAssembly", () => visual.SetBeacon(1, 1));
                var target = visual.Anchor("GlassRings").GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();
                target.GetPropertyBlock(block);
                Check(block.GetColor("_EmissionColor").maxColorComponent > .5f, "beacon lit");
                visual.SetBeacon(0, 1);
                target.GetPropertyBlock(block);
                Check(block.GetColor("_EmissionColor").maxColorComponent == 0f, "beacon dark");
            }
            if (name == "EmergencyDynamo")
            {
                var right = visual.Anchor("CrankRightGrip");
                var left = visual.Anchor("CrankLeftGrip");
                var origin = right.position;
                var radius = Vector3.Distance(right.position, left.position);
                visual.SetCrank(180, .25f);
                Check(Vector3.Distance(origin, right.position) > .2f, "crank anchor travels");
                Check(Mathf.Abs(Vector3.Distance(right.position, left.position) - radius) < .0001f, "shared crank anchor orbit");
                RotationChanges(visual, "GaugeNeedle", () => visual.SetCrank(360, 1));
                Check(Vector3.Distance(origin, right.position) < .0001f, "full crank revolution");
            }
            if (name == "FuseBox")
            {
                RotationChanges(visual, "HingedDoor", () => visual.SetDoor(0));
                for (int i = 0; i < 3; i++)
                {
                    var fuse = visual.Anchor("Fuse" + "ABC"[i]);
                    var start = fuse.position;
                    visual.SetFuse(i, 1);
                    Check(Mathf.Abs(Vector3.Distance(fuse.position, start) - .09f) < .001f, "extract fuse " + i);
                    visual.SetFuse(i, 0);
                    Check(Vector3.Distance(fuse.position, start) < .001f, "reinsert fuse " + i);
                    int index = i;
                    RotationChanges(visual, "Switch" + "ABC"[i], () => visual.SetSwitch(index, true));
                }
            }
            if (name == "FireAxe")
                Check(visual.Anchor("MainGrip") && visual.Anchor("SupportGrip") && visual.Anchor("BladeQueryReference"), "axe anchors");
        }

        static void RotationChanges(GameplayPropVisual target, string name, Action move)
        {
            var part = target.Anchor(name);
            Check(part, name + " anchor exists");
            var rest = part.localRotation;
            move();
            Check(Quaternion.Angle(rest, part.localRotation) > 2f, name + " rotation");
        }

        static void StartPresentation(GameplayPropVisual visual) =>
            typeof(GameplayPropVisual).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(visual, null);

        static void Check(bool valid, string label)
        {
            if (!valid) throw new InvalidOperationException(label);
        }

        public static void Capture()
        {
            string folder = Path.GetFullPath("evidence/prop-previews");
            Directory.CreateDirectory(folder);
            foreach (string name in GameplayPropAssets.Names)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
                var visual = Object.Instantiate(GameplayPropAssets.Load(name)).GetComponent<GameplayPropVisual>();
                StartPresentation(visual);
                if (name == "MaritimeRadio") visual.SetFrequency(.58f);
                if (name == "EmergencyDynamo") visual.SetCrank(30, .65f);
                if (name == "FresnelBeacon") visual.SetBeacon(.72f, 0);
                StudioLight(new Vector3(45, 25, 0), 1.45f, new Color(1f, .89f, .74f));
                StudioLight(new Vector3(18, -48, 0), .75f, new Color(.64f, .79f, 1f));
                Frame(visual, folder, name, new Vector3(-.26f, .18f, 1f));
            }
            CaptureCampaign();
        }

        public static void ApplyAndCaptureCampaign()
        {
            GameplayPropScenePass.ApplyAll();
            CaptureCampaign();
        }

        static void CaptureCampaign()
        {
            string folder = Path.GetFullPath("evidence/prop-previews");
            Directory.CreateDirectory(folder);
            foreach (var shot in new[] { (1, "FuseBox"), (2, "FuelJerrycan"), (3, "EmergencyDynamo"), (4, "MaritimeRadio"), (5, "FresnelBeacon") })
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{shot.Item1}.unity");
                var node = shot.Item1 == 2 ? GameObject.Find("Reserve Fuel Can")?.transform.Find("Production FuelJerrycan")?.gameObject
                    : GameObject.Find("Production " + shot.Item2);
                if (!node) continue;
                Frame(node.GetComponent<GameplayPropVisual>(), folder, $"Act{shot.Item1}-{shot.Item2}", node.transform.TransformDirection(new Vector3(-.24f, .12f, 1f)));
            }
        }

        static void StudioLight(Vector3 angle, float intensity, Color color)
        {
            var light = new GameObject("Studio light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.transform.rotation = Quaternion.Euler(angle);
        }

        static void Frame(GameplayPropVisual visual, string folder, string name, Vector3 direction)
        {
            var renderers = visual.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var item in renderers) bounds.Encapsulate(item.bounds);
            const int width = 760, height = 600;
            var camera = new GameObject("Prop evidence camera").AddComponent<Camera>();
            var rendering = camera.GetUniversalAdditionalCameraData();
            rendering.renderPostProcessing = false;
            rendering.renderShadows = false;
            rendering.volumeLayerMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .137f, .153f);
            camera.orthographic = !name.StartsWith("Act");
            camera.orthographicSize = Mathf.Max(bounds.size.y, bounds.size.x) * .66f;
            float distance = Mathf.Max(.5f, bounds.size.magnitude * 1.45f);
            if (!camera.orthographic)
            {
                Physics.SyncTransforms();
                foreach (float degrees in new[] { 0f, 35f, -35f, 70f, -70f })
                {
                    var candidate = Quaternion.Euler(0, degrees, 0) * direction.normalized;
                    if (Physics.Raycast(bounds.center + candidate * distance, -candidate, out var hit,
                            distance * .7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        continue;
                    direction = candidate;
                    break;
                }
            }
            camera.transform.position = bounds.center + direction.normalized * distance;
            camera.transform.rotation = Quaternion.LookRotation(bounds.center - camera.transform.position);
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var old = RenderTexture.active;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            RenderTexture.active = old;
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(texture);
        }
    }
}
