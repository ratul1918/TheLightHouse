using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    // Bake detail on the two original LODs. Head-local coordinates stay on the skin even
    // when the reach animation puts a hand across the mouth.
    sealed class ShallowsFaceCoordinates : AssetPostprocessor
    {
        const string Source="Assets/_Project/Art/Characters/Drowned_Shallows/Models/Shallows_Rigged.fbx";
        public override uint GetVersion() => 3;

        void OnPostprocessModel(GameObject root)
        {
            if(assetPath!=Source) return;
            foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int skull=Array.FindIndex(skin.bones,b=>b && b.name=="Head");
                if(skull<0) { Debug.LogError("Shallows mesh has no Head bone",skin); continue; }
                Mesh mesh=skin.sharedMesh;
                var bind=mesh.bindposes[skull];
                var points=mesh.vertices;
                var weights=mesh.boneWeights;
                var face=new List<Vector2>(points.Length+512);
                var surface=new List<Vector2>(points.Length+512);
                int count=0;
                for(int i=0;i<points.Length;i++)
                {
                    var w=weights[i];
                    Vector3 p=bind.MultiplyPoint3x4(points[i])*100;
                    bool head=w.boneIndex0==skull || w.boneIndex1==skull && w.weight1>.08f ||
                        w.boneIndex2==skull && w.weight2>.08f || w.boneIndex3==skull && w.weight3>.08f;
                    face.Add(new Vector2(p.x,p.y));
                    surface.Add(new Vector2(head ? Mathf.InverseLerp(.028f,.086f,p.z) : 0,0));
                    if(head) count++;
                }
                if(mesh.subMeshCount==1 && mesh.blendShapeCount==0)
                    Dress(mesh,skull,bind.inverse,face,surface);
                mesh.SetUVs(2,face);
                mesh.SetUVs(3,surface);
                Debug.Log($"Shallows facial coordinates {mesh.name} {count}/{points.Length}, dressed triangles {mesh.GetIndexCount(0)/3}");
            }
        }

        // Millimetres in the measured head bind frame. Added surfaces share the existing
        // renderer, material, skinning and shadow passes. No runtime accessory hierarchy.
        static void Dress(Mesh mesh,int skull,Matrix4x4 frame,List<Vector2> face,List<Vector2> surface)
        {
            var v=new List<Vector3>(mesh.vertices);
            var n=new List<Vector3>(mesh.normals);
            var uv=new List<Vector2>(mesh.uv);
            var tangents=new List<Vector4>(mesh.tangents);
            var weights=new List<BoneWeight>(mesh.boneWeights);
            var indices=new List<int>(mesh.triangles);
            var head=new BoneWeight {boneIndex0=skull,weight0=1};
            bool near=mesh.name.EndsWith("0",StringComparison.Ordinal);
            var random=new System.Random(172);
            float R()=>(float)random.NextDouble();
            void Point(Vector3 p,Vector3 normal,float shade,float kind)
            {
                v.Add(frame.MultiplyPoint3x4(p*.00001f));
                n.Add(frame.MultiplyVector(normal).normalized);
                if(tangents.Count!=0) tangents.Add(new Vector4(1,0,0,1));
                weights.Add(head);
                uv.Add(Vector2.zero);
                face.Add(Vector2.zero);
                surface.Add(new Vector2(shade,kind));
            }
            void Tri(int a,int b,int c)
            {
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
            // Uneven strips of wet wrack drape from the temples and under the occiput.
            for(int k=0;k<(near?36:16);k++)
            {
                float sign=k%2==0 ? 1 : -1;
                float angle=Mathf.Lerp(.66f,2.8f,R());
                var axis=new Vector3(sign*Mathf.Sin(angle),0,Mathf.Cos(angle));
                var across=Vector3.Cross(Vector3.up,axis);
                float width=2+R()*9,length=195+R()*214,twist=R()*6;
                int steps=near?8:5;
                for(int j=0;j<=steps;j++)
                {
                    float t=j/(float)steps;
                    float r=54+48*Mathf.SmoothStep(0,1,Mathf.Min(1,t*5))+Mathf.Sin(t*9+twist)*5;
                    Vector3 p=new Vector3(6,161-length*t,51-52*t)+axis*r+across*(Mathf.Sin(t*8+twist)*9);
                    Vector3 span=(across+axis*Mathf.Sin(t*10+twist)*.77f)*width*(1-t*.98f);
                    int i=v.Count;
                    Point(p-span,axis-across*.44f,.14f,1);
                    Point(p+span,axis+across*.44f,.7f,1);
                    if(j==0)continue;
                    Tri(i-2,i,i-1);Tri(i-1,i,i+1);
                    Tri(i-1,i,i-2);Tri(i+1,i,i-1);
                }
            }
            // Clusters of hollow acorn barnacles with a chalk rim and dark inner wall.
            int sides=near?7:5;
            for(int k=0;k<(near?32:9);k++)
            {
                float a=(k%4==0 ? -1 : 1)*(.62f+R()*.68f);
                float b=.23f+R()*.92f;
                var radial=new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Cos(a)*Mathf.Cos(b));
                var centre=new Vector3(5,94,44)+radial*88;
                var x=Vector3.Cross(Vector3.up,radial).normalized;
                var y=Vector3.Cross(radial,x);
                float size=2.8f+R()*8.6f;
                for(int ring=0;ring<4;ring++)
                for(int j=0;j<sides;j++)
                {
                    float u=2*Mathf.PI*j/sides;
                    var side=x*Mathf.Cos(u)+y*Mathf.Sin(u);
                    float radius=ring switch {0=>1,1=>.69f,2=>.45f,_=>.02f};
                    float height=ring switch {0=>-1.9f,1=>.81f,2=>.68f,_=>.13f};
                    int i=v.Count;
                    Point(centre+size*(side*radius*(.83f+.32f*R())+radial*(height+.35f*R())),
                        ring==0?side:radial+side*(ring==1?.6f:-.32f),ring switch {0=>.05f,1=>.48f+.46f*R(),2=>.23f,_=>0},2);
                    if(ring==0)continue;
                    int next=j==sides-1?i-sides+1:i+1;
                    Tri(i-sides,next-sides,i);Tri(next-sides,next,i);
                }
            }
            mesh.SetVertices(v);mesh.SetNormals(n);mesh.SetUVs(0,uv);
            if(tangents.Count!=0) mesh.SetTangents(tangents);
            mesh.boneWeights=weights.ToArray();
            mesh.SetTriangles(indices,0,true);
        }
    }
}
