using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace TheLightHouse.Editor
{
    // Fit the Sculta solids to the original triangles. Existing vertex indices and bind poses stay intact.
    internal sealed partial class FaceSurface
    {
        readonly Mesh mesh;
        readonly Matrix4x4 fromRest;
        readonly Vector3[] rest;
        readonly List<Vector3> points, normals;
        readonly List<Vector4> tangents;
        readonly List<BoneWeight> weights;
        readonly List<Vector2> uv;
        readonly List<int> indices;
        readonly List<int> front=new();
        readonly Dictionary<string,List<Vector3>> shapes=new();
        Vector2 mouth,left,right;
        float slope;

        internal FaceSurface(Mesh mesh,Matrix4x4 toRest)
        {
            this.mesh=mesh;
            fromRest=toRest.inverse;
            points=new(mesh.vertices);
            normals=new(mesh.normals);
            tangents=new(mesh.tangents);
            weights=new(mesh.boneWeights);
            uv=new(mesh.uv);
            indices=new(mesh.triangles);
            rest=Array.ConvertAll(mesh.vertices,toRest.MultiplyPoint3x4);
            for(int i=0;i<indices.Count;i+=3)
            {
                var a=rest[indices[i]];
                if(a.y>1470 && a.z>10 && Mathf.Abs(a.x)<160) front.Add(i);
            }
        }

        float Depth(float x,float y,out int nearest)
        {
            float z=float.NegativeInfinity;
            nearest=-1;
            foreach(int i in front)
            {
                var a=rest[indices[i]];
                var u=rest[indices[i+1]]-a;
                var v=rest[indices[i+2]]-a;
                float det=u.x*v.y-u.y*v.x;
                if(Mathf.Abs(det)<.001f) continue;
                float b=((x-a.x)*v.y-(y-a.y)*v.x)/det;
                float c=((y-a.y)*u.x-(x-a.x)*u.y)/det;
                if(b<0 || c<0 || b+c>1) continue;
                float hit=a.z+b*u.z+c*v.z;
                if(hit<=z) continue;
                z=hit;
                nearest=indices[i+(1-b-c>Mathf.Max(b,c) ? 0 : b>c ? 1 : 2)];
            }
            return z;
        }

        static float Fade(float from,float to,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,x));
        static float LipCurve(float x) => -.006f*x*x;
        void Add(string shape,Vector3 offset) => shapes[shape].Add(fromRest.MultiplyVector(offset));

        internal void Fit(Vector2 left,Vector2 right,Vector2 mouth,float slope,Vector2 skinUV,Vector2 darkUV,string lid,string aperture)
        {
            this.left=left; this.right=right; this.mouth=mouth; this.slope=slope;
            float lips=Depth(mouth.x,mouth.y,out _);
            float eye=Depth(left.x,left.y,out _);
            if(lips<50 || eye<40 || weights.Count!=rest.Length || normals.Count!=rest.Length || uv.Count!=rest.Length)
            {
                Debug.LogError($"Unsupported face rest pose {mesh.name}: {lips} {eye} {weights.Count}");
                return;
            }
            foreach(string name in FacialChannels.Names) shapes.Add(name,new());
            foreach(var v in rest)
            {
                float x=v.x-mouth.x;
                float y=v.y-mouth.y-x*slope-LipCurve(x);
                float face=Fade(lips-52,lips-16,v.z)*Fade(62,25,Mathf.Abs(x));
                float chin=face*Fade(5,-6,y)*Fade(-100,-48,y);
                float lip=face*Fade(40,16,Mathf.Abs(x))*Fade(24,5,Mathf.Abs(y));
                Add("SpeechOpen",new(0,1.1f*lip-14*chin,-2.5f*chin));
                Add("SpeechRound",new(-x*.28f*lip,0,4.7f*lip));
                Add("LipWide",new(x*.19f*lip,1.8f*lip,0));
                Add("LipPress",new(0,-y*.32f*lip,-1.3f*lip));
                Add("LipBite",new(0,2.1f*chin*lip,-3.2f*chin*lip));
                var center=v.x<(left.x+right.x)/2 ? left : right;
                float dx=v.x-center.x,dy=v.y-center.y-slope*dx;
                float orbital=Fade(31,13,Mathf.Abs(dx))*Fade(eye-30,eye-8,v.z)*Fade(eye+38,eye+19,v.z);
                Add("BrowLift",new(0,3.2f*orbital*Fade(0,10,dy)*Fade(30,17,dy),0));
                float blink=orbital*Fade(16,5,Mathf.Abs(dy));
                Vector3 close=new(0,-dy*.54f*blink,.4f*blink);
                Add("BlinkL",center==left ? close : Vector3.zero);
                Add("BlinkR",center==right ? close : Vector3.zero);
            }
            foreach(var offsets in shapes.Values)
                while(offsets.Count<rest.Length) offsets.Add(Vector3.zero);
            Append(lid,left,skinUV,"BlinkL");
            Append(lid,right,skinUV,"BlinkR");
            Append(aperture,mouth,darkUV,"SpeechOpen");
            FitDetails(Path.GetDirectoryName(lid));
            var old=new List<(string name,float weight,Vector3[] p,Vector3[] n,Vector3[] t)>();
            for(int i=0;i<mesh.blendShapeCount;i++)
                for(int j=0;j<mesh.GetBlendShapeFrameCount(i);j++)
                {
                    var p=new Vector3[rest.Length]; var n=new Vector3[rest.Length]; var t=new Vector3[rest.Length];
                    mesh.GetBlendShapeFrameVertices(i,j,p,n,t);
                    Array.Resize(ref p,points.Count); Array.Resize(ref n,points.Count); Array.Resize(ref t,points.Count);
                    old.Add((mesh.GetBlendShapeName(i),mesh.GetBlendShapeFrameWeight(i,j),p,n,t));
                }
            mesh.ClearBlendShapes();
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            if(tangents.Count==points.Count) mesh.SetTangents(tangents);
            mesh.boneWeights=weights.ToArray();
            mesh.SetTriangles(indices,0,false);
            foreach(var f in old) mesh.AddBlendShapeFrame(f.name,f.weight,f.p,f.n,f.t);
            foreach(var pair in shapes) mesh.AddBlendShapeFrame(pair.Key,100,pair.Value.ToArray(),null,null);
            Debug.Log($"FACE RIG {mesh.name} vertices={points.Count} shapes={mesh.blendShapeCount} bones={mesh.bindposes.Length}");
        }

        void ReadSolid(string file,Action<Vector3> appendVertex)
        {
            int start=points.Count;
            foreach(string line in File.ReadLines(file))
            {
                var tokens=line.Split(' ',StringSplitOptions.RemoveEmptyEntries);
                float F(int i)=>float.Parse(tokens[i],CultureInfo.InvariantCulture);
                int Index(int i)=>start+int.Parse(tokens[i],CultureInfo.InvariantCulture)-1;
                if(line.StartsWith("f "))
                {
                    for(int j=3;j<tokens.Length;j++) { indices.Add(Index(1)); indices.Add(Index(j-1)); indices.Add(Index(j)); }
                    continue;
                }
                if(!line.StartsWith("v ")) continue;
                appendVertex(new(F(1),F(2),F(3)));
            }
        }

        void Append(string file,Vector2 center,Vector2 sample,string drive)
        {
            bool lid=drive!="SpeechOpen";
            ReadSolid(file,v=>
            {
                float dx=v.x,dy=v.y,dz=v.z;
                float x=center.x+dx;
                float edge=center.y+slope*dx+(lid ? 0 : LipCurve(dx));
                float y=edge+(lid ? 6 : 0);
                float z=Depth(x,y,out int k);
                if(k<0) throw new InvalidDataException("Cannot fit "+drive+" on "+mesh.name);
                Vector3 closed=new(x,y+dy*.03f,z-1.1f);
                float targetY=edge+dy-(lid ? 0 : 5.6f);
                float targetZ=Depth(x,lid ? targetY : edge,out _);
                Vector3 active=new(x,targetY,targetZ+dz+(lid ? .75f : .3f));
                points.Add(fromRest.MultiplyPoint3x4(closed));
                uv.Add(sample+new Vector2(dx,dy)*.0000625f);
                normals.Add(normals[k]);
                weights.Add(weights[k]);
                if(tangents.Count>0) tangents.Add(tangents[k]);
                foreach(var shape in shapes)
                {
                    Vector3 offset=shape.Key==drive ? active-closed : Vector3.zero;
                    if(!lid && shape.Key=="Interior") offset=new(0,0,2.05f);
                    if(!lid && shape.Key=="SpeechOpen") offset.z-=1.4f;
                    if(!lid && shape.Key=="SpeechRound") offset=new(-dx*.39f,0,4.7f);
                    if(!lid && shape.Key=="LipWide") offset=new(dx*.18f,1.8f,0);
                    Add(shape.Key,offset);
                }
            });
        }
    }
}
