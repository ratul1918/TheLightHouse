using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    internal static class HarrowEnamel
    {
        // Build in metres about the original cabinet centre. The latch faces world -Z.
        internal static Mesh Cabinet()
        {
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var enamel = new List<int>();
            var iron = new List<int>();
            var axes = new[] { Vector3.right, Vector3.up, Vector3.forward };

            void Shell(Vector3 centre, Vector3 size, float radius, List<int> surface)
            {
                var extent = .5f * size;
                var core = extent - Vector3.one * radius;
                const int edge = 5;
                float Sample(int n, int axis) => n <= 2 ? -extent[axis] + n * radius * .5f :
                    extent[axis] - (edge - n) * radius * .5f;
                for (int a = 0; a < 3; ++a)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (a+1)%3, v = (a+2)%3;
                    for (int y = 0; y <= edge; ++y)
                    for (int x = 0; x <= edge; ++x)
                    {
                        Vector3 p = axes[a] * (sign * extent[a]) +
                            axes[u] * (sign * Sample(x,u)) + axes[v] * Sample(y,v);
                        Vector3 q = Vector3.Min(core, Vector3.Max(-core, p));
                        var normal = (p-q).normalized;
                        int i = positions.Count;
                        positions.Add(centre + q + normal * radius);
                        normals.Add(normal);
                        uv.Add(new Vector2(Sample(x,u), Sample(y,v)));
                        if (x == 0 || y == 0) continue;
                        int j = i-edge-1;
                        surface.Add(j-1); surface.Add(j); surface.Add(i);
                        surface.Add(j-1); surface.Add(i); surface.Add(i-1);
                    }
                }
            }

            Shell(new(0,.055f,.052f),new(.85f,1.69f,.746f),.065f,enamel);
            Shell(new(0,.049f,-.33f),new(.806f,1.635f,.026f),.009f,iron);
            Shell(new(0,.05f,-.382f),new(.842f,1.67f,.086f),.04f,enamel);
            Shell(new(0,-.843f,0),new(.79f,.112f,.77f),.016f,iron);
            for (int i=0; i<3; ++i)
                Shell(new(0,-.872f+i*.032f,-.394f),new(.69f,.014f,.026f),.006f,enamel);
            for (int i=-1; i<=1; i+=2)
                Shell(new(.407f,.04f+i*.62f,-.336f),new(.043f,.105f,.054f),.012f,iron);
            var mesh = new Mesh { name="Porcelain cabinet and gasket" };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=2;
            mesh.SetTriangles(enamel,0);
            mesh.SetTriangles(iron,1);
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
