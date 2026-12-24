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
        const string Folder = "Assets/_Project/Art/Watch/";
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
            var path = Folder+"Daniel_idle.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importAnimation = true;
            importer.importLights = importer.importCameras = false;
            importer.globalScale=1.82f;
            importer.isReadable=true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.SaveAndReimport();
            var body = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var actor=body.GetComponent<Animator>();
            if(!actor || !actor.isHuman) throw new Exception("Daniel needs a valid humanoid");
            var skin=body.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh=Object.Instantiate(skin.sharedMesh);
            var groups=Enumerable.Range(0,5).Select(_=>new List<int>()).ToArray();
            var vertices=mesh.vertices;
            var triangles=mesh.triangles;
            for(int t=0;t<triangles.Length;t+=3)
            {
                var centre=skin.transform.TransformPoint((vertices[triangles[t]]+vertices[triangles[t+1]]+vertices[triangles[t+2]])/3);
                float x=Mathf.Abs(centre.x), y=centre.y;
                int zone=y>1.53f || (x>.205f && y<.91f && y>.66f) ? 0 :
                    y<.215f ? 4 : y<.81f ? 3 : x<.067f && y>1.07f && centre.z>.055f ? 2 : 1;
                groups[zone].Add(triangles[t]);groups[zone].Add(triangles[t+1]);groups[zone].Add(triangles[t+2]);
            }
            mesh.subMeshCount=groups.Length;
            for(int i=0;i<groups.Length;i++) mesh.SetTriangles(groups[i],i);
            var saved=Save(mesh,Folder+"WatchKeeper.asset");
            var copy=Object.Instantiate(body);
            copy.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh=saved;
            var set=Resources.Load<KeeperAssets>("KeeperAssets");
            set.model=PrefabUtility.SaveAsPrefabAsset(copy,Folder+"WatchKeeper.prefab");
            Object.DestroyImmediate(copy);
            var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"Daniel_idle_basecolor.jpg");
            set.materials=new[]{"Skin","Jacket","Sweater","Trousers","Boots"}.Select(region=>{
                var mat=new Material(Shader.Find("TheLightHouse/Keeper Portrait")){name=region};
                mat.SetTexture("_BaseMap",texture);
                mat.SetFloat("_Smoothness",region=="Boots"?.32f:.19f);
                return Save(mat,Folder+region+".mat");
            }).ToArray();
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            KeeperStrideBake.Run();
            Debug.Log("KEEPER BAKE PASS "+skin.bounds+" "+string.Join(",",groups.Select(g=>g.Count)));
        }
    }
}
