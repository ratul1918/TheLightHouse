using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class KeeperAssetBake
    {
        const string Art = "Assets/_Project/Art/Characters/";
        const string Folder = Art+"DanielKeeper/";
        const string ResourcesFolder = "Assets/_Project/Resources/";

        static T Save<T>(T obj,string path) where T : Object
        {
            var previous = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!previous) { AssetDatabase.CreateAsset(obj,path); return obj; }
            EditorUtility.CopySerialized(obj,previous);
            EditorUtility.SetDirty(previous);
            Object.DestroyImmediate(obj);
            return previous;
        }

        [MenuItem("TheLightHouse/Art/Bake Daniel keeper")]
        public static void Run()
        {
            var path = Folder+"DanielKeeper.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importLights = importer.importCameras = importer.isReadable = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var body = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var animator = body.GetComponent<Animator>();
            var skin = body.GetComponentInChildren<SkinnedMeshRenderer>();
            Debug.Log($"KEEPER body={skin.bounds} avatar={animator?.avatar?.isValid} human={animator?.avatar?.isHuman} slots={string.Join(",",skin.sharedMaterials.Select(m=>m.name))}");
            if (!animator || !animator.avatar || !animator.avatar.isValid || !animator.avatar.isHuman || skin.sharedMesh.subMeshCount!=5)
                throw new Exception("Invalid keeper import");
            var atlas = (TextureImporter)AssetImporter.GetAtPath(Folder+"DanielAtlas.jpg");
            atlas.maxTextureSize = 2048;
            atlas.mipmapEnabled = true;
            atlas.isReadable = false;
            atlas.SaveAndReimport();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(atlas.assetPath);
            var set = ScriptableObject.CreateInstance<KeeperAssets>();
            set.name="KeeperAssets";
            set.model=body;
            set.idle=AssetDatabase.LoadAllAssetsAtPath(Art+"ThomasCrane_Stalker/Models/Idle.fbx").OfType<AnimationClip>().First(c=>c.name=="Idle");
            if (!set.idle.humanMotion) throw new Exception("Idle not Humanoid");
            set.materials=skin.sharedMaterials.Select(m=>{
                string region=m.name;
                var mat=new Material(Shader.Find("TheLightHouse/Keeper Portrait")) { name=region };
                mat.SetTexture("_BaseMap",texture);
                mat.SetFloat("_Smoothness",region=="Boots"?.32f:region=="Jacket"?.24f:.12f);
                return Save(mat,Folder+region+".mat");
            }).ToArray();
            Save(set,ResourcesFolder+"KeeperAssets.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("KEEPER BAKE PASS");
        }

    }
}
