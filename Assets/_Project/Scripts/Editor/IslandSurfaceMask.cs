using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class IslandSurfaceMask
    {
        internal const float Coverage = 100f;
        const int Size = 512;

        internal static void Bake(string path)
        {
            var pixels = new Color32[Size * Size];
            void Stamp(Vector3 position, int channel, float inner, float outer)
            {
                Vector2 center = new(position.x, position.z);
                center = center * (Size / Coverage) + Vector2.one * ((Size - 1) * .5f);
                int r = Mathf.CeilToInt(outer * Size / Coverage);
                for (int y = Mathf.Max(0, (int)center.y - r); y <= Mathf.Min(Size - 1, (int)center.y + r); y++)
                for (int x = Mathf.Max(0, (int)center.x - r); x <= Mathf.Min(Size - 1, (int)center.x + r); x++)
                {
                    float distance = Vector2.Distance(center, new Vector2(x,y)) * Coverage / Size;
                    int index = y * Size + x;
                    byte weight = (byte)(255 * Mathf.InverseLerp(outer, inner, distance));
                    if (weight > pixels[index][channel]) pixels[index][channel] = weight;
                }
            }

            foreach (var name in new[] { "Harrow Rock Headland Trail", "Coastal Road Track" })
            {
                var pathMesh = GameObject.Find(name).GetComponent<MeshFilter>();
                // Exclude the sloped visual skirt added to the cart road.
                var vertices = pathMesh.TryGetComponent<MeshCollider>(out var route)
                    ? route.sharedMesh.vertices : pathMesh.sharedMesh.vertices;
                // Both strip builders emit five vertices across each section, with the crown at index two.
                for (int i = 2; i < vertices.Length; i += 5)
                    Stamp(pathMesh.transform.TransformPoint(vertices[i]), 0, .57f, 2.05f);
            }
            foreach (Transform tree in GameObject.Find("Harrow Rock Headlands").transform)
                if (tree.name == "Wind-bent coastal pine") Stamp(tree.position, 1, 2f, 8f);
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>().Where(r =>
                         r.name is "Courtyard" or "Boat Shed Foundation" || r.name.StartsWith("Cottage Ground Foundation")))
            {
                var bounds = renderer.bounds;
                for (float x = bounds.min.x; x <= bounds.max.x; x++)
                for (float z = bounds.min.z; z <= bounds.max.z; z++)
                    Stamp(new(x,0,z), 2, 1.4f, 5f);
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGB24, false, true);
            texture.SetPixels32(pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }
    }
}
