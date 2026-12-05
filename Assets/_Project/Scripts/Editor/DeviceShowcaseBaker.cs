using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class DeviceShowcaseBaker
    {
        public const string Root = "Assets/_Project/Resources/DeviceShowcase";

        [MenuItem("TheLightHouse/Art/Bake Academic Showcase Devices")]
        public static void Bake()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory(Root + "/Stations");
            Directory.CreateDirectory(Root + "/Previews");
            AssetDatabase.Refresh();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act1.unity");
                BakeDevice("Fuse", Find<FusePanel>(), Vector3.forward, ownInventory:true);
                BakeDevice("Fuel", Find<LanternInteract>(), Vector3.back, ownInventory:true);
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act2.unity");
                BakeDevice("Padlock", Find<FuelStorageLock>(), Vector3.forward);
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act3.unity");
                BakeDevice("Generator", Find<Generator>(), Vector3.forward);
                BakeDevice("Dynamo", Find<CrankStation>(), Vector3.back);
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act4.unity");
                BakeDevice("Radio", Find<RadioSignalTracker>(), Vector3.forward);
                BakeDevice("Tape", Find<RecordedTransmitter>(), Vector3.forward);
                BakeDevice("Key", Find<LockedRoomDoor>(), Vector3.forward, ownInventory:true);
                AssetDatabase.SaveAssets();
                Debug.Log("SHOWCASE BAKE eight production-device prefabs and previews");
            }
            finally
            {
                if (setup.Any(scene => scene.isLoaded && scene.isActive && !string.IsNullOrEmpty(scene.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        static T Find<T>() where T : MonoBehaviour =>
            Object.FindAnyObjectByType<T>(FindObjectsInactive.Include) ??
            throw new InvalidOperationException($"Missing authored {typeof(T).Name}.");

        static void BakeDevice<T>(string name, T source, Vector3 frontal, bool ownInventory = false) where T : MonoBehaviour
        {
            var stage = EditorSceneManager.NewPreviewScene();
            try
            {
                var root = new GameObject($"{name} demonstration");
                SceneManager.MoveGameObjectToScene(root, stage);
                var station = root.AddComponent<DeviceShowcaseStation>();
                var device = Clone(source, stage, root.transform);
                if (name == "Generator")
                {
                    var assembly = GameObject.Find("Diesel generator assembly");
                    if (!assembly) throw new InvalidOperationException("Missing authored diesel generator assembly.");
                    var visualCopy = Object.Instantiate(assembly);
                    SceneManager.MoveGameObjectToScene(visualCopy, stage);
                    visualCopy.transform.SetParent(device.transform, false);
                    visualCopy.transform.SetPositionAndRotation(assembly.transform.position - source.transform.position, assembly.transform.rotation);
                    visualCopy.transform.localScale = assembly.transform.lossyScale;
                }
                station.device = device;
                if (ownInventory)
                {
                    station.inventory = root.AddComponent<Inventory>();
                    var inventory = new SerializedObject(device).FindProperty("inventory");
                    if (inventory != null)
                    {
                        inventory.objectReferenceValue = station.inventory;
                        inventory.serializedObject.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                var visual = device.GetComponentInChildren<GameplayPropVisual>(true);
                if (visual)
                {
                    frontal = visual.transform.rotation * frontal;
                    if (name is "Fuel") ActivateRenderers(visual.transform);
                }
                else frontal = source.transform.rotation * frontal;
                var view = new GameObject("Showcase viewpoint").transform;
                view.SetParent(root.transform, false);
                station.viewpoint = view;
                WireDevice(device, station);
                var bounds = VisibleBounds(device.transform);
                if (name == "Key")
                {
                    var keyway = new SerializedObject(device).FindProperty("keyway").objectReferenceValue as Transform;
                    if (keyway) bounds = new Bounds(keyway.position, new(.78f,1.05f,.36f));
                }
                if (name == "Tape")
                {
                    var bank = device.transform.Find("Recorder switch bank");
                    if (bank) frontal = bank.forward;
                }
                var focus = new GameObject("Device framing center").transform;
                focus.SetParent(root.transform,false);
                focus.position = bounds.center;
                station.focus = focus;
                frontal = Vector3.ProjectOnPlane(frontal, Vector3.up).normalized;
                Quaternion rotation = Quaternion.LookRotation(-frontal - Vector3.up * .15f);
                float distance = Mathf.Max(.9f, Mathf.Max(bounds.size.y * 1.65f, bounds.size.x * .97f, bounds.size.z * .85f));
                station.viewDistance = distance;
                view.SetPositionAndRotation(bounds.center + frontal * distance + Vector3.up * distance * .15f, rotation);
                station.timber = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/ArchitectureRepair/Oak.mat");
                AddStage(root.transform, station, bounds);
                var key = name == "Key" ? device.transform.Find("Keyway anchor/Inserted key presentation") : null;
                if (key) key.gameObject.SetActive(true);
                RenderPreview(name, root.transform, view, bounds.center);
                if (key) key.gameObject.SetActive(false);
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Stations/{name}.prefab");
                Debug.Log($"SHOWCASE STATION {name} mesh bounds {bounds.size:F2} camera {distance:F2} m");
            }
            finally { EditorSceneManager.ClosePreviewScene(stage); }
        }

        static void WireDevice(MonoBehaviour device, DeviceShowcaseStation station)
        {
            var data = new SerializedObject(device);
            switch (device)
            {
                case LanternInteract:
                    station.resources = new[] {"FuelCan"};
                    if (!device.GetComponent<LampController>())
                        throw new InvalidOperationException("The fuel station has no production lamp owner.");
                    var lamp = new SerializedObject(device.GetComponent<LampController>());
                    lamp.FindProperty("drainRatePerSecond").floatValue = 0;
                    lamp.ApplyModifiedPropertiesWithoutUndo();
                    break;
                case CrankStation:
                    var battery = station.gameObject.AddComponent<LampController>();
                    var batteryData = new SerializedObject(battery);
                    batteryData.FindProperty("stormSettings").objectReferenceValue =
                        new SerializedObject(Find<CrankStation>()).FindProperty("stormSettings").objectReferenceValue;
                    batteryData.FindProperty("startInChargeMode").boolValue = true;
                    batteryData.ApplyModifiedPropertiesWithoutUndo();
                    station.stamina = station.gameObject.AddComponent<PlayerStamina>();
                    station.movement = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
                    data.FindProperty("lamp").objectReferenceValue = battery;
                    data.FindProperty("stamina").objectReferenceValue = station.stamina;
                    foreach (var behaviour in device.GetComponentsInChildren<MonoBehaviour>())
                    {
                        if (behaviour.GetType().Name != "GameplayPropBinding") continue;
                        var binding = new SerializedObject(behaviour);
                        binding.FindProperty("lamp").objectReferenceValue = battery;
                        binding.ApplyModifiedPropertiesWithoutUndo();
                    }
                    break;
                case RadioSignalTracker:
                    data.FindProperty("player").objectReferenceValue = station.viewpoint;
                    data.FindProperty("transmitter").objectReferenceValue = station.viewpoint;
                    break;
                case RecordedTransmitter:
                    data.FindProperty("demoListener").objectReferenceValue = station.viewpoint;
                    break;
                case LockedRoomDoor:
                    station.resources = new[] {"CraneRoomKey"};
                    break;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Clone<T>(T source, Scene stage, Transform parent) where T : MonoBehaviour
        {
            var copy = Object.Instantiate(source.gameObject);
            SceneManager.MoveGameObjectToScene(copy,stage);
            copy.transform.SetParent(parent, false);
            copy.transform.SetPositionAndRotation(Vector3.zero, source.transform.rotation);
            copy.transform.localScale = source.transform.lossyScale;
            copy.SetActive(true);
            var owner = copy.GetComponent<T>();
            foreach (var component in copy.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (!component) continue;
                bool supported = component == owner ||
                    component is GameplayPropVisual or LampController or PhysicalControl or NoiseEmitter or ReelRotator ||
                    component.GetType().Name == "GameplayPropBinding";
                if (!supported) Object.DestroyImmediate(component);
            }
            foreach (var component in copy.GetComponentsInChildren<Component>(true)) ClearExternalReferences(component, stage);
            foreach (var light in copy.GetComponentsInChildren<Light>(true))
                light.enabled = false;
            return owner;
        }

        static void ClearExternalReferences(Component component, Scene stage)
        {
            if (!component) return;
            var data = new SerializedObject(component);
            var iterator = data.GetIterator();
            bool children = true;
            while (iterator.Next(children))
            {
                children = true;
                if (iterator.propertyType != SerializedPropertyType.ObjectReference) continue;
                var value = iterator.objectReferenceValue;
                var owner = value switch { Component item => item.gameObject, GameObject item => item, _ => null };
                if (owner && owner.scene.IsValid() && owner.scene != stage)
                    iterator.objectReferenceValue = null;
                children = false;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ActivateRenderers(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.enabled = true;
        }

        static Bounds VisibleBounds(Transform root)
        {
            var bounds = new Bounds(root.position, Vector3.zero);
            bool initialized = false;
            foreach (var render in root.GetComponentsInChildren<Renderer>())
            {
                if (!render.enabled) continue;
                if (initialized) bounds.Encapsulate(render.bounds);
                else { bounds = render.bounds; initialized = true; }
            }
            if (!initialized) throw new InvalidOperationException($"No stage renderers in {root.name}");
            return bounds;
        }

        static void AddStage(Transform staging, DeviceShowcaseStation station, Bounds bounds)
        {
            var camera = station.viewpoint;
            KeyLight("Shaded work light", staging, camera.position + camera.right * -1.3f + Vector3.up * .8f,
                new(.9f,.73f,.51f), 6.0f, station.viewDistance * 4f);
            KeyLight("Cool fill light", staging, camera.position + camera.right * 1.8f,
                new(.48f,.65f,1f), 3.5f, station.viewDistance * 4f);
            Vector3 center = bounds.center;
            var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
            SceneManager.MoveGameObjectToScene(bench,staging.gameObject.scene);
            bench.name = "Keeper's work surface";
            bench.transform.SetParent(staging, false);
            bench.transform.position = new(center.x,bounds.min.y - .055f,center.z);
            bench.transform.localScale = new(Mathf.Max(1.2f,bounds.size.x+.45f),.10f,Mathf.Max(.75f,bounds.size.z+.3f));
            bench.GetComponent<Renderer>().sharedMaterial = station.timber;
            Object.DestroyImmediate(bench.GetComponent<Collider>());
        }

        static void KeyLight(string name, Transform parent, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go,parent.gameObject.scene);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = color;
        }

        static void RenderPreview(string name, Transform stage, Transform view, Vector3 center)
        {
            var go = new GameObject("Baking camera");
            SceneManager.MoveGameObjectToScene(go, stage.gameObject.scene);
            var camera = go.AddComponent<Camera>();
            camera.scene = stage.gameObject.scene;
            camera.transform.SetPositionAndRotation(view.position, Quaternion.LookRotation(center-view.position));
            camera.fieldOfView = 36;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16,24,30,255);
            var target = RenderTexture.GetTemporary(512, 250, 24, RenderTextureFormat.ARGB32);
            var prior = RenderTexture.active;
            var image = new Texture2D(512,250,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0,0,512,250),0,0);
                File.WriteAllBytes($"{Root}/Previews/{name}.jpg", image.EncodeToJPG(92));
            }
            finally
            {
                RenderTexture.active = prior;
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(go);
            }
            AssetDatabase.ImportAsset($"{Root}/Previews/{name}.jpg");
        }
    }
}
