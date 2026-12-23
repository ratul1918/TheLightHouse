using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class ShallowsAssets
    {
        private const string Art = "Assets/_Project/Art/Characters/Drowned_Shallows";
        private const string Crane = "Assets/_Project/Art/Characters/ThomasCrane_Stalker/Animations";
        private const string Model = Art + "/Models/Shallows_Rigged.fbx";
        private const string Submerge = Art + "/Animations/Shallows_Submerge.fbx";
        private const string Controller = Art + "/Animations/Shallows.controller";
        private const string Visual = "Assets/_Project/Prefabs/Characters/DrownedShallowsVisual.prefab";
        private const string Prefab = "Assets/_Project/Prefabs/Characters/DrownedShallows.prefab";

        [MenuItem("TheLightHouse/Characters/Reimport Shallows")]
        public static void Build()
        {
            var rig = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            Require(rig, "The derived Shallows rig is missing.");
            var skeleton = rig.GetComponentsInChildren<Transform>(true).Select(bone => bone.name).ToHashSet();
            var importer = Settings(Model);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = false;
            var description = importer.humanDescription;
            description.human = HumanTrait.BoneName
                .Select(human => new HumanBone { humanName = human, boneName = human.Replace(" ", ""),
                    limit = new HumanLimit { useDefaultValues = true } })
                .Where(bone => skeleton.Contains(bone.boneName)).ToArray();
            description.armStretch = .05f;
            description.legStretch = .05f;
            importer.humanDescription = description;
            importer.SaveAndReimport();
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().Single();
            Require(avatar.isValid && avatar.isHuman, "The Shallows Avatar must validate as humanoid.");
            Debug.Log($"SHALLOWS AVATAR valid, {avatar.humanDescription.human.Length} mapped bones");

            importer = Settings(Submerge);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
            importer.importAnimation = true;
            var take = importer.defaultClipAnimations.Single();
            take.name = "Shallows_Submerge";
            take.loopTime = false;
            take.lockRootPositionXZ = take.lockRootRotation = take.lockRootHeightY = true;
            importer.clipAnimations = new[] { take };
            importer.SaveAndReimport();

            var idle = Motion(Crane + "/Zombie Idle.fbx", "Horror Idle");
            var walk = Motion(Crane + "/Zombie Walk.fbx", "Horror Walk");
            var submerge = Motion(Submerge, "Shallows_Submerge");
            var controller = ConfigureController(idle, walk, submerge);
            var material = ConfigureMaterial();
            SaveVisual(avatar, controller, material);
            SaveStandalone();
            AssetDatabase.SaveAssets();
        }

        private static ModelImporter Settings(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Require(importer, $"Missing import for {path}.");
            importer.preserveHierarchy = true;
            importer.optimizeGameObjects = false;
            importer.importBlendShapes = false;
            importer.importLights = false;
            importer.importCameras = false;
            importer.addCollider = false;
            importer.isReadable = false;
            return importer;
        }

        private static AnimationClip Motion(string path, string name)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(clip => clip.humanMotion && clip.name == name);
            Debug.Log($"SHALLOWS CLIP {clip.name} {clip.length:F3}s loop={clip.isLooping}");
            return clip;
        }

        private static AnimatorController ConfigureController(AnimationClip idle, AnimationClip walk, AnimationClip submerge)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            var reach = Motion(Crane + "/Zombie Attack.fbx", "Catch");
            if (controller)
            {
                BindReach(controller.layers[0].stateMachine, reach);
                return controller;
            }
            controller = AnimatorController.CreateAnimatorControllerAtPath(Controller);
            controller.AddParameter(new AnimatorControllerParameter { name = "GaitRate",
                type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            var machine = controller.layers[0].stateMachine;
            machine.defaultState = machine.AddState("Zombie Idle", new Vector3(220, 70));
            machine.defaultState.motion = idle;
            AddMotion("Zombie Walk", walk, 140);
            AddMotion("Retreat Walk", walk, 210);
            AddMotion("Submerge", submerge, 280);
            BindReach(machine, reach);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;

            void AddMotion(string label, AnimationClip clip, int y)
            {
                var state = machine.AddState(label, new Vector3(220, y));
                state.motion = clip;
                state.speedParameter = "GaitRate";
                state.speedParameterActive = true;
                EditorUtility.SetDirty(state);
            }
        }

        static void BindReach(AnimatorStateMachine machine, AnimationClip clip)
        {
            var state=machine.states.Select(child=>child.state).FirstOrDefault(item=>item.name=="Door Reach");
            if (!state) state=machine.AddState("Door Reach",new Vector3(220,350));
            state.motion=clip;
            EditorUtility.SetDirty(state);
            EditorUtility.SetDirty(machine);
        }

        private static Material ConfigureMaterial()
        {
            var folder = Art + "/Materials";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Art, "Materials");
            const string texturePath = Art + "/Textures/Shallows_Tripo_BaseColor.jpg";
            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(texturePath);
            textureImporter.maxTextureSize = 1024;
            textureImporter.sRGBTexture = true;
            textureImporter.mipmapEnabled = true;
            textureImporter.isReadable = false;
            textureImporter.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            string path = folder + "/Shallows Wet Cloth and Skin.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Resources/DrownedWake.shader");
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", .34f);
            EditorUtility.SetDirty(material);
            var importer = Settings(Model);
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Material>())
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(item), material);
            importer.SaveAndReimport();
            Debug.Log($"SHALLOWS TEXTURE {texture.width}x{texture.height} {texture.format}, {texture.mipmapCount} mips");
            return material;
        }

        private static void SaveVisual(Avatar avatar, RuntimeAnimatorController controller, Material material)
        {
            var root = new GameObject("Visual");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.name = "Shallows Rigged Model";
                model.transform.SetParent(root.transform, false);
                var animator = model.GetComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                var near = renderers.Single(skin => skin.name.Contains("LOD0"));
                var far = renderers.Single(skin => skin.name.Contains("LOD1"));
                Require(near.rootBone == far.rootBone && near.transform.localToWorldMatrix == far.transform.localToWorldMatrix,
                    "LOD bind spaces must match before sharing one renderer.");
                near.sharedMaterial = material;
                near.updateWhenOffscreen = false;
                near.skinnedMotionVectors = false;
                var bounds = near.localBounds;
                bounds.Encapsulate(far.localBounds);
                bounds.Expand(bounds.size * .3f);
                near.localBounds = bounds;

                var binding = new SerializedObject(root.AddComponent<ShallowsPresentation>());
                binding.FindProperty("animator").objectReferenceValue = animator;
                binding.FindProperty("skin").objectReferenceValue = near;
                binding.FindProperty("distantMesh").objectReferenceValue = far.sharedMesh;
                var bones = binding.FindProperty("distantBones");
                bones.arraySize = far.bones.Length;
                for (int i = 0; i < bones.arraySize; i++) bones.GetArrayElementAtIndex(i).objectReferenceValue = far.bones[i];
                binding.ApplyModifiedPropertiesWithoutUndo();

                Debug.Log($"SHALLOWS MESH LOD0={near.sharedMesh.vertexCount} vertices {near.sharedMesh.GetIndexCount(0)/3} triangles, LOD1={far.sharedMesh.vertexCount} vertices {far.sharedMesh.GetIndexCount(0)/3} triangles");
                Object.DestroyImmediate(far.gameObject);
                Directory.CreateDirectory(Path.GetDirectoryName(Visual));
                AssetDatabase.Refresh();
                PrefabUtility.SaveAsPrefabAsset(root, Visual);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void SaveStandalone()
        {
            var root = new GameObject("DrownedShallows");
            try
            {
                var collider = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                collider.name = "Pale placeholder";
                collider.transform.SetParent(root.transform, false);
                collider.transform.localPosition = Vector3.up;
                collider.layer = LayerMask.NameToLayer("Drowned");
                Bind(root.AddComponent<DrownedFigure>());
                PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            }
            finally { Object.DestroyImmediate(root); }
        }

        internal static void Bind(DrownedFigure figure)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Visual);
            if (!prefab) return;
            var visual = figure.transform.Find("Visual");
            if (!visual)
            {
                visual = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, figure.transform)).transform;
                visual.name = "Visual";
            }
            var fallback = figure.transform.Find("Pale placeholder");
            var placeholder = fallback ? fallback.GetComponent<Renderer>() : null;
            var serialized = new SerializedObject(figure);
            serialized.FindProperty("presentation").objectReferenceValue = visual.GetComponent<ShallowsPresentation>();
            serialized.FindProperty("placeholder").objectReferenceValue = placeholder;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (placeholder) placeholder.enabled = false;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
