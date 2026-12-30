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
            // The merchant and the passenger wear long coats. See DrownedCoatBake.
            foreach(string id in new[]{"Deckhand","Fisherman"})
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
                var intoSkin=skin.transform.worldToLocalMatrix*Matrix4x4.Scale(new Vector3(1.91f,1.9f,1.9f))*model.transform.localToWorldMatrix;
                var normalMatrix=intoSkin.inverse.transpose;
                var sourceNormals=mesh.normals;
                var weights=new BoneWeight[v.Length];
                for(int i=0;i<v.Length;i++)
                {
                    var p=model.transform.TransformPoint(v[i]);
                    p=new Vector3(p.x*1.91f,p.y*1.9f,p.z*1.9f-.035f);
                    // Centre the boot on the ankle, tapering to the original coat at the hip.
                    float cuff=Mathf.SmoothStep(1,0,(p.y-.24f)/.56f);
                    float lateral=Mathf.Clamp(p.x/.09f,-1,1);
                    p.x-=lateral*.039f*cuff;
                    p.z+=.044f*cuff;
                    v[i]=skin.transform.InverseTransformPoint(p);
                    sourceNormals[i]=normalMatrix.MultiplyVector(sourceNormals[i]).normalized;
                    float x=Mathf.Abs(p.x),y=p.y;
                    string side=p.x<0?"Left":"Right";
                    BoneWeight Pair(string a,string b,float t)
                    {
                        t=Mathf.SmoothStep(0,1,t);
                        return new BoneWeight{boneIndex0=slots[a],boneIndex1=slots[b],weight0=1-t,weight1=t};
                    }
                    BoneWeight Limb(string a,string b,float at,float span,float value)=>
                        Pair(side+a,side+b,Mathf.InverseLerp(at-span,at+span,value));
                    if(y>1.38f && x>.137f)
                        weights[i]=x<.32f?Pair(side+"Shoulder",side+"UpperArm",(x-.15f)/.112f):
                            x<.62f?Limb("UpperArm","LowerArm",.47f,.085f,x):Limb("LowerArm","Hand",.755f,.055f,x);
                    else if(y>1.46f) weights[i]=y<1.57f?Pair("Chest","Neck",(y-1.46f)/.11f):Pair("Neck","Head",(y-1.57f)/.095f);
                    else if(y>1.05f) weights[i]=y<1.18f?Pair("Hips","Spine",(y-1.05f)/.13f):Pair("Spine","Chest",(y-1.18f)/.16f);
                    else if(y>.7f) weights[i]=Pair(side+"UpperLeg","Hips",(y-.78f+.09f*(1-Mathf.Clamp01(x/.09f)))/.215f);
                    else if(y<.17f && p.z>.085f) weights[i]=Limb("Foot","Toes",.135f,.05f,p.z);
                    else weights[i]=y>.31f?Limb("LowerLeg","UpperLeg",.54f,.09f,y):Limb("Foot","LowerLeg",.14f,.07f,y);
                }
                weights=Relax(weights,v,mesh.triangles,bones.Length,3);
                mesh.vertices=v;mesh.normals=sourceNormals;mesh.bindposes=binds;mesh.boneWeights=weights;
                mesh.RecalculateBounds();mesh.RecalculateTangents();
                var folder=root+"Resources/";
                if(!AssetDatabase.IsValidFolder(folder.TrimEnd('/')))AssetDatabase.CreateFolder(root.TrimEnd('/'),"Resources");
                Save(mesh,folder+id+".asset");
                var far=Distant(mesh,skin.transform,_=>1);
                Save(far,folder+id+"Far.asset");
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
                mat.SetFloat("_Smoothness",.46f);
                mat.SetFloat("_BumpScale",.78f);
                mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                Save(mat,folder+id+".mat");
                importer.isReadable=false;importer.SaveAndReimport();
                Debug.Log($"WARDROBE {id} {v.Length} -> {far.vertexCount} bones={binds.Length} triangles={mesh.triangles.Length/3}/{far.triangles.Length/3}");
            }
            AssetDatabase.SaveAssets();
        }
        internal static BoneWeight[] Relax(BoneWeight[] weights,Vector3[] v,int[] triangles,int boneCount,int passes)
        {
            // Smooth at welded positions so duplicated UV boundaries deform identically.
            var rings=new Dictionary<Vector3Int,HashSet<int>>();
            var weld=v.Select(x=>Vector3Int.RoundToInt(x*1000000)).ToArray();
            for(int i=0;i<triangles.Length;i++)
            {
                var point=weld[triangles[i]];
                if(!rings.TryGetValue(point,out var ring)) rings[point]=ring=new();
                int a=i-i%3;
                for(int k=0;k<3;k++)ring.Add(triangles[a+k]);
            }
            for(int pass=0;pass<passes;pass++)
            {
                var result=(BoneWeight[])weights.Clone();
                var totals=new float[boneCount];
                for(int i=0;i<v.Length;i++)
                {
                    if(!rings.TryGetValue(weld[i],out var ring))continue;
                    System.Array.Clear(totals,0,totals.Length);
                    foreach(int j in ring)
                    {
                        var w=weights[j];
                        totals[w.boneIndex0]+=w.weight0;totals[w.boneIndex1]+=w.weight1;
                        totals[w.boneIndex2]+=w.weight2;totals[w.boneIndex3]+=w.weight3;
                    }
                    int Best(){
                        int n=0;for(int k=1;k<totals.Length;k++)if(totals[k]>totals[n])n=k;
                        return n;
                    }
                    int a=Best();float wa=totals[a];totals[a]=0;
                    int b=Best();float wb=totals[b];totals[b]=0;
                    int c=Best();float wc=totals[c];totals[c]=0;
                    int e=Best();float we=totals[e],sum=wa+wb+wc+we;
                    result[i]=new BoneWeight{boneIndex0=a,boneIndex1=b,boneIndex2=c,boneIndex3=e,
                        weight0=wa/sum,weight1=wb/sum,weight2=wc/sum,weight3=we/sum};
                }
                weights=result;
            }
            return weights;
        }
        internal static Mesh Distant(Mesh mesh,Transform space,Func<float,float> detail)
        {
            var v=mesh.vertices;var weights=mesh.boneWeights;
            var far=Object.Instantiate(mesh);
            // Cluster within UV islands, retaining the original vertex attributes at each representative.
            var cells=new Dictionary<Vector3Int,int>();
            var position=new int[v.Length];
            var keys=new Dictionary<(Vector3Int,Vector2Int),int>();
            var map=new int[v.Length];var uv=mesh.uv;
            for(int j=0;j<v.Length;j++)
            {
                var cell=Vector3Int.RoundToInt(v[j]*3150*detail(space.TransformPoint(v[j]).y));
                // Never weld the inner seams of opposite trouser legs.
                cell.x=2*cell.x+(space.TransformPoint(v[j]).x<0?1:0);
                if(!cells.TryGetValue(cell,out position[j]))cells[cell]=position[j]=j;
                var key=(cell,Vector2Int.FloorToInt(uv[j]*24));
                if(!keys.TryGetValue(key,out map[j]))keys[key]=map[j]=j;
            }
            var tris=mesh.triangles;var output=new List<int>();
            for(int j=0;j<tris.Length;j+=3)
            {
                int a=map[tris[j]],b=map[tris[j+1]],c=map[tris[j+2]];
                if(position[a]==position[b]||position[b]==position[c]||position[c]==position[a])continue;
                output.Add(a);output.Add(b);output.Add(c);
            }
            var used=output.Distinct().ToArray();var remap=new int[v.Length];
            for(int i=0;i<used.Length;i++)remap[used[i]]=i;
            var normals=mesh.normals;var tangents=mesh.tangents;
            far.Clear();far.vertices=used.Select(i=>v[position[i]]).ToArray();far.normals=used.Select(i=>normals[i]).ToArray();
            far.uv=used.Select(i=>uv[i]).ToArray();far.tangents=used.Select(i=>tangents[i]).ToArray();
            far.bindposes=mesh.bindposes;far.boneWeights=used.Select(i=>weights[position[i]]).ToArray();far.triangles=output.Select(i=>remap[i]).ToArray();
            far.RecalculateBounds();
            return far;
        }
        internal static void Save(Object value,string path)
        {
            value.name=System.IO.Path.GetFileNameWithoutExtension(path);
            var existing=AssetDatabase.LoadMainAssetAtPath(path);
            // Mesh native buffers can survive CopySerialized with a stale vertex count.
            // Replace the serialized asset in place, retaining its .meta and references.
            if(!existing || value is Mesh) AssetDatabase.CreateAsset(value,path);
            else {EditorUtility.CopySerialized(value,existing);EditorUtility.SetDirty(existing);}
        }
    }
}
