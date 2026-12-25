using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse.Editor
{
    public static class EscapeLadderBake
    {
        const string Art="Assets/_Project/Art/Watch/";
        const string Source=Art+"emergecyLadder";
        const string Output="Assets/_Project/Resources/EscapeLadder.prefab";
        const float Cut=.090f, End=.878f;
        public const float Rise=26.35f;
        const float GripRadius=.015f, SourceRadius=.0335f;
        const float FlightStep=Rise/88;
        static Vector3 FitRung(Vector3 point)
        {
            // The imported rungs have a 67 mm diameter. Keep the welds and taper into the existing hand bore.
            int index=Mathf.FloorToInt(point.y/FlightStep);
            if(index<0 || index>=11)return point;
            var centre=new Vector3(point.x,(index+.5f)*FlightStep,0);
            var radial=point-centre;
            if(radial.sqrMagnitude>.055f*.055f)return point;
            float taper=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.238f,.273f,Mathf.Abs(point.x)));
            return centre+radial*Mathf.Lerp(GripRadius/SourceRadius,1,taper);
        }
        [MenuItem("TheLightHouse/Art/Bake courtyard escape")]
        public static void Run()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Source+".fbx").GetComponentInChildren<MeshFilter>();
            var mesh=source.sharedMesh;
            var v=mesh.vertices;
            var n=mesh.normals;
            var uv=mesh.uv;
            float scale=Rise/8/(End-Cut);
            for(int i=0;i<v.Length;i++)
            {
                v[i]=source.transform.TransformPoint(v[i]);
                n[i]=source.transform.TransformDirection(n[i]);
            }
            var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"Galvanized.mat");
            if(!material)
            {
                material=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material,Art+"Galvanized.mat");
            }
            var normal=(TextureImporter)AssetImporter.GetAtPath(Source+"_normal.jpg");
            normal.textureType=TextureImporterType.NormalMap;
            normal.SaveAndReimport();
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Source+"_basecolor.jpg"));
            material.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(normal.assetPath));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic",.56f);
            material.SetFloat("_Smoothness",.38f);
            EditorUtility.SetDirty(material);
            var root=new GameObject("Emergency escape");
            try
            {
                for(int k=0;k<8;k++)
                {
                    bool top=k==7;
                    string file=Art+(top?"GrabRails":"Flight")+".asset";
                    var part=AssetDatabase.LoadAssetAtPath<Mesh>(file);
                    if(!part || k==0 || top)
                    {
                        if(!part){part=new Mesh();AssetDatabase.CreateAsset(part,file);}
                        var points=new List<Vector3>();var normals=new List<Vector3>();
                        var coords=new List<Vector2>();var faces=new List<int>();
                        var index=new Dictionary<Vector3Int,int>();
                        var tris=mesh.triangles;
                        for(int i=0;i<tris.Length;i+=3)
                        {
                            float y=(v[tris[i]].y+v[tris[i+1]].y+v[tris[i+2]].y)/3;
                            if(y<Cut||(!top && y>End))continue;
                            for(int j=0;j<3;j++)
                            {
                                int a=tris[i+j];
                                Vector3 p=v[a];
                                if(Mathf.Abs(p.y-Cut)<.004f)p.y=Cut;
                                if(!top && Mathf.Abs(p.y-End)<.004f)p.y=End;
                                p=new Vector3(p.x,p.y-Cut,p.z-.0423f)*scale;
                                var key=Vector3Int.RoundToInt(p*65);
                                if(!index.TryGetValue(key,out int value))
                                {
                                    index[key]=value=points.Count;
                                    points.Add(FitRung(p));normals.Add(n[a]);coords.Add(uv[a]);
                                }
                                faces.Add(value);
                            }
                            int b=faces.Count;
                            if(faces[b-1]==faces[b-2]||faces[b-2]==faces[b-3]||faces[b-3]==faces[b-1])faces.RemoveRange(b-3,3);
                        }
                        part.Clear();part.indexFormat=IndexFormat.UInt32;
                        part.SetVertices(points);part.SetNormals(normals);part.SetUVs(0,coords);part.SetTriangles(faces,0);
                        part.RecalculateTangents();EditorUtility.SetDirty(part);
                        Debug.Log("FLIGHT "+part.bounds+" triangles "+faces.Count/3);
                    }
                    var flight=new GameObject(top?"Landing handles":"Flight "+k);
                    flight.transform.SetParent(root.transform,false);
                    flight.transform.localRotation=Quaternion.Euler(0,180,0);
                    flight.transform.localPosition=Vector3.up*(k*Rise/8);
                    flight.AddComponent<MeshFilter>().sharedMesh=part;
                    var r=flight.AddComponent<MeshRenderer>();
                    r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;
                }
                var steel=new List<CombineInstance>();
                var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                void Beam(Vector3 a,Vector3 b,float width,float height)
                {
                    var diff=b-a;
                    steel.Add(new CombineInstance{mesh=cube,transform=Matrix4x4.TRS((a+b)*.5f,
                        Quaternion.LookRotation(diff,Mathf.Abs(diff.normalized.y)>.99f?Vector3.forward:Vector3.up),
                        new Vector3(width,height,diff.magnitude+.012f))});
                }
                for(int i=0;i<=8;i++)
                {
                    float y=.32f+i*(Rise-.8f)/8;
                    float depth=1.1f+y*.05f;
                    foreach(float x in new[]{-.38f,.38f})
                    {
                        Beam(new(x,y,0),new(x,y,depth),.068f,.082f);
                        Beam(new(x,y,.32f),new(x,y-.31f,depth),.036f,.054f);
                    }
                }
                Vector3 Cage(int i,float y)
                {
                    float a=i*Mathf.PI/12;
                    return new(.594f*Mathf.Cos(a),y,-.28f-.79f*Mathf.Sin(a));
                }
                for(float y=2.45f;y<Rise;y+=1.5f)
                {
                    for(int i=0;i<12;i++)Beam(Cage(i,y),Cage(i+1,y),.022f,.046f);
                    foreach(int i in new[]{0,12}) Beam(Cage(i,y),new(i==0?.38f:-.38f,y,0),.03f,.045f);
                }
                for(int i=0;i<=12;i+=3) Beam(Cage(i,2.45f),Cage(i,Rise),.025f,.022f);
                foreach(float x in new[]{-.64f,.64f})
                {
                    Beam(new(x,Rise,0),new(x,Rise+1.08f,0),.065f,.055f);
                    Beam(new(x,Rise+1.08f,0),new(x,Rise+1.08f,1.5f),.06f,.06f);
                    Beam(new(x,Rise+.53f,0),new(x,Rise+.53f,1.5f),.04f,.04f);
                }
                var steelMesh=new Mesh();steelMesh.CombineMeshes(steel.ToArray());
                Mesh Store(string name,Mesh m)
                {
                    string path=Art+name+".asset";
                    var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if(!old){AssetDatabase.CreateAsset(m,path);return m;}
                    EditorUtility.CopySerialized(m,old);EditorUtility.SetDirty(old);return old;
                }
                root.AddComponent<MeshFilter>().sharedMesh=Store("Safety cage",steelMesh);
                root.AddComponent<MeshRenderer>().sharedMaterial=material;
                void Box(Vector3 center,Vector3 size)
                {
                    var box=root.AddComponent<BoxCollider>();box.center=center;box.size=size;
                }
                Box(new(0,Rise-.09f,.75f),new(1.32f,.18f,1.5f));
                Box(new(0,Rise/2,0),new(.85f,Rise,.13f));
                Box(new(0,Rise+.53f,0),new(1.3f,1.06f,.08f));
                foreach(float x in new[]{-.65f,.65f})Box(new(x,Rise+.53f,.72f),new(.07f,1.06f,1.5f));
                foreach(var name in new[]{"Handrail","Iron Curb","Guard Collider"})
                {
                    bool guard=name=="Guard Collider",rail=name=="Handrail";
                    var ring=ArchitectureMeshBuilder.Strip(name,guard?5.77f:5.75f,guard||rail?5.83f:5.92f,171.5f,518.5f,
                        26.5f+(guard?1.06f:rail?1.1f:.1f),26.5f+(guard?1.06f:rail?1.1f:.1f),guard?1.06f:rail?.08f:.31f,94);
                    var slot=new GameObject(name);slot.transform.SetParent(root.transform,false);
                    slot.AddComponent<MeshFilter>().sharedMesh=Store("Open "+name,ring);
                }
                PrefabUtility.SaveAsPrefabAsset(root,Output);
                AssetDatabase.SaveAssets();
            }
            finally{Object.DestroyImmediate(root);}
        }
    }
}
