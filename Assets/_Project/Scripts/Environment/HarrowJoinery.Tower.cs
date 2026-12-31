using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    internal static partial class HarrowJoinery
    {
        /// <summary>Boarded triangle under a pitched roof, half as wide as given, its foot at the origin and its thickness along X.</summary>
        internal static Mesh Gable(float half, float tall, float thick)
        {
            var b = new Builder(1);
            const int boards = 12;
            for (int i = -boards; i < boards; i++)
            {
                float z0 = i * half / boards, z1 = (i + 1) * half / boards;
                float y0 = tall * (1 - Mathf.Abs(z0) / half), y1 = tall * (1 - Mathf.Abs(z1) / half);
                for (int face = -1; face <= 1; face += 2)
                {
                    float x = face * thick * .5f;
                    b.Quad(0, new(x, 0, z0), new(x, 0, z1), new(x, y1, z1), new(x, y0, z0), Vector3.right * face, new Rect(z0, 0, z1 - z0, Mathf.Max(y0, y1)));
                }
            }
            return b.Finish("Shed gable", Vector3.one);
        }

        /// <summary>Caged bulkhead lamp. Faces +Z with its back plate at the origin. Part 0 iron, 1 glass.</summary>
        internal static Mesh StairLamp()
        {
            var b = new Builder(2);
            b.Box(0, new(0, 0, .012f), new(.24f, .34f, .024f), .2f, .1f);
            b.Box(0, new(0, .13f, .07f), new(.11f, .035f, .12f), .3f, .1f);
            int k = b.Mark;
            b.Lathe(0, new Vector2[] { new(0, .07f), new(.05f, .066f), new(.085f, .03f), new(.09f, .0f), new(.08f, .0f), new(0, .012f) }, 18, true);
            b.Shift(k, new(0, .09f, .12f), Vector3.one);
            k = b.Mark;
            b.Lathe(1, new Vector2[] { new(0, -.17f), new(.032f, -.163f), new(.054f, -.13f), new(.058f, -.06f), new(.048f, 0), new(0, .002f) }, 16, true);
            b.Shift(k, new(0, .09f, .12f), Vector3.one);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3;
                b.Box(0, new(Mathf.Cos(a) * .072f, 0, .12f + Mathf.Sin(a) * .072f), new(.007f, .19f, .007f), .1f, .1f);
            }
            for (int ring = 0; ring < 2; ring++)
            {
                k = b.Mark;
                b.Lathe(0, new Vector2[] { new(.068f, -.004f), new(.077f, -.004f), new(.077f, .004f), new(.068f, .004f), new(.068f, -.004f) }, 18);
                b.Shift(k, new(0, -.095f + ring * .085f, .12f), Vector3.one);
            }
            // Feed rising out of the plate.
            b.Box(0, new(0, .42f, .02f), new(.022f, .52f, .022f), .1f, .1f);
            for (int s = -1; s <= 1; s += 2) for (int e = -1; e <= 1; e += 2) b.Box(0, new(s * .1f, e * .15f, .028f), new(.018f, .018f, .01f), .1f, .1f);
            return b.Finish("Stair lamp", Vector3.one);
        }

        /// <summary>Upright pipes with saddles and couplings, foot at the origin, back to the wall at -Z.</summary>
        internal static Mesh Riser(int pipes, float tall)
        {
            var b = new Builder(1);
            for (int p = 0; p < pipes; p++)
            {
                float x = (p - (pipes - 1) * .5f) * .13f, r = p == 0 ? .034f : .022f;
                int k = b.Mark;
                b.Lathe(0, new Vector2[] { new(r, 0), new(r, tall) }, 10, true);
                for (float y = 1.35f + p * .5f; y < tall - .2f; y += 3.1f)
                    b.Lathe(0, new Vector2[] { new(r, y - .05f), new(r * 1.45f, y - .045f), new(r * 1.45f, y + .045f), new(r, y + .05f) }, 8);
                b.Shift(k, new(x, 0, .02f), Vector3.one);
            }
            for (float y = .6f; y < tall; y += 2.05f)
                b.Box(0, new(0, y, .01f), new(pipes * .13f + .10f, .045f, .085f), .2f, y);
            return b.Finish("Riser", Vector3.one);
        }

        /// <summary>Laid rope from the origin downwards.</summary>
        internal static Mesh WeightLine(float length)
        {
            var b = new Builder(1);
            const int strands = 3, sides = 5;
            int steps = Mathf.RoundToInt(length * 5);
            for (int s = 0; s < strands; s++)
            {
                Vector3 Core(int i)
                {
                    float a = i * 1.05f + s * Mathf.PI * 2 / strands;
                    return new(Mathf.Cos(a) * .011f, -i * length / steps, Mathf.Sin(a) * .011f);
                }
                for (int i = 0; i < steps; i++)
                for (int k = 0; k < sides; k++)
                {
                    Vector3 Rim(int n) { float a = n * Mathf.PI * 2 / sides; return new(Mathf.Cos(a) * .0135f, 0, Mathf.Sin(a) * .0135f); }
                    b.Quad(0, Core(i) + Rim(k), Core(i) + Rim(k + 1), Core(i + 1) + Rim(k + 1), Core(i + 1) + Rim(k),
                        (Rim(k) + Rim(k + 1)).normalized, new Rect(.1f, i * .1f, .02f, .1f));
                }
            }
            return b.Finish("Clock line", Vector3.one);
        }

        /// <summary>Stacked iron discs on an eye bolt. The rope meets the origin.</summary>
        internal static Mesh ClockWeight()
        {
            var b = new Builder(1);
            var ring = new List<Vector2> { new(0, .02f), new(.03f, .01f), new(.03f, -.10f), new(.05f, -.12f) };
            for (int i = 0; i < 6; i++)
            {
                float y = -.13f - i * .125f, r = i == 0 ? .15f : .185f;
                ring.AddRange(new Vector2[] { new(r - .02f, y), new(r, y - .015f), new(r, y - .1f), new(r - .02f, y - .115f), new(r - .035f, y - .12f) });
            }
            ring.AddRange(new Vector2[] { new(.06f, -.885f), new(.05f, -.93f), new(0, -.94f) });
            b.Lathe(0, ring.ToArray(), 22);
            return b.Finish("Clock weight", Vector3.one);
        }

        /// <summary>Part 0 is the opening itself, 1 the dressed stones round it. Faces +Z.</summary>
        internal static Mesh Slit(Vector2 size)
        {
            var b = new Builder(2);
            float x = size.x * .5f, y = size.y * .5f;
            b.Quad(0, new(-x, -y, 0), new(x, -y, 0), new(x, y, 0), new(-x, y, 0), Vector3.forward, new Rect(0, 0, 1, 1));
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 5; i++)
                {
                    float tall = size.y / 5, wide = i % 2 == 0 ? .21f : .13f;
                    b.Box(1, new(side * (x + wide * .5f), -y + tall * (i + .5f), -.02f), new(wide, tall - .008f, .11f + .012f * (i % 2)), .13f * i, .3f * i + side);
                }
            b.Box(1, new(0, y + .1f, -.015f), new(size.x + .5f, .2f, .13f), .2f, .1f);
            b.Box(1, new(0, -y - .07f, .02f), new(size.x + .44f, .14f, .2f), .6f, .4f);
            return b.Finish("Slit window", Vector3.one);
        }

        // Strokes on a four by six grid, one letter to an entry. Pairs of points, x then y.
        static readonly Dictionary<char, string> Hand = new()
        {
            ['A']="0026 2640 1333", ['C']="4516 1605 0501 0110 1041", ['D']="0006 0635 3542 4231 3100", ['E']="0006 0646 0333 0040", ['H']="0006 4046 0343",
            ['I']="2026", ['K']="0006 4603 0340", ['L']="0600 0040", ['M']="0006 0623 2346 4640", ['N']="0006 0640 4046", ['O']="1005 0526 2645 4541 4120 2010",
            ['P']="0006 0636 3644 4433 3303", ['R']="0006 0636 3644 4433 3303 2340", ['S']="4516 1604 0442 4230 3001", ['T']="0646 2620", ['U']="0601 0110 1030 3041 4146",
            ['W']="0610 1023 2330 3046", ['1']="1526 2620", ['2']="0516 1636 3644 4400 0040", ['4']="3036 3602 0242"
        };

        static void Stroke(Builder b, Vector2 from, Vector2 to, float thick, float radius, System.Random hand)
        {
            float Shake(float by) => ((float)hand.NextDouble() - .5f) * by;
            Vector3 On(Vector2 p) { float a = p.x / radius; return new(Mathf.Sin(a) * radius, p.y, Mathf.Cos(a) * radius); }
            from += new Vector2(Shake(thick), Shake(thick)); to += new Vector2(Shake(thick), Shake(thick));
            var across = Vector2.Perpendicular((to - from).normalized) * thick * (.5f + Shake(.25f));
            var mid = (from + to) * .5f;
            b.Quad(0, On(from - across), On(from + across), On(to + across * .7f), On(to - across * .7f), -On(new(mid.x, 0)).normalized, new Rect(.1f, .1f, .05f, .05f));
        }

        /// <summary>Capital letters written on the inside of a drum, centred on +Z, read from its axis.</summary>
        internal static Mesh Chalk(string words, float size, float radius, int seed)
        {
            var b = new Builder(1);
            var hand = new System.Random(seed * 7 + 3);
            float step = size * .92f, x = -words.Length * step * .5f;
            foreach (char c in words)
            {
                float drop = ((float)hand.NextDouble() - .5f) * size * .16f, lean = ((float)hand.NextDouble() - .4f) * .12f;
                if (Hand.TryGetValue(c, out var strokes))
                    foreach (var s in strokes.Split(' '))
                    {
                        Vector2 P(int i) => new((s[i] - '0') / 6f * size, (s[i + 1] - '0') / 6f * size);
                        Vector2 a = P(0), z = P(2);
                        a.x += a.y * lean; z.x += z.y * lean;
                        Stroke(b, a + new Vector2(x, drop), z + new Vector2(x, drop), size * .075f, radius, hand);
                    }
                x += step;
            }
            return b.Finish("Chalk " + words, Vector3.one);
        }

        /// <summary>Drawn men in a row. The last stands apart and is only an outline of a coat.</summary>
        internal static Mesh Figures(int count, float radius)
        {
            var b = new Builder(1);
            var hand = new System.Random(1911);
            for (int i = 0; i < count; i++)
            {
                float x = (i - count * .5f) * .15f, tall = .30f + (float)hand.NextDouble() * .05f;
                void Line(float ax, float ay, float bx, float by) => Stroke(b, new(x + ax, ay * tall), new(x + bx, by * tall), .009f, radius, hand);
                for (int k = 0; k < 6; k++)
                {
                    float p = k * Mathf.PI / 3, q = p + Mathf.PI / 3;
                    Line(Mathf.Cos(p) * .028f, .9f + Mathf.Sin(p) * .09f, Mathf.Cos(q) * .028f, .9f + Mathf.Sin(q) * .09f);
                }
                Line(0, .8f, 0, .35f); Line(0, .35f, -.03f, 0); Line(0, .35f, .03f, 0);
                Line(0, .7f, -.045f, .38f); Line(0, .7f, .045f, .38f);
            }
            float w = count * .075f + .05f;
            for (int i = 0; i < 12; i++) Stroke(b, new(-w + i * w / 6, -.03f + (i % 2) * .02f), new(-w + (i + 1) * w / 6, -.01f - (i % 2) * .02f), .009f, radius, hand);
            return b.Finish("Fourteen figures", Vector3.one);
        }
    }
}
