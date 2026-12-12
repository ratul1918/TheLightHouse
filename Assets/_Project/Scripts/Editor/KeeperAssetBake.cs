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
            BakeSleeves();
            AssetDatabase.SaveAssets();
            Debug.Log("KEEPER BAKE PASS");
        }

        static void BakeSleeves()
        {
            var arms=AssetDatabase.LoadAssetAtPath<GameObject>(Art+"DanielHale_FPV/Models/DanielHale_FPV_Rigged.fbx");
            var skin=arms.GetComponentInChildren<SkinnedMeshRenderer>();
            var fabric=skin.bones.Select(b=>b.name.StartsWith("Sleeve_")||b.name.StartsWith("Forearm_")).ToArray();
            var mesh=Object.Instantiate(skin.sharedMesh);
            mesh.name="KeeperSleeves";
            var weights=mesh.boneWeights;
            float Weight(int i)
            {
                var w=weights[i];
                return (fabric[w.boneIndex0]?w.weight0:0)+(fabric[w.boneIndex1]?w.weight1:0)+
                    (fabric[w.boneIndex2]?w.weight2:0)+(fabric[w.boneIndex3]?w.weight3:0);
            }
            var hands=new List<int>();
            var sleeves=new List<int>();
            var triangles=mesh.triangles;
            for (int i=0;i<triangles.Length;i+=3)
            {
                int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                var list=Weight(a)+Weight(b)+Weight(c)>2.25f?sleeves:hands;
                list.Add(a); list.Add(b); list.Add(c);
            }
            if (hands.Count==0 || sleeves.Count==0) throw new Exception("Missing sleeve region");
            mesh.subMeshCount=2;
            mesh.SetTriangles(hands,0,false);
            mesh.SetTriangles(sleeves,1,false);
            Debug.Log($"KEEPER sleeves={sleeves.Count/3} hands={hands.Count/3}");
            Save(mesh,ResourcesFolder+"KeeperSleeves.asset");
        }
    }
}
