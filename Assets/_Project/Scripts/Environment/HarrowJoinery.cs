using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    /// <summary>Small meshes that replace primitive cubes and cylinders in the furnished rooms.</summary>
    internal static partial class HarrowJoinery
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

            /// <summary>Round the shading of the quad that starts at <paramref name="first"/>.</summary>
            internal void Face(int first, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                normals[first] = a;
                normals[first + 1] = b;
                normals[first + 2] = c;
                normals[first + 3] = d;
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

            /// <summary>A closed skin through rings of (centre, half width, half height). The ring lies across <paramref name="across"/> and up.</summary>
            internal void Loft(int part, Vector3[] centre, Vector2[] half, Vector3 across, bool flat, int sides = 24)
            {
                Vector3 At(int ring, int i)
                {
                    float a = i * Mathf.PI * 2 / sides, s = Mathf.Sin(a);
                    if (flat && s < 0) s = -Mathf.Pow(-s, .35f);
                    return centre[ring] + across * (Mathf.Cos(a) * half[ring].x) + Vector3.up * (s * half[ring].y);
                }
                Vector3 Out(int ring, int i)
                {
                    int p = Mathf.Max(0, ring - 1), n = Mathf.Min(centre.Length - 1, ring + 1);
                    var side = Vector3.Cross(At(n, i) - At(p, i), At(ring, i + 1) - At(ring, i - 1));
                    var from = At(ring, i) - centre[ring];
                    if (side.sqrMagnitude < 1e-14f) return from.normalized;
                    return (Vector3.Dot(side, from) < 0 ? -side : side).normalized;
                }
                for (int ring = 1; ring < centre.Length; ring++)
                for (int i = 0; i < sides; i++)
                {
                    int k = points.Count;
                    float v0 = (ring - 1f) / centre.Length, v1 = ring / (float)centre.Length;
                    var o = Out(ring - 1, i) + Out(ring, i + 1);
                    Quad(part, At(ring - 1, i), At(ring - 1, i + 1), At(ring, i + 1), At(ring, i), o, new Rect(i / (float)sides, v0, 1f / sides, v1 - v0));
                    normals[k] = Out(ring - 1, i);
                    normals[k + 1] = Out(ring - 1, i + 1);
                    normals[k + 2] = Out(ring, i + 1);
                    normals[k + 3] = Out(ring, i);
                }
            }

            /// <summary>Move and stretch what was added since <paramref name="first"/>.</summary>
            internal void Shift(int first, Vector3 to, Vector3 stretch)
            {
                for (int i = first; i < points.Count; i++)
                {
                    points[i] = Vector3.Scale(points[i], stretch) + to;
                    normals[i] = new Vector3(normals[i].x / stretch.x, normals[i].y / stretch.y, normals[i].z / stretch.z).normalized;
                }
            }
            internal int Mark => points.Count;

            /// <summary>Turn what was added since <paramref name="first"/> about the origin, then move it.</summary>
            internal void Turn(int first, Quaternion turn, Vector3 to)
            {
                for (int i = first; i < points.Count; i++)
                {
                    points[i] = turn * points[i] + to;
                    normals[i] = turn * normals[i];
                }
            }

            /// <summary>Hanging cloth. Rings run downwards as (sideways, height, half width, half depth).</summary>
            internal void Cloth(int part, Vector4[] rings, int folds, float pleat, Vector3 at, float scale)
            {
                const int sides = 28;
                Vector3 At(int ring, int i)
                {
                    var r = rings[ring];
                    float a = i * Mathf.PI * 2 / sides, fall = ring / (rings.Length - 1f);
                    float gather = 1 + pleat * fall * (Mathf.Sin(a * folds) + .5f * Mathf.Sin(a * (folds * 2 + 1) + ring));
                    return at + new Vector3(r.x + Mathf.Cos(a) * r.z * gather, r.y - .02f * fall * Mathf.Sin(a * 3), Mathf.Sin(a) * r.w * gather) * scale;
                }
                for (int ring = 1; ring < rings.Length; ring++)
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = At(ring - 1, i), b = At(ring - 1, i + 1), c = At(ring, i + 1), d = At(ring, i);
                    var face = Vector3.Cross(b - a, d - a).normalized;
                    float turn = (i + .5f) * Mathf.PI * 2 / sides;
                    if (Vector3.Dot(face, new(Mathf.Cos(turn), 0, Mathf.Sin(turn))) < 0) face = -face;
                    Quad(part, a, b, c, d, face, new Rect(i / (float)sides, ring * .13f, 1f / sides, .13f));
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

        /// <summary>
        /// Keeper's iron locker around the old plank hiding box, front along +X, origin at its centre.
        /// Part 0 is painted plate, 1 bare iron, 2 oilskin. The screen form is a riveted lamp guard with an open top rail.
        /// </summary>
        internal static Mesh Locker(bool screen, bool coats = true)
        {
            const float x = .70f, y = 1.1f, z = .70f;
            var b = new Builder(3);
            void Plate(Vector3 at, Vector3 size, float row) => b.Box(0, at, size, row, row * 3);
            void Iron(Vector3 at, Vector3 size) => b.Box(1, at, size, .4f, .2f);
            float top = screen ? y - .16f : y;
            float mid = (top - y) * .5f + .03f, tall = top + y - .06f;
            Plate(new(-x, mid, 0), new(.03f, tall, z * 2), .1f);
            for (int side = -1; side <= 1; side += 2)
            {
                Plate(new(0, mid, side * z), new(x * 2, tall, .03f), .3f);
                Plate(new(x, mid, side * (coats ? .42f : .347f)), new(.03f, tall - .08f, coats ? .54f : .686f), .55f);
                for (int end = -1; end <= 1; end += 2)
                    Iron(new(end * x, 0, side * z), new(.055f, y * 2, .055f));
                Iron(new(0, -y + .07f, side * z), new(x * 2, .07f, .05f));
                Iron(new(0, top - .03f, side * z), new(x * 2, .05f, .05f));
                // Pressed louvres near the head of each leaf, then a pull and two strap hinges.
                for (int i = 0; i < 6; i++) Iron(new(x + .02f, top - .22f - i * .055f, side * .42f), new(.022f, .014f, .34f));
                Iron(new(x + .045f, -.02f, side * .19f), new(.02f, .17f, .02f));
                for (int end = -1; end <= 1; end += 2)
                {
                    Iron(new(x + .02f, end * .66f, side * .58f), new(.016f, .045f, .2f));
                    Iron(new(x + .03f, -.02f + end * .075f, side * .19f), new(.05f, .02f, .02f));
                }
                for (int i = -4; i <= 4; i++) Iron(new(i * .15f, .12f, side * (z + .018f)), new(.018f, .018f, .012f));
                Iron(new(0, .12f, side * (z + .012f)), new(x * 2, .06f, .012f));
            }
            for (int end = -1; end <= 1; end += 2)
            {
                Iron(new(end * x, -y + .07f, 0), new(.05f, .07f, z * 2));
                Iron(new(end * x, top - .03f, 0), new(.05f, .05f, z * 2));
            }
            for (int i = -4; i <= 4; i++) Iron(new(-x - .02f, .12f, i * .15f), new(.012f, .018f, .018f));
            Iron(new(-x - .014f, .12f, 0), new(.012f, .06f, z * 2));
            if (screen)
            {
                // Lamp guard: hand rail on short posts instead of a lid.
                for (int side = -1; side <= 1; side += 2)
                {
                    Iron(new(0, y - .02f, side * z), new(x * 2, .035f, .035f));
                    Iron(new(side * x, y - .02f, 0), new(.035f, .035f, z * 2));
                    for (int i = -1; i <= 1; i++) Iron(new(i * .35f, y - .09f, side * z), new(.02f, .14f, .02f));
                }
                Plate(new(0, top - .02f, 0), new(x * 2, .02f, z * 2), .8f);
            }
            else
            {
                Plate(new(0, y - .01f, 0), new(x * 2 + .06f, .035f, z * 2 + .06f), .8f);
                if (!coats) return b.Finish("Iron locker", Vector3.one);
                Iron(new(-.1f, .84f, z + .05f), new(.03f, .03f, .1f));
                Coat(b, 2, new(-.1f, .84f, z + .15f), .92f);
                Iron(new(.42f, .84f, z + .05f), new(.03f, .03f, .1f));
                b.Cloth(2, new Vector4[] { new(0, .16f, .01f, .01f), new(0, .15f, .09f, .09f), new(0, .06f, .115f, .1f), new(0, .03f, .19f, .14f), new(0, 0, .2f, .15f) }, 3, .03f, new(.42f, .74f, z + .15f), 1);
            }
            return b.Finish(screen ? "Lamp guard" : "Oilskin locker", Vector3.one);
        }

        static void Coat(Builder b, int part, Vector3 at, float scale)
        {
            b.Cloth(part, new Vector4[] { new(0, .02f, .05f, .045f), new(0, -.03f, .10f, .07f), new(0, -.09f, .22f, .085f), new(0, -.35f, .21f, .09f),
                new(0, -.7f, .24f, .10f), new(0, -1.02f, .28f, .12f), new(0, -1.03f, .24f, .09f) }, 5, .10f, at, scale);
            for (int side = -1; side <= 1; side += 2)
                b.Cloth(part, new Vector4[] { new(side * .17f, -.07f, .05f, .06f), new(side * .235f, -.15f, .075f, .07f), new(side * .27f, -.38f, .066f, .064f),
                    new(side * .285f, -.62f, .07f, .066f), new(side * .283f, -.625f, .05f, .045f) }, 3, .07f, at, scale);
        }

        /// <summary>A small boy's jersey on a peg with his boots below. Part 0 wool, 1 leather, 2 iron. Faces +Z.</summary>
        internal static Mesh ChildsThings()
        {
            var b = new Builder(3);
            b.Box(2, new(0, 0, .03f), new(.02f, .02f, .08f), .2f, 0);
            Coat(b, 0, new(0, -.02f, .085f), .52f);
            for (int side = -1; side <= 1; side += 2)
            {
                var at = new Vector3(side * .075f + .02f, -1.035f, .13f);
                b.Cloth(1, new Vector4[] { new(0, .15f, .03f, .034f), new(0, .15f, .037f, .042f), new(0, .08f, .034f, .04f), new(0, .03f, .036f, .046f), new(0, 0, .036f, .046f) }, 2, .04f, at, 1);
                b.Cloth(1, new Vector4[] { new(0, .055f, .012f, .02f), new(0, .045f, .03f, .045f), new(0, .012f, .036f, .06f), new(0, 0, .036f, .06f) }, 2, .02f, at + new Vector3(side * .008f, 0, .055f), 1);
            }
            return b.Finish("A boy's jersey and boots", Vector3.one);
        }

        /// <summary>The six things the sea gave back. Part 0 is the main material, 1 the second. Resting on y = 0.</summary>
        internal static Mesh Keepsake(int kind)
        {
            var b = new Builder(2);
            Vector2[] Round(params float[] rh)
            {
                var line = new Vector2[rh.Length / 2];
                for (int i = 0; i < line.Length; i++) line[i] = new(rh[i * 2], rh[i * 2 + 1]);
                return line;
            }
            switch (kind)
            {
                case 0: // Pocket watch, open, with its chain.
                    b.Lathe(0, Round(0, 0, .024f, 0, .029f, .004f, .029f, .010f, .026f, .014f, .024f, .012f), 32);
                    b.Lathe(1, Round(.024f, .0118f, 0, .0118f), 32);
                    b.Box(0, new(0, .008f, .035f), new(.007f, .007f, .014f), 0, 0);
                    for (int i = 0; i < 16; i++) b.Box(0, new(Mathf.Sin(i * .42f) * .022f, .0025f, .046f + i * .0062f), i % 2 == 0 ? new(.0055f, .002f, .007f) : new(.002f, .005f, .007f), 0, 0);
                    for (int i = 0; i < 12; i++) b.Box(0, new(Mathf.Sin(i * Mathf.PI / 6) * .02f, .0124f, Mathf.Cos(i * Mathf.PI / 6) * .02f), new(.0015f, .001f, .0015f), 0, 0);
                    b.Box(0, new(.005f, .0128f, 0), new(.012f, .0008f, .0014f), 0, 0);
                    b.Box(0, new(0, .0128f, .007f), new(.0012f, .0008f, .016f), 0, 0);
                    break;
                case 1: // Briar pipe.
                    b.Lathe(0, Round(0, 0, .012f, .001f, .018f, .010f, .020f, .024f, .018f, .042f, .013f, .042f, .012f, .012f, 0, .012f), 24);
                    var stem = new Vector3[11];
                    var bore = new Vector2[11];
                    for (int i = 0; i < 11; i++)
                    {
                        stem[i] = new(.014f + i * .0105f, .011f + i * i * .00026f, 0);
                        bore[i] = new(Mathf.Lerp(.0062f, .0058f, i / 10f), Mathf.Lerp(.0066f, .0026f, i / 10f));
                    }
                    b.Loft(0, stem[..7], bore[..7], Vector3.forward, false, 14);
                    b.Loft(1, stem[6..], bore[6..], Vector3.forward, false, 14);
                    break;
                case 2: // A child's shoe, one button gone.
                    var last = new[] { (-.064f, .005f, .030f), (-.061f, .017f, .058f), (-.048f, .024f, .064f), (-.028f, .026f, .063f), (-.008f, .026f, .056f),
                        (.012f, .027f, .043f), (.034f, .030f, .034f), (.056f, .030f, .029f), (.074f, .023f, .023f), (.083f, .012f, .016f), (.086f, .003f, .009f) };
                    var middle = new Vector3[last.Length];
                    var girth = new Vector2[last.Length];
                    var tread = new Vector2[last.Length];
                    var ground = new Vector3[last.Length];
                    for (int i = 0; i < last.Length; i++)
                    {
                        var (z, w, h) = last[i];
                        middle[i] = new(0, .005f + h * .5f, z);
                        girth[i] = new(w, h * .5f);
                        ground[i] = new(0, .004f, z * 1.03f);
                        tread[i] = new(w + .002f, .004f);
                    }
                    b.Loft(0, middle, girth, Vector3.right, true);
                    b.Loft(1, ground, tread, Vector3.right, true);
                    int cuff = b.Mark;
                    b.Lathe(0, Round(.0215f, -.016f, .0225f, .004f, .0205f, .006f, .0185f, .004f, .018f, -.003f), 28);
                    b.Lathe(1, Round(.018f, -.003f, 0, -.003f), 28);
                    b.Shift(cuff, new(0, .068f, -.036f), new(1, 1, 1.12f));
                    int strap = b.Mark;
                    b.Lathe(0, Round(.0275f, -.004f, .029f, -.0025f, .029f, .0025f, .0275f, .004f), 28);
                    b.Shift(strap, new(0, .046f, -.004f), new(1, 1, .62f));
                    int button = b.Mark;
                    b.Lathe(1, Round(.0045f, 0, .0045f, .002f, 0, .003f), 12);
                    b.Shift(button, new(.012f, .049f, .010f), Vector3.one);
                    break;
                case 3: // Locket, sprung open, a lock of hair in one half.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int half = b.Mark;
                        b.Lathe(0, Round(0, 0, .016f, 0, .020f, .003f, .020f, .007f, .0175f, .008f, .016f, .0062f), 32);
                        b.Lathe(1, Round(.016f, .0062f, 0, .0062f), 32);
                        b.Shift(half, new(side * .0205f, 0, 0), new(1, 1, 1.28f));
                    }
                    b.Box(0, new(0, .004f, 0), new(.004f, .005f, .014f), 0, 0);
                    for (int i = 0; i < 20; i++) b.Box(0, new(Mathf.Sin(i * .5f) * .03f, .0015f, .028f + i * .005f), new(.003f, .002f, .0055f), 0, 0);
                    break;
                case 4: // Harmonica.
                    b.Box(1, new(0, .012f, 0), new(.100f, .010f, .026f), .1f, 0);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Box(0, new(0, .012f + side * .0085f, -.002f), new(.104f, .007f, .024f), 0, 0);
                        b.Box(0, new(side * .050f, .012f, 0), new(.006f, .018f, .022f), 0, 0);
                    }
                    for (int i = 0; i < 11; i++) b.Box(0, new((i - 5) * .0088f, .012f, .013f), new(.0018f, .010f, .001f), 0, 0);
                    break;
                default: // Ship's token, stamped and holed.
                    b.Lathe(0, Round(.004f, 0, .026f, 0, .028f, .002f, .028f, .005f, .026f, .006f, .024f, .0048f, .004f, .0048f, .004f, 0), 36);
                    for (int i = 0; i < 8; i++) b.Box(0, new(Mathf.Sin(i * Mathf.PI / 4) * .014f, .0052f, Mathf.Cos(i * Mathf.PI / 4) * .014f), new(.004f, .0012f, .004f), 0, 0);
                    b.Box(1, new(0, .0055f, -.004f), new(.0035f, .0012f, .024f), 0, 0);
                    b.Box(1, new(0, .0055f, .004f), new(.018f, .0012f, .003f), 0, 0);
                    break;
            }
            return b.Finish("Keepsake", Vector3.one / 1.35f);
        }

        /// <summary>Scratched days in fives, twelve groups to a row. Faces +Z, top left at the origin.</summary>
        internal static Mesh Tally(int days)
        {
            var b = new Builder(1);
            var hand = new System.Random(317);
            float Shake(float by) => ((float)hand.NextDouble() - .5f) * by;
            void Scratch(Vector2 from, Vector2 to)
            {
                var across = Vector2.Perpendicular((to - from).normalized) * (.0052f + Shake(.0024f));
                Vector3 P(Vector2 p) => new(p.x, p.y, 0);
                b.Quad(0, P(from - across), P(from + across), P(to + across * .35f), P(to - across * .35f), Vector3.forward, new Rect(.1f, .1f, .05f, .05f));
            }
            for (int i = 0; i < days; i++)
            {
                int group = i / 5, stroke = i % 5;
                // His rows start level and end nowhere near it.
                var at = new Vector2(group % 12 * .098f, -(group / 12) * .125f - group % 12 * .0011f * (group / 12) * (group / 12));
                if (stroke < 4)
                    Scratch(at + new Vector2(stroke * .017f + Shake(.005f), Shake(.012f)), at + new Vector2(stroke * .017f + Shake(.008f), -.082f + Shake(.018f)));
                else Scratch(at + new Vector2(-.012f, -.066f + Shake(.014f)), at + new Vector2(.066f, -.014f + Shake(.014f)));
            }
            return b.Finish("Tally", Vector3.one);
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
