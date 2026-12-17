using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class TidalShingle
    {
        internal static Mesh Bake(MeshCollider terrain, IslandArrivalSettings settings)
        {
            var scree = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Art/FinalEnvironment/Baked/Shared/Cove Scree.asset");
            var v = new List<Vector3>(scree.vertices);
            var uv = new List<Vector2>(scree.uv);
            var t = new List<int>(scree.triangles);
            var normals = new List<Vector3>(scree.normals);
            var rng = new System.Random(501);
            float Roll(float a,float b) => Mathf.Lerp(a,b,(float)rng.NextDouble());
            bool Bed(float x,float z,out Vector3 p)
            {
                bool found = terrain.Raycast(new Ray(new(x,10,z), Vector3.down), out var hit, 20);
                p = hit.point;
                return found;
            }

            void Stone(Vector3 p, float width)
            {
                float yaw = Roll(0, Mathf.PI*2), aspect = Roll(.48f,.91f), h = Roll(.24f,.54f)*width;
                Vector3 along = new(Mathf.Cos(yaw),0,Mathf.Sin(yaw));
                Vector3 across = Vector3.Cross(Vector3.up, along);
                int start = v.Count;
                Vector2 offset = new(Roll(0,1),Roll(0,1));
                void Add(Vector3 d, float y, Vector3 normal)
                {
                    v.Add(p + d + Vector3.up*y);
                    uv.Add(offset + new Vector2(d.x,d.z)*.56f + Vector2.up*(y*.34f));
                    normals.Add(normal.normalized);
                }
                const int sides = 6;
                for (int j=0;j<sides;j++)
                {
                    float a = j * (2*Mathf.PI/sides);
                    var d = (along*Mathf.Cos(a) + across*(Mathf.Sin(a)*aspect)) * (width*Roll(.39f,.58f));
                    Add(d, -h*.63f, d.normalized);
                    Add(d*Roll(.51f,.91f), h*Roll(.23f,.60f), d.normalized + Vector3.up*.91f);
                    int k = start + j*2, next = start + (j+1)%sides*2;
                    t.AddRange(new[] {k,next,next+1,k,next+1,k+1,k+1,next+1,start+2*sides});
                }
                Add(along*(.08f*width),h*.72f,Vector3.up);
            }

            // Follow the actual contour, skipping the navigable berth and the deck.
            for (float x = -20.5f; x < -5.2f; x += Roll(.38f,1.19f)/settings.shingleDensity)
            {
                for (float z = -30; z < -20; z += .16f)
                {
                    if (!Bed(x,z,out var p) || p.y < settings.seaLevel-.05f) continue;
                    if (x < -9 && rng.NextDouble() < .58) Stone(p,Roll(.64f,1.68f));
                    int count = rng.Next(6,15);
                    for (int j=0;j<count;j++)
                    {
                        if (!Bed(x+Roll(-.87f,.87f),z+Roll(-.59f,1.6f),out var b) ||
                            b.y > settings.seaLevel+.39f || b.y < settings.seaLevel-.24f || b.x > -5 && b.z < -26) continue;
                        Stone(b,.065f + Mathf.Pow(Roll(0,1),2)*.44f);
                    }
                    break;
                }
            }
            // Loose gravel and packing stones sit outside the playable ramp.
            for (int j=0;j<46;j++)
            {
                float z = Roll(-26.12f,-23.52f);
                float x = Mathf.Lerp(-3.2f,-1.85f,Mathf.InverseLerp(-26.12f,-23.8f,z)) - Roll(.86f,1.42f);
                if (Bed(x,z,out var p)) Stone(p, Roll(.12f,.55f));
            }
            var mesh = new Mesh();
            mesh.SetVertices(v);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            mesh.SetTriangles(t,0);
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
