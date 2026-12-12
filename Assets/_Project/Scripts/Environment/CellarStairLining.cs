using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    internal sealed class CellarStairLining : MonoBehaviour
    {
        [SerializeField, Min(.001f)] float overlap=.018f;
        [SerializeField, Min(.1f)] float tileSize=1.2f;
        Mesh lining;

        void Start()
        {
            var ramp=GameObject.Find("Repaired Cellar Ramp");
            if (!ramp || ramp.scene!=gameObject.scene) return;
            var treads=new List<Bounds>();
            Material stone=null;
            foreach(Transform child in ramp.transform.parent)
            {
                if(child.name!="Cellar Stone Tread" || !child.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                treads.Add(renderer.bounds);
                stone=renderer.sharedMaterial;
            }
            if(treads.Count<2 || !stone) return;
            treads.Sort((a,b)=>a.center.z.CompareTo(b.center.z));
            var last=treads[^1];
            var floor=GameObject.Find("Cellar Flagstone Floor");
            if(!floor || !floor.TryGetComponent<Renderer>(out var floorRenderer)) return;
            var landing=floorRenderer.bounds;
            var vertices=new List<Vector3>();
            var indices=new List<int>();
            var uv=new List<Vector2>();
            void Stone(float left,float right,float bottom,float top,float z)
            {
                int start=vertices.Count;
                vertices.Add(new(left,bottom,z));
                vertices.Add(new(right,bottom,z));
                vertices.Add(new(right,top,z));
                vertices.Add(new(left,top,z));
                for(int i=start;i<start+4;i++)
                    uv.Add(new Vector2(vertices[i].x,vertices[i].y)/tileSize);
                indices.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            for(int i=0;i<treads.Count;i++)
            {
                var tread=treads[i];
                float rise=i>0?treads[i-1].max.y-tread.max.y:tread.max.y-treads[1].max.y;
                Stone(tread.min.x-overlap,tread.max.x+overlap,tread.min.y-overlap,
                    tread.max.y+rise-overlap,tread.min.z);
            }
            float sill=landing.max.y-overlap;
            float crown=treads[0].max.y;
            float face=last.max.z-overlap;
            Stone(landing.min.x-overlap,last.min.x+overlap,sill,crown,face);
            Stone(last.max.x-overlap,landing.max.x+overlap,sill,crown,face);
            lining=new Mesh { name="Cellar stair returns and risers" };
            lining.SetVertices(vertices);
            lining.SetUVs(0,uv);
            lining.SetTriangles(indices,0);
            lining.RecalculateNormals();
            lining.RecalculateTangents();
            lining.UploadMeshData(true);
            var surface=new GameObject(lining.name);
            surface.transform.SetParent(transform,true);
            surface.layer=ramp.layer;
            surface.AddComponent<MeshFilter>().sharedMesh=lining;
            surface.AddComponent<MeshRenderer>().sharedMaterial=stone;
        }

        void OnDestroy(){ if(lining) Destroy(lining); }
    }
}
