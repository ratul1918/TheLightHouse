using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class DanielAssets
    {
        private const string Art = "Assets/_Project/Art/Characters/DanielHale_FPV";
        private const string Model = Art + "/Models/DanielHale_FPV_Rigged.fbx";
        private const string Clips = Art + "/Animations";
        internal const string Prefab = "Assets/_Project/Prefabs/Characters/DanielHale_FPV.prefab";
        private const string Digits = "Thumb Index Middle Ring Little";

        [MenuItem("TheLightHouse/Characters/Reimport Daniel Hale FPV")]
        public static void Build()
        {
            var importer = AssetImporter.GetAtPath(Model) as ModelImporter;
            if (!importer) throw new InvalidOperationException("Daniel's derived FBX is missing.");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.preserveHierarchy = true;
            importer.optimizeGameObjects = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = false;
            importer.isReadable = false;
            importer.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(Model).OfType<Avatar>().FirstOrDefault();
            if (!avatar || !avatar.isValid || avatar.isHuman)
                throw new InvalidOperationException("Daniel needs a valid Generic Avatar.");
            var controller = BuildAnimations();
            SavePrefab(model, avatar, controller, Material());
        }

        private static Material Material()
        {
            string color = Art + "/Textures/DanielHale_FPV_basecolor.jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(color);
            importer.maxTextureSize = 2048;
            importer.sRGBTexture = true;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.SaveAndReimport();
            string path = Art + "/Materials/Daniel Oilskin and Hands.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(color);
            material.SetTexture("_BaseMap", texture);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", .32f);
            EditorUtility.SetDirty(material);
            Debug.Log($"DANIEL TEXTURE {texture.width}x{texture.height} {texture.format} {texture.mipmapCount} mips");
            return material;
        }

        private static AnimatorController BuildAnimations()
        {
            string path = Clips + "/DanielHale_FPV.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller)
            {
                AddPendingRoles(controller.layers[0].stateMachine);
                AssetDatabase.SaveAssets();
                return controller;
            }
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Gait", AnimatorControllerParameterType.Float);
            var machine = controller.layers[0].stateMachine;
            var idle = Cycle("Idle", 1.6f, new Vector3(.0015f,.002f,0f));
            var walk = Cycle("Walk", .62f, new Vector3(.005f,.006f,.003f));
            var sprint = Cycle("Sprint", .48f, new Vector3(.010f,.012f,.008f));
            var torchIdle = Cycle("FlashlightIdle", 1.6f, new Vector3(.001f,.0015f,.001f));
            var torchWalk = Cycle("FlashlightWalk", .68f, new Vector3(.003f,.004f,.002f));

            AddTree("Locomotion", idle, walk, sprint);
            AddTree("Flashlight", torchIdle, torchWalk, sprint);
            machine.defaultState = machine.states.Single(state => state.state.name=="Locomotion").state;
            var reach = Beat("Reach", .42f, new Vector3(-.025f,.018f,.045f));
            var pickup = Beat("Pickup", .42f, new Vector3(-.021f,.026f,.058f));
            var switchToggle = Beat("SwitchToggle",.22f,new Vector3(.002f,.011f,.009f));
            var inspect = Beat("ItemInspect",.42f,new Vector3(-.015f,.029f,.035f));
            var repair = Beat("GeneratorRepair",.42f,new Vector3(-.028f,.012f,.048f));
            Add(DanielCue.Reach,reach);
            Add(DanielCue.Pickup,pickup);
            Add(DanielCue.DoorOpen,Beat("DoorOpen",.42f,new Vector3(-.020f,.008f,.055f)));
            Add(DanielCue.ButtonPress,switchToggle);
            Add(DanielCue.SwitchToggle,switchToggle);
            Add(DanielCue.ItemInspect,inspect);
            Add(DanielCue.Hide,Beat("Hide",.36f,new Vector3(0f,-.046f,-.018f)));
            Add(DanielCue.HoldBreath,idle);
            Add(DanielCue.Crouch,Cycle("Crouch",.9f,new Vector3(.002f,.003f,.001f),-.035f));
            Add(DanielCue.Jump,Beat("Jump",.24f,new Vector3(0f,-.024f,-.015f)));
            Add(DanielCue.Land,Beat("Land",.25f,new Vector3(.002f,-.034f,-.014f)));
            Add(DanielCue.FlashlightEquip,CreateMotion("FlashlightEquip",.45f,false,new Vector3(0f,-.13f,-.036f),new Vector3(0f,-.03f,0f),Vector3.zero));
            Add(DanielCue.FlashlightUnequip,CreateMotion("FlashlightUnequip",.45f,false,Vector3.zero,new Vector3(0f,-.035f,0f),new Vector3(0f,-.13f,-.036f)));
            Add(DanielCue.AxeEquip,Beat("AxeEquip",.32f,new Vector3(.025f,-.045f,-.02f)));
            Add(DanielCue.AxeIdle,Cycle("AxeIdle",1.22f,new Vector3(.004f,.004f,.002f)));
            Add(DanielCue.AxeLightAttack,CreateMotion("AxeLightAttack",.38f,false,Vector3.zero,new Vector3(-.105f,.065f,.095f),Vector3.zero));
            Add(DanielCue.AxeHeavyAttack,CreateMotion("AxeHeavyAttack",.72f,false,Vector3.zero,new Vector3(.10f,.12f,-.015f),new Vector3(-.12f,-.045f,.14f),Vector3.zero));
            Add(DanielCue.AxeBlock,CreateMotion("AxeBlock",.20f,false,Vector3.zero,new Vector3(-.035f,.07f,.03f)));
            Add(DanielCue.AxeShove,Beat("AxeShove",.32f,new Vector3(-.036f,.026f,.105f)));
            Add(DanielCue.AxeUnequip,Beat("AxeUnequip",.32f,new Vector3(.025f,-.075f,-.015f)));
            Add(DanielCue.FuelPour,repair);
            Add(DanielCue.GeneratorRepair,repair);
            Add(DanielCue.HandCrank,Cycle("HandCrank",.64f,new Vector3(.014f,.042f,.027f),.021f));
            Add(DanielCue.RadioTune,Beat("RadioTune",.42f,new Vector3(-.025f,.018f,.034f)));
            Add(DanielCue.JournalInspect,inspect);
            Add(DanielCue.TapeRecorderInteract,switchToggle);
            AddPendingRoles(machine);
            EditorUtility.SetDirty(machine);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;

            void Add(DanielCue cue, AnimationClip clip)
            {
                var state=machine.AddState(cue.ToString());
                state.motion=clip;
                EditorUtility.SetDirty(state);
            }

            void AddTree(string name, Motion a, Motion b, Motion c)
            {
                var state=controller.CreateBlendTreeInController(name,out var tree);
                tree.blendParameter="Gait";
                tree.useAutomaticThresholds=false;
                tree.AddChild(a,0f);
                tree.AddChild(b,1f);
                tree.AddChild(c,2f);
                EditorUtility.SetDirty(tree);
                EditorUtility.SetDirty(state);
            }
        }

        private static void AddPendingRoles(AnimatorStateMachine machine)
        {
            var roles = new[] { (DanielCue.FuseInsert,"Reach"), (DanielCue.FuseRemove,"Pickup"),
                (DanielCue.PadlockTurn,"SwitchToggle"), (DanielCue.KeyInsert,"Reach"), (DanielCue.KeyTurn,"SwitchToggle") };
            foreach (var (role, source) in roles)
            {
                if (machine.states.Any(entry => entry.state.name == role.ToString())) continue;
                var state = machine.AddState(role.ToString());
                state.motion = AssetDatabase.LoadAssetAtPath<AnimationClip>(Clips+"/FPV_"+source+".anim");
                EditorUtility.SetDirty(state);
                EditorUtility.SetDirty(machine);
            }
        }

        private static AnimationClip Cycle(string label,float duration,Vector3 range,float lower=0f)
        {
            Vector3 neutral=Vector3.up*lower;
            return CreateMotion(label,duration,true,neutral,neutral+range,neutral,
                neutral+new Vector3(-range.x,range.y,-range.z),neutral);
        }

        private static AnimationClip Beat(string label,float duration,Vector3 peak)
            => CreateMotion(label,duration,false,Vector3.zero,peak,Vector3.zero);

        private static AnimationClip CreateMotion(string label,float duration,bool loop,params Vector3[] poses)
        {
            string name="FPV_"+label;
            string path=Clips+"/"+name+".anim";
            var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip) return clip;
            clip=new AnimationClip { name=name, frameRate=60f };
            for (int axis=0;axis<3;axis++)
            {
                int channel=axis;
                var keys=poses.Select((pose,index)=>new Keyframe(duration*index/(poses.Length-1),pose[channel])).ToArray();
                var curve=new AnimationCurve(keys);
                for(int k=0;k<keys.Length;k++) curve.SmoothTangents(k,0f);
                AnimationUtility.SetEditorCurve(clip,
                    EditorCurveBinding.FloatCurve("Motion",typeof(Transform),"m_LocalPosition."+"xyz"[axis]),curve);
            }
            var settings=AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime=loop;
            AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,path);
            return clip;
        }

        private static void SavePrefab(GameObject model,Avatar avatar,AnimatorController controller,Material material)
        {
            var root=new GameObject("DanielHale_FPV");
            try
            {
                Transform motion=Child(root.transform,"Motion",Vector3.zero);
                var rig=(GameObject)PrefabUtility.InstantiatePrefab(model,motion);
                PrefabUtility.UnpackPrefabInstance(rig,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                if(rig.TryGetComponent<Animator>(out var importerAnimator)) Object.DestroyImmediate(importerAnimator);
                var animator=root.AddComponent<Animator>();
                animator.avatar=avatar;
                animator.runtimeAnimatorController=controller;
                animator.applyRootMotion=false;
                animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
                var skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                skin.gameObject.layer=LayerMask.NameToLayer("Viewmodel");
                skin.renderingLayerMask=3u;
                skin.shadowCastingMode=ShadowCastingMode.Off;
                skin.receiveShadows=false;
                skin.skinnedMotionVectors=false;
                skin.updateWhenOffscreen=false;
                skin.sharedMaterial=material;
                var bounds=skin.localBounds;
                bounds.Expand(bounds.size*.5f);
                skin.localBounds=bounds;
                var component=root.AddComponent<DanielViewmodel>();
                var so=new SerializedObject(component);
                var transforms=rig.GetComponentsInChildren<Transform>();
                Put("animator",animator);
                Put("skin",skin);
                Put("leftForearm",Bone("Forearm_L"));
                Put("rightForearm",Bone("Forearm_R"));
                Put("leftHand",Bone("Hand_L"));
                Put("rightHand",Bone("Hand_R"));
                Put("leftPalmGuide",Bone("PalmGuide_L"));
                Put("rightPalmGuide",Bone("PalmGuide_R"));
                Put("leftSocket",Child(root.transform,"LeftHandSocket",Vector3.zero));
                Put("rightSocket",Child(root.transform,"RightHandSocket",Vector3.zero));
                Put("twoHandGripTarget",Child(root.transform,"TwoHandGripTarget",new Vector3(.035f,-.26f,.48f)));
                Put("interactionTarget",Child(root.transform,"InteractionTarget",new Vector3(-.09f,-.11f,.56f)));
                DigitsFor("leftDigits","L");
                DigitsFor("rightDigits","R");
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,Prefab);
                AssetDatabase.SaveAssets();
                Debug.Log($"DANIEL RIG generic={avatar.isValid && !avatar.isHuman} bones=41, mesh={skin.sharedMesh.vertexCount}v {skin.sharedMesh.GetIndexCount(0)/3}t, hands={Bone("Hand_L").position:F3}/{Bone("Hand_R").position:F3}");

                Transform Bone(string name)=>transforms.Single(t=>t.name==name);
                void Put(string key,Object value)=>so.FindProperty(key).objectReferenceValue=value;
                void DigitsFor(string field,string side)
                {
                    var list=so.FindProperty(field);
                    list.arraySize=15;
                    int i=0;
                    foreach(string finger in Digits.Split(' '))
                        for(int joint=1;joint<=3;joint++)
                            list.GetArrayElementAtIndex(i++).objectReferenceValue=Bone($"{finger}_{joint:00}_{side}");
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static Transform Child(Transform parent,string name,Vector3 position)
        {
            var child=new GameObject(name).transform;
            child.SetParent(parent,false);
            child.localPosition=position;
            return child;
        }

        internal static void Bind(Transform camera)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!prefab || !camera || camera.GetComponentInChildren<DanielViewmodel>(true)) return;
            PrefabUtility.InstantiatePrefab(prefab,camera);
        }
    }
}
