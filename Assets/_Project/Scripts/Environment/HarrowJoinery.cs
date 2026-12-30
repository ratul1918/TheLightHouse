using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>Small meshes that replace primitive cubes and cylinders in the furnished rooms.</summary>
    internal static class HarrowJoinery
    {
        sealed class Builder
        {
            readonly List<Vector3> points = new();
            readonly List<Vector3> normals = new();
            readonly List<Vector2> uv = new();
            readonly List<int>[] parts;
            internal Builder(int count)
            {
                parts = new List<int>[count];
                for (int i = 0; i < count; i++) parts[i] = new();
            }

            // Counter-clockwise when looking against the normal is handled here, so callers only give corners.
            internal void Quad(int part, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Rect map, bool turned = false)
            {
                int k = points.Count;
                points.AddRange(new[] { a, b, c, d });
                for (int i = 0; i < 4; i++) normals.Add(normal);
                Vector2 p = map.min, q = new(map.xMax, map.yMin), r = map.max, s = new(map.xMin, map.yMax);
                uv.AddRange(turned ? new[] { p, s, r, q } : new[] { p, q, r, s });
                bool front = Vector3.Dot(Vector3.Cross(b - a, c - a), normal) > 0;
                parts[part].AddRange(front ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }

            // Grain follows the longest edge of each face.
            internal void Box(int part, Vector3 centre, Vector3 size, float row, float along)
            {
                for (int axis = 0; axis < 3; axis++)
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    if (size[u] < size[v]) (u, v) = (v, u);
                    Vector3 n = Vector3.zero, du = Vector3.zero, dv = Vector3.zero;
                    n[axis] = sign;
                    du[u] = size[u] * .5f;
                    dv[v] = size[v] * .5f;
                    var o = centre + n * (size[axis] * .5f);
                    Quad(part, o - du - dv, o + du - dv, o + du + dv, o - du + dv, n,
                        new Rect(along, row, size[u] * .5f, Mathf.Min(.07f, size[v] * .5f)));
                }
            }

            internal void Lathe(int part, Vector2[] profile, int sides, bool smooth = false)
            {
                for (int p = 1; p < profile.Length; p++)
                {
                    Vector2 a = profile[p - 1], b = profile[p];
                    var edge = (b - a).normalized;
                    for (int i = 0; i < sides; i++)
                    {
                        float t0 = i / (float)sides, t1 = (i + 1f) / sides;
                        Vector3 At(float t, Vector2 q) => new(Mathf.Cos(t * Mathf.PI * 2) * q.x, q.y, Mathf.Sin(t * Mathf.PI * 2) * q.x);
                        Vector3 Out(float t) => new Vector3(Mathf.Cos(t * Mathf.PI * 2) * edge.y, -edge.x, Mathf.Sin(t * Mathf.PI * 2) * edge.y).normalized;
                        int k = points.Count;
                        Quad(part, At(t0, a), At(t1, a), At(t1, b), At(t0, b), Out((t0 + t1) * .5f), new Rect(t0, 0, t1 - t0, 1));
                        normals[k] = normals[k + 3] = Out(t0);
                        normals[k + 1] = normals[k + 2] = Out(t1);
                    }
                }
            }

            internal Mesh Finish(string name, Vector3 divide)
            {
                for (int i = 0; i < points.Count; i++)
                {
                    var p = points[i];
                    points[i] = new(p.x / divide.x, p.y / divide.y, p.z / divide.z);
                    normals[i] = Vector3.Scale(normals[i], divide).normalized;
                }
                var mesh = new Mesh { name = name, subMeshCount = parts.Length };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uv);
                for (int i = 0; i < parts.Length; i++) mesh.SetTriangles(parts[i], i);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        static readonly Mesh[] soles = new Mesh[2];

        /// <summary>A bare sole and heel in the unit square of a quad, toes along +Y.</summary>
        internal static Mesh Sole(bool right)
        {
            int index = right ? 1 : 0;
            if (soles[index]) return soles[index];
            var points = new List<Vector3>();
            var map = new List<Vector2>();
            var faces = new List<int>();
            void Pad(float x, float y, float w, float h, int sides)
            {
                int start = points.Count;
                for (int i = 0; i <= sides; i++)
                {
                    float a = (i - 1) * Mathf.PI * 2 / sides;
                    var p = i == 0 ? new Vector3(x, y) : new Vector3(x + Mathf.Cos(a) * w, y + Mathf.Sin(a) * h);
                    if (!right) p.x = -p.x;
                    points.Add(p);
                    map.Add(new Vector2(p.x + .5f, p.y + .5f));
                }
                for (int i = 1; i <= sides; i++)
                {
                    int a = start + i, b = start + i % sides + 1;
                    faces.AddRange(right ? new[] { start, b, a } : new[] { start, a, b });
                }
            }
            Pad(-.02f, -.33f, .27f, .16f, 14);
            Pad(.14f, -.08f, .17f, .2f, 12);
            Pad(.02f, .16f, .36f, .17f, 16);
            float[] across = { -.26f, -.07f, .09f, .22f, .33f }, up = { .41f, .41f, .38f, .34f, .28f }, size = { .11f, .075f, .07f, .062f, .055f };
            for (int i = 0; i < across.Length; i++) Pad(across[i], up[i], size[i], size[i] * .62f, 9);
            var mesh = new Mesh { name = "Wet sole", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(points);
            mesh.SetUVs(0, map);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return soles[index] = mesh;
        }

        /// <summary>Upright boards with open joints and two ledges. Fits exactly over the cube it replaces.</summary>
        internal static Mesh PlankDoor(Vector3 scale)
        {
            scale = new(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
            bool wideX = scale.x >= scale.z;
            float width = wideX ? scale.x : scale.z, deep = wideX ? scale.z : scale.x;
            var b = new Builder(1);
            Vector3 Turn(float across, float up, float through) => wideX ? new(across, up, through) : new(through, up, across);
            int boards = Mathf.Max(4, Mathf.RoundToInt(width / .17f));
            float pitch = width / boards;
            b.Box(0, Vector3.zero, Turn(width - .01f, scale.y - .01f, deep * .45f), .02f, .4f);
            for (int i = 0; i < boards; i++)
            {
                float warp = ((i * 37) % 5 - 2) * .0012f;
                b.Box(0, Turn(-width * .5f + pitch * (i + .5f), 0, warp), Turn(pitch - .007f, scale.y, deep * .9f),
                    ((i * 5 + 2) % 12) / 12f + .006f, (i * 7 % 11) * .09f);
            }
            for (int side = -1; side <= 1; side += 2)
            for (int i = -1; i <= 1; i += 2)
                b.Box(0, Turn(0, scale.y * .36f * i, side * (deep * .5f + .004f)), Turn(width * .92f, .13f, .022f), (i + 2) / 12f, .3f);
            return b.Finish("Ledged plank door", scale);
        }

        /// <summary>Two posts and a lintel around an opening. Origin at the foot of its centre.</summary>
        internal static Mesh Gateway(float width, float height)
        {
            var b = new Builder(1);
            for (int side = -1; side <= 1; side += 2)
                b.Box(0, new(side * (width * .5f + .11f), height * .5f, 0), new(.18f, height + .1f, .22f), .2f, side * .3f);
            b.Box(0, new(0, height + .14f, 0), new(width + .7f, .2f, .26f), .45f, .1f);
            return b.Finish("Yard gateway", Vector3.one);
        }

        /// <summary>Upper half of a unit cube, for a chest whose hidden half would hang through the ceiling below.</summary>
        internal static Mesh UpperHalf()
        {
            var b = new Builder(1);
            b.Box(0, new(0, .25f, 0), new(1, .5f, 1), 0, 0);
            return b.Finish("Bed chest", Vector3.one);
        }

        /// <summary>Unit-high provisions tin. Part 0 is metal, part 1 is the paper label.</summary>
        internal static Mesh Tin()
        {
            var b = new Builder(2);
            b.Lathe(0, new Vector2[] { new(0, -.485f), new(.45f, -.485f), new(.5f, -.5f), new(.52f, -.48f), new(.52f, -.45f), new(.485f, -.43f), new(.485f, -.36f) }, 24);
            b.Lathe(1, new Vector2[] { new(.492f, -.36f), new(.492f, .32f) }, 24);
            b.Lathe(0, new Vector2[] { new(.485f, .32f), new(.485f, .43f), new(.52f, .45f), new(.52f, .48f), new(.5f, .5f), new(.45f, .485f), new(.44f, .465f), new(0, .465f) }, 24);
            return b.Finish("Provisions tin", Vector3.one);
        }

        /// <summary>Bound volume: cover boards, rounded spine bands and a recessed page block. Spine faces -Z.</summary>
        internal static Mesh Book()
        {
            var b = new Builder(2);
            b.Box(0, new(-.45f, 0, 0), new(.1f, 1, 1), .1f, 0);
            b.Box(0, new(.45f, 0, 0), new(.1f, 1, 1), .3f, 0);
            b.Box(0, new(0, 0, -.46f), new(1, 1, .1f), .5f, 0);
            for (int i = -2; i <= 2; i++) b.Box(0, new(0, i * .19f, -.515f), new(.92f, .022f, .03f), .5f, 0);
            b.Box(1, new(0, 0, .01f), new(.8f, .955f, .9f), .2f, 0);
            return b.Finish("Bound volume", Vector3.one);
        }

        /// <summary>Station clock, one metre across. Faces -Y with twelve at -Z, as the wall cylinder it replaces is turned.</summary>
        internal static Mesh Clock()
        {
            var b = new Builder(2);
            b.Lathe(0, new Vector2[] { new(.46f, .3f), new(0, .3f) }, 40);
            b.Lathe(1, new Vector2[] { new(.46f, .3f), new(.47f, .8f), new(.5f, .8f), new(.5f, -1) }, 40);
            void Bar(float hours, float from, float to, float half, float lift)
            {
                float a = hours / 12 * Mathf.PI * 2;
                var along = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var across = new Vector3(along.z, 0, -along.x) * half;
                var up = Vector3.up * lift;
                b.Quad(1, along * from - across + up, along * from + across + up, along * to + across * .6f + up,
                    along * to - across * .6f + up, Vector3.up, new Rect(0, 0, .1f, .1f));
            }
            for (int i = 0; i < 60; i++)
                if (i % 5 == 0) Bar(i / 5f, .34f, .43f, i % 15 == 0 ? .016f : .009f, .36f);
                else Bar(i / 5f, .41f, .43f, .003f, .36f);
            // Stopped at 3:17, matching no live clock in the story.
            Bar(3.28f, -.06f, .23f, .017f, .46f);
            Bar(17 / 5f, -.08f, .37f, .011f, .56f);
            return b.Finish("Station clock", new(1, -1, -1));
        }
    }
}
