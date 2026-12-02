using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse.Editor
{
    public static class GameplayPropAssets
    {
        const string Art = "Assets/_Project/Art/Props";
        const string Prefabs = "Assets/_Project/Prefabs/Props";
        internal static readonly string[] Names =
            { "FireAxe", "MaritimeRadio", "FuelJerrycan", "FresnelBeacon", "EmergencyDynamo", "FuseBox" };

        [MenuItem("TheLightHouse/Art/Build Gameplay Prop Prefabs")]
        public static void Build()
        {
            Directory.CreateDirectory(Prefabs);
            Directory.CreateDirectory(Art + "/Shared/Materials");
            AssetDatabase.Refresh();
            var atlas = Texture("LighthouseProps_Color.jpg", 2048);
            var labels = Texture("LighthouseProps_Labels.png", 1024);
            var shared = Material("WeatheredPropAtlas", atlas, Color.white, .17f, .32f);
            var glass = Material("OpaqueFresnelGlass", atlas, new Color(.83f, .92f, .94f), .06f, .76f, true);
            var warning = Material("FuseWarningLens", atlas, Color.white, .05f, .4f, true);
            var pointer = Material("PaintedInstrumentPointer", null, new Color(.53f, .035f, .018f), .18f, .32f);
            var paper = Material("InstrumentMarkings", labels, Color.white, 0f, .27f);
            paper.SetFloat("_AlphaClip", 1f);
            paper.SetFloat("_Cutoff", .45f);
            paper.EnableKeyword("_ALPHATEST_ON");
            paper.SetOverrideTag("RenderType", "TransparentCutout");
            paper.renderQueue = (int)RenderQueue.AlphaTest;
            EditorUtility.SetDirty(paper);

            foreach (string name in Names)
            {
                string modelPath = $"{Art}/{name}/Models/{name}.fbx";
                if (AssetImporter.GetAtPath(modelPath) is not ModelImporter importer)
                    throw new FileNotFoundException(modelPath);
                if (!importer.preserveHierarchy || importer.importAnimation ||
                    importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    importer.preserveHierarchy = true;
                    importer.importAnimation = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.addCollider = false;
                    importer.SaveAndReimport();
                }

                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                var root = new GameObject(name);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                instance.transform.SetParent(root.transform, false);
                foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterial = renderer.name switch
                    {
                        "GlassRings" => glass,
                        "WarningIndicator" => warning,
                        "FrequencyNeedle" or "GaugePointerFace" => pointer,
                        "FrequencyDial" or "FuelMarking" or "FuelServiceMarking" or "GaugeFace" or "DoorInscription" or
                            "CircuitA" or "CircuitB" or "CircuitC" => paper,
                        _ => shared
                    };
                    if (renderer.sharedMaterial == paper || renderer.sharedMaterial == pointer)
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
                var visual = root.AddComponent<GameplayPropVisual>();
                foreach (var tuple in new (string field, string node)[]
                {
                    ("tuningKnob", "TuningKnob"), ("volumeKnob", "VolumeKnob"), ("powerSwitch", "PowerSwitch"),
                    ("bandSelector", "BandSelector"), ("frequencyNeedle", "FrequencyNeedle"), ("cap", "FuelCap"),
                    ("fuseDoor", "HingedDoor"), ("crankShaft", "CrankShaft"), ("gaugeNeedle", "GaugeNeedle"),
                    ("lensAssembly", "RotatingLensAssembly"), ("valveWheel", "ValveWheel")
                }) Set(visual, tuple.field, visual.Anchor(tuple.node));
                Set(visual, "lensGlass", visual.Anchor("GlassRings")?.GetComponent<MeshRenderer>());
                Set(visual, "warningIndicator", visual.Anchor("WarningIndicator")?.GetComponent<MeshRenderer>());
                SetArray(visual, "fuses", "Fuse");
                SetArray(visual, "switches", "Switch");
                PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{name}.prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }

            BuildAxePickup();
            BuildFuelPickup();
            AssetDatabase.SaveAssets();
        }

        static void BuildAxePickup()
        {
            var world = new GameObject("Fire Axe Pickup");
            var equipped = Load("FireAxe");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(equipped);
            visual.transform.SetParent(world.transform, false);
            var pickup = world.AddComponent<Pickup>();
            SetText(pickup, "itemId", CampaignAxeEquipment.ItemId);
            SetText(pickup, "prompt", "Take fire axe (2 to equip)");
            var collider = world.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, .37f, 0);
            collider.size = new Vector3(.38f, .76f, .24f);
            collider.isTrigger = true;
            PrefabUtility.SaveAsPrefabAsset(world, $"{Prefabs}/FireAxePickup.prefab");
            UnityEngine.Object.DestroyImmediate(world);
        }

        static void BuildFuelPickup()
        {
            var world = new GameObject("Fuel Jerrycan Pickup");
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(Load("FuelJerrycan"));
            visual.transform.SetParent(world.transform, false);
            var fuel = world.AddComponent<FuelCan>();
            Set(fuel, "carryGrip", visual.GetComponent<GameplayPropVisual>().Anchor("CarryGrip"));
            var collider = world.AddComponent<BoxCollider>();
            collider.center = new Vector3(0, .235f, 0);
            collider.size = new Vector3(.42f, .47f, .20f);
            PrefabUtility.SaveAsPrefabAsset(world, $"{Prefabs}/FuelJerrycanPickup.prefab");
            UnityEngine.Object.DestroyImmediate(world);
        }

        static Texture2D Texture(string file, int maxSize)
        {
            string path = $"{Art}/Shared/Textures/{file}";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.maxTextureSize != maxSize || !importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Compressed)
            {
                importer.maxTextureSize = maxSize;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Material Material(string name, Texture texture, Color color, float metallic, float smoothness,
            bool emission = false)
        {
            string path = $"{Art}/Shared/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", texture);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Prefabs}/{name}.prefab");

        internal static void Set(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            if (!target) return;
            var data = new SerializedObject(target);
            data.FindProperty(field).objectReferenceValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetText(UnityEngine.Object target, string field, string value)
        {
            var data = new SerializedObject(target);
            data.FindProperty(field).stringValue = value;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(GameplayPropVisual visual, string field, string prefix)
        {
            var refs = "ABC".Select(letter => visual.Anchor(prefix + letter)).Where(item => item).ToArray();
            var data = new SerializedObject(visual);
            var prop = data.FindProperty(field);
            prop.arraySize = refs.Length;
            for (int i = 0; i < refs.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = refs[i];
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
