using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse.Editor
{
    public static class TidalShelfBake
    {
        // Blend into the existing ridge, leaving the courtyard and cliff trail intact.
        internal static void Grade(Mesh mesh)
        {
            var verts = new System.Collections.Generic.List<Vector3>(mesh.vertices);
            var uv = new System.Collections.Generic.List<Vector2>(mesh.uv);
            var indices = new System.Collections.Generic.List<int>();
            int Mid(int a,int b)
            {
                verts.Add((verts[a]+verts[b])*.5f);
                uv.Add((uv[a]+uv[b])*.5f);
                return verts.Count-1;
            }
            void Face(int a,int b,int c,int depth)
            {
                var low=Vector3.Min(verts[a],Vector3.Min(verts[b],verts[c]));
                var high=Vector3.Max(verts[a],Vector3.Max(verts[b],verts[c]));
                if(depth>0 && high.x>=12 && high.z>=-16 && low.z<=14)
                {
                    int ab=Mid(a,b),bc=Mid(b,c),ca=Mid(c,a);
                    Face(a,ab,ca,depth-1); Face(ab,b,bc,depth-1);
                    Face(ca,bc,c,depth-1); Face(ab,bc,ca,depth-1);
                    return;
                }
                indices.Add(a);indices.Add(b);indices.Add(c);
            }
            var triangles=mesh.triangles;
            for(int i=0;i<triangles.Length;i+=3) Face(triangles[i],triangles[i+1],triangles[i+2],2);
            for(int i=0;i<verts.Count;i++)
            {
                var v=verts[i];
                if(v.x<=13 || v.z<=-15 || v.z>=13 || v.y < -1.4f) continue;
                float inlet=Mathf.SmoothStep(0,1,Mathf.InverseLerp(23,34,v.x));
                float axis=-2.1f-inlet*3.4f+Mathf.Sin(v.x*.59f)*.64f;
                float width=Mathf.Lerp(6.1f,1.9f,inlet)+.42f*Mathf.Sin(v.x*1.09f);
                float edge=Mathf.Abs(v.z-axis)-width;
                float bank=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1.2f,5.7f,edge));
                float blend=Mathf.InverseLerp(13,15,v.x)*Mathf.InverseLerp(-15,-12,v.z)*Mathf.InverseLerp(13,9,v.z);
                float ripple=.048f*Mathf.Sin(v.z*1.32f+v.x*.7f)+.026f*Mathf.Cos(v.z*.8f-v.x*1.9f);
                float bottom=Mathf.Lerp(.04f,-1.035f,Mathf.InverseLerp(13,19,v.x))+ripple;
                // A stone sill separates the walkable basin from the outlying surf.
                bottom+=.64f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(29,33,v.x));
                v.y=Mathf.Lerp(v.y,Mathf.Min(v.y,bottom),blend*(1-bank));
                verts[i]=v;
            }
            mesh.SetVertices(verts);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        public static void RefreshGrid()
        {
            var settings=AssetDatabase.LoadAssetAtPath<IslandArrivalSettings>("Assets/_Project/Settings/IslandArrivalSettings.asset");
            var grid=CoastalWaterBake.Grid(settings);
            grid.name="Nearshore Grid";
            ArchitectureMeshBuilder.Persist(grid,ShorelineBake.Folder+"Nearshore Grid.asset");
            AssetDatabase.SaveAssets();
        }

        public static void Rebuild()
        {
            if (!Application.isBatchMode) throw new System.InvalidOperationException("Use an isolated batch editor.");
            for (int act=1; act<=5; act++)
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/Act{act}.unity");
                var ground = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
                var mesh = ground.sharedMesh;
                if (!mesh.name.EndsWith(" tidal shelf"))
                {
                    Grade(mesh);
                    mesh.name += " tidal shelf";
                    EditorUtility.SetDirty(mesh);
                }
                ground.sharedMesh = null;
                ground.sharedMesh = mesh;
                Physics.SyncTransforms();
                BakeActsData.BakeNavMeshSurfaces(act);
                if (act == 2)
                {
                    var settings = AssetDatabase.LoadAssetAtPath<IslandArrivalSettings>("Assets/_Project/Settings/IslandArrivalSettings.asset");
                    HarrowRockHeadlands.DrawFootpath(ground.transform,ground,HarrowRockHeadlands.SampleRoute(ground),settings.headlandTrailWidth);
                    RefreshGrid();
                    CoastalWaterBake.BakeMaterial(settings,Object.FindObjectsByType<MeshFilter>());
                }
                AssetDatabase.SaveAssets();
                Debug.Log($"SHELF Act {act} {AssetDatabase.GetAssetPath(mesh)}");
            }
        }
    }
}
