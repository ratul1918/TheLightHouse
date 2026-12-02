using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class BoatmanAssets
    {
        private const string Art = "Assets/_Project/Art/Characters/Boatman";
        private const string Model = Art + "/Models/Boatman_Rigged.fbx";
        private const string Lantern = Art + "/Props/Boatman_Lantern.fbx";
        private const string ControllerPath = Art + "/Animations/Boatman.controller";
        internal const string PrefabPath = "Assets/_Project/Prefabs/Characters/Boatman.prefab";

        private static readonly (string role, bool loop)[] Roles =
        {
            ("Idle", true), ("Walk", true), ("LookAround", false), ("Talking", true),
            ("Pointing", false), ("SittingIdle", true), ("SittingTalking", true),
            ("LanternHold", true), ("LanternWalk", true), ("Waving", false)
        };

        [MenuItem("TheLightHouse/Characters/Reimport Boatman")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Art + "/Materials"))
                AssetDatabase.CreateFolder(Art, "Materials");
            ConfigureRig();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().Single();
            Require(avatar.isHuman && avatar.isValid, "Boatman must import with a valid Humanoid Avatar.");

            var motions = Roles.ToDictionary(role => role.role, role => ImportMotion(avatar, role.role, role.loop));
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            if (controller.layers.Length == 0) controller.AddLayer("Base Layer");
            if (controller.layers[0].stateMachine.states.Length == 0) PopulateController(controller, motions);
            var texture = ConfigureTexture();
            var cloth = Material("Boatman Cloth and Skin", texture, 0f, .22f);
            var cage = Material("Boatman Lantern Cage", texture, .42f, .33f);
            var globe = Material("Boatman Lantern Ember", texture, 0f, .35f);
            globe.EnableKeyword("_EMISSION");
            globe.SetTexture("_EmissionMap", texture);
            globe.SetColor("_EmissionColor", new Color(2.3f, 1.23f, .59f));
            globe.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(globe);
            RemapMaterials(Model, _ => cloth);
            RemapMaterials(Lantern, name => name.Contains("Globe", StringComparison.Ordinal) ? globe : cage);
            SavePrefab(controller, cloth, cage, globe);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureRig()
        {
            var importer = ModelImporterAt(Model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            importer.optimizeGameObjects = false;
            var description = importer.humanDescription;
            description.human = HumanTrait.BoneName
                .Select(bone => new HumanBone
                {
                    humanName = bone,
                    boneName = bone.Replace(" ", ""),
                    limit = new HumanLimit { useDefaultValues = true }
                })
                .Where(bone => !bone.boneName.Contains("Finger", StringComparison.Ordinal) &&
                    !bone.boneName.Contains("Thumb", StringComparison.Ordinal) &&
                    !bone.boneName.Contains("Index", StringComparison.Ordinal) &&
                    !bone.boneName.Contains("Middle", StringComparison.Ordinal) &&
                    !bone.boneName.Contains("Ring", StringComparison.Ordinal) &&
                    !bone.boneName.Contains("Little", StringComparison.Ordinal) &&
                    !bone.boneName.Contains("Eye", StringComparison.Ordinal) &&
                    bone.boneName is not ("Jaw" or "UpperChest"))
                .ToArray();
            description.armStretch = .05f;
            description.legStretch = .05f;
            importer.humanDescription = description;
            importer.SaveAndReimport();
        }

        private static AnimationClip ImportMotion(Avatar avatar, string role, bool loop)
        {
            string name = "Boatman_" + role;
            string path = Art + "/Animations/" + name + ".fbx";
            var importer = ModelImporterAt(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;
            var clip = importer.defaultClipAnimations.Single();
            clip.name = name;
            clip.loopTime = loop;
            // The two gait cycles are authored in place, while lowering for seated poses is part of the animation.
            clip.lockRootHeightY = true;
            clip.lockRootRotation = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalPositionXZ = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalOrientation = true;
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
            var motion = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(item => item.name == name);
            Require(motion.humanMotion && motion.length > 0, $"Invalid motion {name}.");
            Debug.Log($"BOATMAN CLIP {motion.name} {motion.length:F3}s loop={motion.isLooping}");
            return motion;
        }

        private static void PopulateController(AnimatorController controller,
            System.Collections.Generic.Dictionary<string, AnimationClip> motions)
        {
            var machine = controller.layers[0].stateMachine;
            for (int index = 0; index < Roles.Length; index++)
            {
                var role = Roles[index];
                var state = machine.AddState(role.role, new Vector3(240 + 250 * (index / 5), 50 + 62 * (index % 5)));
                state.motion = motions[role.role];
                state.iKOnFeet = role.role is "Walk" or "LanternWalk";
                if (role.role == "SittingIdle") machine.defaultState = state;
                EditorUtility.SetDirty(state);
            }
            foreach (string role in new[] { "Pointing", "Waving" })
            {
                var state = machine.states.Single(child => child.state.name == role).state;
                var transition = state.AddTransition(machine.defaultState);
                transition.hasExitTime = true;
                transition.exitTime = .95f;
                transition.duration = .14f;
            }
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static ModelImporter ModelImporterAt(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Require(importer, $"Missing FBX {path}.");
            importer.preserveHierarchy = true;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = path == Model;
            return importer;
        }

        private static Texture2D ConfigureTexture()
        {
            string path = Art + "/Textures/Boatman_Tripo_BaseColor.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = 1024;
            importer.isReadable = false;
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Debug.Log($"BOATMAN TEXTURE {texture.width}x{texture.height} {texture.format} {texture.mipmapCount} mips");
            return texture;
        }

        private static Material Material(string name, Texture2D texture, float metallic, float smoothness)
        {
            string path = Art + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void RemapMaterials(string path, Func<string, Material> select)
        {
            var importer = ModelImporterAt(path);
            foreach (var material in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(material), select(material.name));
            importer.SaveAndReimport();
        }

        private static void SavePrefab(AnimatorController controller, Material cloth, Material cage, Material globe)
        {
            var root = new GameObject("Boatman");
            try
            {
                var visual = new GameObject("Visual").transform;
                visual.SetParent(root.transform, false);
                var model = Instantiate(Model, visual);
                model.name = "RiggedModel";
                var animator = model.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                skin.sharedMaterial = cloth;
                skin.updateWhenOffscreen = false;
                // The campaign prefab stays seated for all ferry states.
                int seatFit = skin.sharedMesh.GetBlendShapeIndex("FerrySeat");
                Require(seatFit >= 0, "Boatman is missing the ferry-seat coat corrective.");
                skin.SetBlendShapeWeight(seatFit, 100f);

                var socket = model.GetComponentsInChildren<Transform>().Single(bone => bone.name == "LanternSocket");
                var lantern = Instantiate(Lantern, socket);
                lantern.name = "Lantern";
                // Blender's imported bone hierarchy carries the FBX unit scale.
                var socketScale = socket.lossyScale;
                var propScale = lantern.transform.localScale;
                lantern.transform.localScale = new Vector3(
                    propScale.x / Mathf.Abs(socketScale.x), propScale.y / Mathf.Abs(socketScale.y),
                    propScale.z / Mathf.Abs(socketScale.z));
                var renderer = lantern.GetComponentInChildren<MeshRenderer>();
                var materials = renderer.sharedMaterials;
                Require(materials.Length == 2, "Lantern should have cage and globe slots.");
                renderer.sharedMaterials = new[] { cage, globe };
                var light = new GameObject("PointLight").AddComponent<Light>();
                light.transform.SetParent(lantern.transform, false);
                light.transform.localPosition = new Vector3(0, -.177f, 0);
                light.type = LightType.Point;
                light.color = new Color(1f, .66f, .36f);
                light.intensity = 1.1f;
                light.range = 2.5f;
                light.shadows = LightShadows.None;
                var flicker = new SerializedObject(light.gameObject.AddComponent<FlickerLight>());
                flicker.FindProperty("target").objectReferenceValue = light;
                flicker.FindProperty("baseIntensity").floatValue = 1.1f;
                flicker.FindProperty("amplitude").floatValue = .11f;
                flicker.FindProperty("frequency").floatValue = 2.3f;
                flicker.FindProperty("noiseOffset").floatValue = 28f;
                flicker.ApplyModifiedPropertiesWithoutUndo();

                var boundsSize = renderer.bounds.size;
                float longest = Mathf.Max(boundsSize.x, boundsSize.y, boundsSize.z);
                Require(longest > .25f && longest < .50f,
                    $"Unexpected lantern size in rest pose: {renderer.bounds.size}.");
                Debug.Log($"BOATMAN SOCKET scale={socketScale} lantern size={renderer.bounds.size}");
                Debug.Log($"BOATMAN MESH {skin.sharedMesh.vertexCount} vertices {Triangles(skin.sharedMesh)} triangles; lantern {Triangles(renderer.GetComponent<MeshFilter>().sharedMesh)} triangles");
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                AssetDatabase.Refresh();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static uint Triangles(Mesh mesh)
        {
            uint indices = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) indices += mesh.GetIndexCount(i);
            return indices / 3;
        }

        private static GameObject Instantiate(string path, Transform parent) =>
            (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);

        internal static void Bind(Boatman speaker, Transform fallback)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!prefab) return;
            var instance = fallback.parent.Find("Production Boatman");
            if (!instance)
            {
                instance = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, fallback.parent)).transform;
                instance.name = "Production Boatman";
            }
            instance.SetLocalPositionAndRotation(new Vector3(fallback.localPosition.x, 0f, fallback.localPosition.z),
                fallback.localRotation);
            var binding = speaker.GetComponent<BoatmanPresentation>();
            if (!binding) binding = speaker.gameObject.AddComponent<BoatmanPresentation>();
            var serialized = new SerializedObject(binding);
            serialized.FindProperty("production").objectReferenceValue = instance.gameObject;
            serialized.FindProperty("fallback").objectReferenceValue = fallback.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var renderer in fallback.GetComponentsInChildren<Renderer>(true))
                if (!renderer.transform.IsChildOf(speaker.transform)) renderer.enabled = false;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
