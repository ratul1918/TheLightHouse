using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class CoastalWaterBake
    {
        const int Size = 512;
        const string Ripples = "Assets/_Project/Art/Environment/Textures/Coastal/Capillary.png";

        internal static Mesh Grid(IslandArrivalSettings settings)
        {
            int n = settings.seaSegments;
            int inner = n / 2 - Mathf.Max(3, n / 8);
            float Coordinate(int index)
            {
                float cell = index - n * .5f;
                float k = Mathf.Abs(cell);
                float t = Mathf.InverseLerp(inner, n * .5f, k);
                float distance = k <= inner ? settings.nearSeaExtent * k / inner :
                    Mathf.Lerp(settings.nearSeaExtent, settings.seaSize * .5f, t * t);
                return Mathf.Sign(cell) * distance;
            }

            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int z = 0; z <= n; z++)
            for (int x = 0; x <= n; x++)
            {
                var point = new Vector3(Coordinate(x), settings.seaLevel, Coordinate(z));
                int k = vertices.Count;
                vertices.Add(point);
                if (x == n || z == n) continue;
                float cx = (point.x + Coordinate(x + 1)) * .5f;
                float cz = (point.z + Coordinate(z + 1)) * .5f;
                // Leave the cellar dry without removing cells that cross the west inlet.
                if (cx > -16f && cx < 14f && cz > -18f && cz < 16f) continue;
                indices.AddRange(new[] { k, k+n+1, k+1, k+1, k+n+1, k+n+2 });
            }
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            var bounds = mesh.bounds;
            bounds.Expand(Vector3.one * 2f);
            mesh.bounds = bounds;
            return mesh;
        }

        internal static void BakeMaterial(IslandArrivalSettings settings, IEnumerable<MeshFilter> geometry)
        {
            var bed = new byte[Size * Size];
            foreach (var filter in geometry)
            {
                if (filter.name is "Harrow Rock Island" or "Fractured tidal shelves" or "Eroded approach scree" or
                    "Dock Mooring Pile" or "Coastal Road Track" || CoastalRockMeshes.IsAnchor(filter.name))
                    Rasterize(filter, settings.seaLevel, bed);
            }

            string path = ShorelineBake.Folder + "Tidal Depth.asset";
            var field = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!field)
            {
                field = new Texture2D(Size, Size, TextureFormat.R8, false, true)
                    { name = "Tidal Depth", wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.CreateAsset(field, path);
            }
            field.SetPixelData(bed, 0);
            field.Apply(false);
            EditorUtility.SetDirty(field);
            BakeRipples();

            var sea = AssetDatabase.LoadAssetAtPath<Material>(ShorelineBake.Water);
            if (!sea)
            {
                sea = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Reference/Harrow Sea.mat"));
                AssetDatabase.CreateAsset(sea, ShorelineBake.Water);
            }
            sea.EnableKeyword("_COASTAL_SURF");
            sea.SetTexture("_Bed", field);
            sea.SetTexture("_Ripples", AssetDatabase.LoadAssetAtPath<Texture2D>(Ripples));
            sea.SetFloat("_BedSpan", IslandSurfaceMask.Coverage);
            sea.SetFloat("_WaveHeight", settings.waveHeight);
            sea.SetFloat("_MeanTide", settings.seaLevel);
            EditorUtility.SetDirty(sea);
        }

        // Keep the highest surface at each texel. This includes non-colliding shelves and pilings.
        static void Rasterize(MeshFilter filter, float sea, byte[] field)
        {
            var mesh = filter.sharedMesh;
            var v = mesh.vertices;
            var triangles = mesh.triangles;
            for (int i = 0; i < v.Length; i++)
            {
                var p = filter.transform.TransformPoint(v[i]);
                v[i] = new Vector3((p.x / IslandSurfaceMask.Coverage + .5f) * Size - .5f,
                    (p.z / IslandSurfaceMask.Coverage + .5f) * Size - .5f, p.y - sea);
            }
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var a = v[triangles[i]];
                var b = v[triangles[i+1]];
                var c = v[triangles[i+2]];
                var low = Vector3.Min(a, Vector3.Min(b,c));
                var high = Vector3.Max(a, Vector3.Max(b,c));
                Vector3 u = b - a, w = c - a;
                float det = u.x * w.y - w.x * u.y;
                if (Mathf.Abs(det) < .00001f) continue;
                for (int y = Mathf.Max(0, Mathf.CeilToInt(low.y)); y < Size && y <= high.y; y++)
                for (int x = Mathf.Max(0, Mathf.CeilToInt(low.x)); x < Size && x <= high.x; x++)
                {
                    float s = ((x - a.x) * w.y - (y - a.y) * w.x) / det;
                    float t = ((y - a.y) * u.x - (x - a.x) * u.y) / det;
                    if (s < -.0001f || t < -.0001f || s + t > 1.0001f) continue;
                    float h = a.z + s * u.z + t * w.z;
                    int index = y * Size + x;
                    field[index] = (byte)Mathf.Max(field[index], Mathf.RoundToInt(255 * Mathf.InverseLerp(-1.6f,.4f,h)));
                }
            }
        }

        static void BakeRipples()
        {
            const int side = 256;
            var texture = new Texture2D(side, side, TextureFormat.RGBA32, false, true);
            var pixels = new Color32[side * side];
            var heights = new float[side * side];
            var noise = new float[side * side];
            var random = new System.Random(958);
            for (int i = 0; i < noise.Length; i++) noise[i] = (float)random.NextDouble();
            float Tile(int x, int y, int n) => noise[(y & (n-1)) * side + (x & (n-1))];
            float Field(float u, float v, int n)
            {
                int x = Mathf.FloorToInt(u * n), y = Mathf.FloorToInt(v * n);
                float s = Mathf.SmoothStep(0,1,u*n-x), t = Mathf.SmoothStep(0,1,v*n-y);
                return Mathf.Lerp(Mathf.Lerp(Tile(x,y,n),Tile(x+1,y,n),s),
                    Mathf.Lerp(Tile(x,y+1,n),Tile(x+1,y+1,n),s),t);
            }
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float u = (float)x / side, v = (float)y / side;
                float patch = Field(u,v,8);
                v += patch * .057f;
                float h = Field(u,v,16)*.46f + Field(u,v,32)*.30f + Field(u,v,64)*.17f + Field(u,v,128)*.07f;
                int k = y*side + x;
                heights[k] = h;
                pixels[k] = new Color(0,0,Mathf.Clamp01(.5f + (h-.5f)*1.7f),patch);
            }
            float H(int x,int y) => heights[(y & (side-1))*side + (x & (side-1))];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                pixels[y*side+x].r = (byte)Mathf.Clamp(128 + (H(x-1,y)-H(x+1,y))*460, 0,255);
                pixels[y*side+x].g = (byte)Mathf.Clamp(128 + (H(x,y-1)-H(x,y+1))*460, 0,255);
            }
            texture.SetPixels32(pixels);
            File.WriteAllBytes(Ripples, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(Ripples);
        }
    }
}
