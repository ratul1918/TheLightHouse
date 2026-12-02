using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class ThomasCraneAssets
    {
        private const string Art = "Assets/_Project/Art/Characters/ThomasCrane_Stalker";
        private const string Model = Art + "/Models/Idle.fbx";
        private const string MaterialPath = Art + "/Materials/Crane Coat and Skin.mat";
        private const string ControllerPath = Art + "/Animations/ThomasCrane.controller";
        private const float Height = 1.90f;
        private const float WalkSpeed = 1.6f;
        private const float RunSpeed = 3.5f;

        [MenuItem("TheLightHouse/Characters/Reimport Thomas Crane")]
        public static void Build()
        {
            var idle = ImportClip(Model, "Idle", true, null);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().Single();
            Require(avatar.isValid && avatar.isHuman, "Idle.fbx needs a valid humanoid Avatar.");

            var walkStart = ImportClip(AnimationPath("Catwalk Idle To Walk Forward"), "Walk Start", false, avatar);
            var walk = ImportClip(AnimationPath("Zombie Walk"), "Horror Walk", true, avatar);
            var run = ImportClip(AnimationPath("Running"), "Run", true, avatar);
            var horrorIdle = ImportClip(AnimationPath("Zombie Idle"), "Horror Idle", true, avatar);
            var horrorRun = ImportClip(AnimationPath("Zombie Run"), "Horror Run", true, avatar);
            var search = ImportClip(AnimationPath("Looking Around"), "Search", true, avatar);
            var light = ImportClip(AnimationPath("Zombie Reaction Hit-2"), "Light Hit", false, avatar);
            var heavy = ImportClip(AnimationPath("Zombie Reaction Hit"), "Heavy Hit", false, avatar);
            var attack = ImportClip(AnimationPath("Zombie Attack"), "Catch", false, avatar);
            var turn = ImportClip(AnimationPath("Zombie Turn"), "Turn", false, avatar);
            var ending = ImportClip(AnimationPath("Zombie Dying"), "Collapse", false, avatar, farewellExcerpt: true);
            var farewell = AssetDatabase.LoadAllAssetsAtPath(AnimationPath("Zombie Dying")).OfType<AnimationClip>()
                .Single(clip => clip.name == "Farewell Kneel");

            var controller = BuildController(idle, walk, run, horrorIdle, horrorRun, search, light, heavy, attack,
                turn, walkStart, ending, farewell);
            var material = ConfigureMaterial();
            SaveVisual(avatar, controller, material);
            SaveActor();
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip ImportClip(string path, string role, bool loop, Avatar source, bool farewellExcerpt = false)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            Require(importer, $"Missing FBX at {path}");
            var defaults = importer.defaultClipAnimations;
            Require(defaults.Length == 1, $"Expected one take at {path}; found {defaults.Length}.");
            var clip = defaults[0];
            clip.name = role;
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.lockRootRotation = true;
            clip.lockRootHeightY = true;
            // Extract horizontal travel so the Animator can discard it while the agent moves the actor.
            clip.lockRootPositionXZ = role is "Idle" or "Horror Idle" or "Light Hit" or "Catch";
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = clip.lockRootPositionXZ;
            if (role == "Search") clip.loopPose = false;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = source ? ModelImporterAvatarSetup.CopyFromOther : ModelImporterAvatarSetup.CreateFromThisModel;
            if (source) importer.sourceAvatar = source;
            importer.importAnimation = true;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.importVisibility = false;
            importer.optimizeGameObjects = false;
            if (farewellExcerpt)
            {
                var excerpt = importer.defaultClipAnimations[0];
                excerpt.name = "Farewell Kneel";
                excerpt.firstFrame = 10f;
                excerpt.lastFrame = 35f;
                excerpt.lockRootRotation = true;
                excerpt.lockRootHeightY = true;
                excerpt.keepOriginalOrientation = true;
                excerpt.keepOriginalPositionY = true;
                importer.clipAnimations = new[] { clip, excerpt };
            }
            else
            {
                importer.clipAnimations = new[] { clip };
            }
            importer.SaveAndReimport();
            var motion = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Single(item => item.name == role);
            Require(motion.humanMotion && motion.length > 0f, $"Invalid humanoid motion at {path}.");
            Debug.Log($"CRANE CLIP {role}: {motion.length:F3}s at {motion.frameRate}fps, frames {clip.firstFrame:F1}–{clip.lastFrame:F1}, loop={motion.isLooping}, average={motion.averageSpeed}");
            return motion;
        }

        private static string AnimationPath(string name) => $"{Art}/Animations/{name}.fbx";

        private static Material ConfigureMaterial()
        {
            string folder = Art + "/Textures";
            var texturePaths = AssetDatabase.FindAssets("t:Texture2D", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            var baseColorPath = texturePaths.Single(path => Path.GetFileName(path).StartsWith("tripo_rgb_", StringComparison.Ordinal));
            var textureImporter = (TextureImporter)AssetImporter.GetAtPath(baseColorPath);
            textureImporter.maxTextureSize = 1024;
            textureImporter.sRGBTexture = true;
            textureImporter.mipmapEnabled = true;
            textureImporter.isReadable = false;
            textureImporter.SaveAndReimport();

            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            var baseColor = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
            material.SetTexture("_BaseMap", baseColor);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", .25f);
            EditorUtility.SetDirty(material);

            var importer = (ModelImporter)AssetImporter.GetAtPath(Model);
            var identifiers = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Material>()
                .Select(source => new AssetImporter.SourceAssetIdentifier(source)).ToArray();
            foreach (var identifier in identifiers)
                importer.AddRemap(identifier, material);
            importer.SaveAndReimport();
            Debug.Log($"CRANE TEXTURE {baseColor.name}: {baseColor.width}x{baseColor.height}, {baseColor.format}, {baseColor.mipmapCount} mips");
            return material;
        }

        private static AnimatorController BuildController(AnimationClip idle, AnimationClip walk, AnimationClip run,
            AnimationClip horrorIdle, AnimationClip horrorRun, AnimationClip search, AnimationClip light,
            AnimationClip heavy, AnimationClip attack, AnimationClip turn, AnimationClip walkStart, AnimationClip ending, AnimationClip farewell)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller) return controller;

            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var locomotion = controller.CreateBlendTreeInController("Locomotion", out var normalTree);
            locomotion.iKOnFeet = true;
            SetupSpeedTree(normalTree, idle, walk, run, .62f);
            var threat = controller.CreateBlendTreeInController("Threat", out var threatTree);
            threat.iKOnFeet = true;
            SetupSpeedTree(threatTree, horrorIdle, walk, horrorRun, .9f);
            var machine = controller.layers[0].stateMachine;
            machine.AddState("Search").motion = search;
            var lightState = machine.AddState("Light Hit");
            lightState.motion = light;
            lightState.speed = 1.12f;
            machine.AddState("Heavy Hit").motion = heavy;
            var catchState = machine.AddState("Catch");
            catchState.motion = attack;
            catchState.speed = 1.35f;
            var farewellState = machine.AddState("Farewell");
            farewellState.motion = farewell;
            farewellState.speed = .22f;
            machine.AddState("Turn Preview").motion = turn;
            machine.AddState("Walk Start Preview").motion = walkStart;
            machine.AddState("Collapse Preview").motion = ending;
            return controller;
        }

        private static void SetupSpeedTree(BlendTree tree, AnimationClip idle, AnimationClip walk, AnimationClip run, float runRate)
        {
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, WalkSpeed);
            tree.AddChild(run, RunSpeed);
            var children = tree.children;
            children[1].timeScale = 2f;
            children[2].timeScale = runRate;
            tree.children = children;
        }

        private static void SaveVisual(Avatar avatar, RuntimeAnimatorController controller, Material material)
        {
            var visual = new GameObject("Visual");
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model), visual.transform);
                var animator = model.GetComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                var skin = model.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                skin.sharedMaterial = material;
                skin.updateWhenOffscreen = false;
                var mesh = skin.sharedMesh;
                var sample = new Mesh();
                try
                {
                    skin.BakeMesh(sample);
                    var vertices = sample.vertices;
                    var bounds = new Bounds(skin.transform.TransformPoint(vertices[0]), Vector3.zero);
                    foreach (var vertex in vertices)
                        bounds.Encapsulate(skin.transform.TransformPoint(vertex));
                    float scale = Height / bounds.size.y;
                    visual.transform.localScale = Vector3.one * scale;
                    visual.transform.localPosition = Vector3.down * (bounds.min.y * scale);

                    long triangles = Enumerable.Range(0, mesh.subMeshCount).Sum(submesh => (long)mesh.GetIndexCount(submesh) / 3);
                    Debug.Log($"CRANE MESH {mesh.name}: {triangles} triangles, {mesh.vertexCount} vertices, {mesh.subMeshCount} submeshes, {skin.sharedMaterials.Length} slots, sourceBounds={bounds}, visualScale={scale:F5}");
                    var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                    var leftToe = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                    Debug.Log($"CRANE FOOT bind direction: {(leftToe.position - leftFoot.position).normalized}, fingers mapped: {Enumerable.Range((int)HumanBodyBones.LeftThumbProximal, 30).Count(bone => animator.GetBoneTransform((HumanBodyBones)bone))}/30");
                }
                finally { Object.DestroyImmediate(sample); }

                Directory.CreateDirectory(Path.GetDirectoryName(ThomasCraneBinding.VisualPath));
                AssetDatabase.Refresh();
                PrefabUtility.SaveAsPrefabAsset(visual, ThomasCraneBinding.VisualPath);
            }
            finally { Object.DestroyImmediate(visual); }
        }

        private static void SaveActor()
        {
            var actor = new GameObject("ThomasCrane");
            try
            {
                var agent = actor.AddComponent<NavMeshAgent>();
                agent.height = 2f;
                agent.radius = .5f;
                agent.stoppingDistance = agent.radius;
                actor.AddComponent<StalkerAI>();
                actor.GetComponent<AudioSource>().playOnAwake = false;
                actor.AddComponent<CraneHerding>();
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = "Placeholder Cube";
                fallback.transform.SetParent(actor.transform, false);
                fallback.transform.localPosition = Vector3.up * (agent.height * .5f);
                fallback.transform.localScale = new Vector3(agent.radius * 2f, agent.height, agent.radius * 2f);
                Object.DestroyImmediate(fallback.GetComponent<Collider>());
                ThomasCraneBinding.Apply(actor);
                PrefabUtility.SaveAsPrefabAsset(actor, ThomasCraneBinding.ActorPath);
            }
            finally { Object.DestroyImmediate(actor); }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
