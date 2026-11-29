using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEngine;
namespace TheLightHouse.Editor
{
    public static class ArchitectureMeshBuilder
    {
        public static Mesh Strip(string name, float inner, float outer, float start, float end, float y0, float y1, float thickness, int count)
        {
            var v = new List<Vector3>(); var t = new List<int>(); var uv = new List<Vector2>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int k = v.Count;
                v.AddRange(new[] { a, b, c, d });
                uv.AddRange(new[] { ua, ub, uc, ud });
                t.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }

            Vector2 Flat(Vector3 p) => new(p.x, p.z);
            Vector2 Side(float radius, float angle, float height) => new(radius * (angle - start) * Mathf.Deg2Rad, height);
            Vector3 P(float r,float deg,float y) => new(Mathf.Sin(deg*Mathf.Deg2Rad)*r,y,Mathf.Cos(deg*Mathf.Deg2Rad)*r);
            bool closed = Mathf.Approximately(Mathf.Abs(end - start), 360f);
            for(int i=0;i<count;i++)
            {
                float a=Mathf.Lerp(start,end,(float)i/count), b=Mathf.Lerp(start,end,(float)(i+1)/count);
                float ya=Mathf.Lerp(y0,y1,(float)i/count), yb=Mathf.Lerp(y0,y1,(float)(i+1)/count);
                var ia=P(inner,a,ya); var oa=P(outer,a,ya); var ib=P(inner,b,yb); var ob=P(outer,b,yb);
                var down=Vector3.down*thickness;
                Quad(ia, ib, ob, oa, Flat(ia), Flat(ib), Flat(ob), Flat(oa));
                Quad(ia + down, oa + down, ob + down, ib + down, Flat(ia), Flat(oa), Flat(ob), Flat(ib));
                Quad(ia, ia + down, ib + down, ib, Side(inner, a, ya), Side(inner, a, ya - thickness),
                    Side(inner, b, yb - thickness), Side(inner, b, yb));
                Quad(oa, ob, ob + down, oa + down, Side(outer, a, ya), Side(outer, b, yb),
                    Side(outer, b, yb - thickness), Side(outer, a, ya - thickness));
                if (!closed && i == 0) Quad(ia, oa, oa + down, ia + down, new(0, ya), new(outer - inner, ya),
                    new(outer - inner, ya - thickness), new(0, ya - thickness));
                if (!closed && i == count - 1) Quad(ib, ib + down, ob + down, ob, new(0, yb), new(0, yb - thickness),
                    new(outer - inner, yb - thickness), new(outer - inner, yb));
            }
            var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return mesh;
        }
        internal static bool IsBoxFace(Bounds wall, Vector3 min, Vector3 max)
        {
            const float epsilon = .003f;
            for (int axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(max[axis] - min[axis]) > epsilon) continue;
                if (Mathf.Min(Mathf.Abs(min[axis] - wall.min[axis]), Mathf.Abs(min[axis] - wall.max[axis])) > epsilon) continue;
                int sideA = (axis + 1) % 3, sideB = (axis + 2) % 3;
                if (Mathf.Abs(min[sideA] - wall.min[sideA]) < epsilon && Mathf.Abs(max[sideA] - wall.max[sideA]) < epsilon &&
                    Mathf.Abs(min[sideB] - wall.min[sideB]) < epsilon && Mathf.Abs(max[sideB] - wall.max[sideB]) < epsilon)
                    return true;
            }
            return false;
        }

        internal static bool UpdateBatchedBox(Transform group, string partName, Bounds original, Bounds? target) =>
            UpdateBatchedBoxes(group, partName, new[] { original }, target);

        internal static bool RemoveBatchedBoxes(Transform group, string partName, Bounds[] originals) =>
            UpdateBatchedBoxes(group, partName, originals, null);

        private static bool UpdateBatchedBoxes(Transform group, string partName, Bounds[] originals, Bounds? target)
        {
            foreach (var filter in group.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable || mesh.subMeshCount != 1) continue;
                var localVertices = mesh.vertices;
                var worldVertices = localVertices.Select(filter.transform.TransformPoint).ToArray();
                var triangles = mesh.triangles;
                var moved = new HashSet<int>();
                var remaining = new List<int>(triangles.Length);
                var boxFaceCounts = new int[originals.Length];
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = worldVertices[triangles[i]];
                    Vector3 b = worldVertices[triangles[i + 1]];
                    Vector3 c = worldVertices[triangles[i + 2]];
                    Vector3 min = Vector3.Min(a, Vector3.Min(b, c));
                    Vector3 max = Vector3.Max(a, Vector3.Max(b, c));
                    int box = System.Array.FindIndex(originals, bounds => IsBoxFace(bounds, min, max));
                    if (box >= 0)
                    {
                        boxFaceCounts[box]++;
                        moved.Add(triangles[i]);
                        moved.Add(triangles[i + 1]);
                        moved.Add(triangles[i + 2]);
                    }
                    else
                    {
                        remaining.Add(triangles[i]);
                        remaining.Add(triangles[i + 1]);
                        remaining.Add(triangles[i + 2]);
                    }
                }
                if (boxFaceCounts.Any(count => count != 12)) continue;

                var rebuilt = Object.Instantiate(mesh);
                if (target is Bounds destination)
                {
                    Bounds original = originals[0];
                    foreach (int i in moved)
                    {
                        Vector3 point = worldVertices[i];
                        for (int axis = 0; axis < 3; axis++)
                            point[axis] = Mathf.Lerp(destination.min[axis], destination.max[axis],
                                Mathf.InverseLerp(original.min[axis], original.max[axis], point[axis]));
                        localVertices[i] = filter.transform.InverseTransformPoint(point);
                    }
                    rebuilt.vertices = localVertices;
                }
                else
                {
                    rebuilt.SetTriangles(remaining, 0);
                }
                rebuilt.RecalculateBounds();
                string folder = $"Assets/_Project/Art/ArchitectureRepair/{SceneManager.GetActiveScene().name}";
                Directory.CreateDirectory(folder);
                filter.sharedMesh = Persist(rebuilt, $"{folder}/{partName}.asset");
                return true;
            }
            return false;
        }

        public static Mesh Persist(Mesh mesh,string path)
        {
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
    }
}
