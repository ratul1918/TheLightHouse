using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using System.Collections.Generic;
using Object=UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class DrownedWardrobeBake
    {
        const string Base="Assets/_Project/Characters/Drowned/";
        [MenuItem("TheLightHouse/Characters/Bake Drowned wardrobe")]
        public static void Run()
        {
            var rig=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/DrownedShallowsVisual.prefab");
            var skin=rig.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x=>x.name.Contains("LOD0"));
            var bones=skin.bones;
            var slots=bones.Select((b,i)=>(b.name,i)).ToDictionary(x=>x.name,x=>x.i);
            var binds=bones.Select(b=>b.worldToLocalMatrix*skin.transform.localToWorldMatrix).ToArray();
            foreach(string id in new[]{"Deckhand","Fisherman","Merchant"})
            {
                string root=Base+id+"/", path=root+"Drowned_"+id+".fbx";
                var importer=(ModelImporter)AssetImporter.GetAtPath(path);
                importer.materialImportMode=ModelImporterMaterialImportMode.None;
                importer.importAnimation=false;
                importer.isReadable=true;
                importer.SaveAndReimport();
                var model=AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<MeshFilter>();
                var mesh=Object.Instantiate(model.sharedMesh);
                var v=mesh.vertices;
                var weights=new BoneWeight[v.Length];
                for(int i=0;i<v.Length;i++)
                {
                    var p=model.transform.TransformPoint(v[i]);
                    p=new Vector3(p.x*1.91f,p.y*1.9f,p.z*1.9f-.035f);
                    v[i]=skin.transform.InverseTransformPoint(p);
                    float x=Mathf.Abs(p.x),y=p.y;
                    string side=p.x<0?"Left":"Right";
                    BoneWeight Pair(string a,string b,float t)
                    {
                        t=Mathf.SmoothStep(0,1,t);
                        return new BoneWeight{boneIndex0=slots[a],boneIndex1=slots[b],weight0=1-t,weight1=t};
                    }
                    BoneWeight Limb(string a,string b,float at,float span,float value)=>
                        Pair(side+a,side+b,Mathf.InverseLerp(at-span,at+span,value));
                    if(y>1.30f && x>.16f)
                        weights[i]=x<.32f?Pair("Chest",side+"UpperArm",(x-.16f)/.115f):
                            x<.62f?Limb("UpperArm","LowerArm",.47f,.085f,x):Limb("LowerArm","Hand",.755f,.055f,x);
                    else if(y>1.46f) weights[i]=y<1.57f?Pair("Chest","Neck",(y-1.46f)/.11f):Pair("Neck","Head",(y-1.57f)/.095f);
                    else if(y>1.05f) weights[i]=y<1.18f?Pair("Hips","Spine",(y-1.05f)/.13f):Pair("Spine","Chest",(y-1.18f)/.16f);
                    else if(y>.7f) weights[i]=Pair(side+"UpperLeg","Hips",(y-.82f)/.19f);
                    else weights[i]=y>.31f?Limb("LowerLeg","UpperLeg",.54f,.09f,y):Limb("Foot","LowerLeg",.14f,.07f,y);
                }
                mesh.vertices=v;mesh.bindposes=binds;mesh.boneWeights=weights;
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                var folder=root+"Resources/";
                if(!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))AssetDatabase.CreateFolder(root.TrimEnd('/'),"Resources");
                Save(mesh,folder+id+".asset");
                var far=Object.Instantiate(mesh);
                // Cluster within UV islands, retaining the original vertex attributes at each representative.
                var keys=new Dictionary<(Vector3Int,Vector2Int),int>();
                var map=new int[v.Length];var uv=mesh.uv;
                for(int j=0;j<v.Length;j++)
                {
                    var key=(Vector3Int.RoundToInt(v[j]*2600),Vector2Int.FloorToInt(uv[j]*24));
                    if(!keys.TryGetValue(key,out map[j]))keys[key]=map[j]=j;
                }
                var tris=mesh.triangles;var output=new List<int>();
                for(int j=0;j<tris.Length;j+=3)
                {
                    int a=map[tris[j]],b=map[tris[j+1]],c=map[tris[j+2]];
                    if(a==b||b==c||c==a)continue;
                    output.Add(a);output.Add(b);output.Add(c);
                }
                var used=output.Distinct().ToArray();var remap=new int[v.Length];
                for(int i=0;i<used.Length;i++)remap[used[i]]=i;
                var normals=mesh.normals;var tangents=mesh.tangents;
                far.Clear();far.vertices=used.Select(i=>v[i]).ToArray();far.normals=used.Select(i=>normals[i]).ToArray();
                far.uv=used.Select(i=>uv[i]).ToArray();far.tangents=used.Select(i=>tangents[i]).ToArray();
                far.bindposes=binds;far.boneWeights=used.Select(i=>weights[i]).ToArray();far.triangles=output.Select(i=>remap[i]).ToArray();
                far.RecalculateBounds();Save(far,folder+id+"Far.asset");
                var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                void Set(string slot,string suffix)
                {
                    var file=root+"Textures/"+id+"_"+suffix;
                    var tex=(TextureImporter)AssetImporter.GetAtPath(file);
                    tex.sRGBTexture=slot=="_BaseMap";
                    if(slot=="_BumpMap")tex.textureType=TextureImporterType.NormalMap;
                    tex.maxTextureSize=1024;tex.SaveAndReimport();
                    mat.SetTexture(slot,AssetDatabase.LoadAssetAtPath<Texture2D>(file));
                }
                Set("_BaseMap","basecolor.jpg");Set("_BumpMap","normal.jpg");Set("_MetallicGlossMap","metal.png");
                mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                Save(mat,folder+id+".mat");
                importer.isReadable=false;importer.SaveAndReimport();
                Debug.Log($"WARDROBE {id} {v.Length} -> {used.Length} bones={binds.Length} triangles={tris.Length/3}/{output.Count/3}");
            }
            AssetDatabase.SaveAssets();
        }
        static void Save(Object value,string path)
        {
            var existing=AssetDatabase.LoadMainAssetAtPath(path);
            if(!existing) AssetDatabase.CreateAsset(value,path);
            else {EditorUtility.CopySerialized(value,existing);EditorUtility.SetDirty(existing);}
        }
    }
}
