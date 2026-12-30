using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    internal static partial class HarrowJoinery
    {
        /// <summary>A timber through a run of points, square in section, thinning towards its broken end.</summary>
        static void Timber(Builder b, Vector3[] run, float wide, float deep, Vector3 side, float end = 1, float row = .1f)
        {
            float along = row * 3;
            for (int i = 1; i < run.Length; i++)
            {
                float s0 = Mathf.Lerp(1, end, (i - 1f) / (run.Length - 1)), s1 = Mathf.Lerp(1, end, i / (run.Length - 1f));
                var way = (run[i] - run[i - 1]).normalized;
                Vector3 u = Vector3.ProjectOnPlane(side, way).normalized, v = Vector3.Cross(way, u);
                float length = Vector3.Distance(run[i], run[i - 1]) * .5f;
                Vector3 C(int k, float s, int a, int c) => run[k] + u * (a * wide * .5f * s) + v * (c * deep * .5f * s);
                foreach (var (a0, c0, a1, c1) in new[] { (-1, 1, 1, 1), (1, 1, 1, -1), (1, -1, -1, -1), (-1, -1, -1, 1) })
                {
                    var n = (u * (a0 + a1) + v * (c0 + c1)).normalized;
                    b.Quad(0, C(i - 1, s0, a0, c0), C(i, s1, a0, c0), C(i, s1, a1, c1), C(i - 1, s0, a1, c1), n, new Rect(along, row, length, .06f));
                }
                if (i == run.Length - 1) b.Quad(0, C(i, s1, -1, -1), C(i, s1, 1, -1), C(i, s1, 1, 1), C(i, s1, -1, 1), way, new Rect(along, row, .05f, .05f));
                along += length;
            }
        }

        /// <summary>Driftwood cross. The arm is lashed on, so it never sits level.</summary>
        internal static Mesh Cross(int kind)
        {
            var b = new Builder(1);
            float tall = .92f + .13f * (kind % 3), slip = (kind % 2 == 0 ? 1 : -1) * (.05f + .03f * kind);
            Timber(b, new Vector3[] { new(0, -.3f, 0), new(.01f, tall * .6f, .01f), new(.025f, tall, 0) }, .085f, .05f, Vector3.right, .82f, .12f + kind * .13f);
            if (kind != 3)
                Timber(b, new Vector3[] { new(-.29f, tall * .69f - slip, .045f), new(.27f, tall * .69f + slip, .045f) }, .045f, .075f, Vector3.forward, .9f, .5f + kind * .07f);
            return b.Finish("Driftwood cross", Vector3.one);
        }

        /// <summary>Ribs and keel of a boat, broken along one side, standing out of the ground.</summary>
        internal static Mesh Wreck()
        {
            var b = new Builder(1);
            var hand = new System.Random(77);
            float R(float by) => ((float)hand.NextDouble() - .5f) * by;
            Timber(b, new Vector3[] { new(0, -.1f, -3.3f), new(0, .04f, -1), new(0, .02f, 1.4f), new(0, .16f, 2.4f), new(0, .52f, 3.1f), new(0, 1.05f, 3.55f), new(0, 1.8f, 3.8f) }, .22f, .26f, Vector3.right, .75f);
            for (int i = 0; i < 8; i++)
            {
                float z = -2.8f + i * .76f, beam = 1.25f * Mathf.Sin(Mathf.Lerp(.9f, 2.75f, i / 7f)) + .12f, high = 1.05f + .07f * i;
                for (int side = -1; side <= 1; side += 2)
                {
                    float left = side < 0 ? .72f + R(.55f) : .38f + R(.5f);
                    var run = new List<Vector3>();
                    for (int k = 0; k <= 6; k++)
                    {
                        float t = k / 6f * Mathf.Clamp(left, .2f, 1);
                        run.Add(new(side * beam * Mathf.Sin(t * 1.62f), high * (1 - Mathf.Cos(t * 1.62f)) * 1.08f, z + R(.03f)));
                    }
                    Timber(b, run.ToArray(), .15f, .12f, Vector3.forward, .55f, (i * .11f + side * .2f + 1) % 1);
                }
            }
            // The strakes that still hold.
            foreach (var (t, z0, z1) in new[] { (.18f, -3f, 2.6f), (.31f, -3f, 1.9f), (.44f, -2.9f, 2.2f), (.57f, -2.6f, .9f), (.70f, -1.9f, 1.8f), (.83f, -.6f, 2.1f) })
            {
                var run = new Vector3[5];
                for (int k = 0; k < 5; k++)
                {
                    float z = Mathf.Lerp(z0, z1, k / 4f), i = (z + 2.8f) / .76f;
                    float beam = 1.25f * Mathf.Sin(Mathf.Lerp(.9f, 2.75f, i / 7f)) + .17f, high = 1.05f + .07f * i;
                    run[k] = new(-beam * Mathf.Sin(t * 1.62f), high * (1 - Mathf.Cos(t * 1.62f)) * 1.08f, z);
                }
                Timber(b, run, .035f, .235f, Vector3.right, .85f, t);
            }
            return b.Finish("Broken hull", Vector3.one);
        }

        internal static Mesh Stake()
        {
            var b = new Builder(1);
            Timber(b, new Vector3[] { new(0, -.4f, 0), new(.02f, .8f, .01f), new(-.01f, 1.75f, .03f) }, .08f, .075f, Vector3.right, .7f, .3f);
            return b.Finish("Net stake", Vector3.one);
        }

        /// <summary>Turned earth over someone. It has sunk along the middle.</summary>
        internal static Mesh Mound()
        {
            const int across = 14, along = 26;
            var points = new Vector3[(across + 1) * (along + 1)];
            var map = new Vector2[points.Length];
            for (int z = 0; z <= along; z++)
            for (int x = 0; x <= across; x++)
            {
                float u = x / (float)across * 2 - 1, v = z / (float)along * 2 - 1;
                float edge = Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(u), 2.6f)) * Mathf.Clamp01(1 - Mathf.Pow(Mathf.Abs(v), 6));
                float lumps = Mathf.PerlinNoise(x * .61f + 3, z * .57f + 9) - .5f + .5f * (Mathf.PerlinNoise(x * 1.7f, z * 1.6f + 4) - .5f);
                float h = edge * (.21f + .13f * lumps - .06f * Mathf.Exp(-u * u * 9)) - .06f;
                points[z * (across + 1) + x] = new(u * (.46f + .05f * lumps), h, v * 1.02f);
                map[z * (across + 1) + x] = new(u * .46f, v * 1.02f);
            }
            var faces = new List<int>();
            for (int z = 0; z < along; z++)
            for (int x = 0; x < across; x++)
            {
                int k = z * (across + 1) + x;
                faces.AddRange(new[] { k, k + across + 1, k + 1, k + 1, k + across + 1, k + across + 2 });
            }
            var mesh = new Mesh { name = "Grave", vertices = points, uv = map, triangles = faces.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A net slung from the origin to <paramref name="to"/>, with squares rotted out of it.</summary>
        internal static Mesh Net(Vector3 to, int seed)
        {
            const int wide = 14, deep = 8;
            var hand = new System.Random(seed);
            var points = new List<Vector3>();
            var map = new List<Vector2>();
            var faces = new List<int>();
            var out_ = Vector3.Cross(Vector3.up, to.normalized);
            for (int y = 0; y <= deep; y++)
            for (int x = 0; x <= wide; x++)
            {
                float u = x / (float)wide, v = y / (float)deep;
                float sag = 4 * u * (1 - u), hem = 1.25f + .28f * Mathf.Sin(u * 11 + seed);
                points.Add(to * u + Vector3.down * (sag * .34f + v * hem * (1 - .2f * sag)) +
                    out_ * (v * v * (.38f + .16f * Mathf.Sin(u * 8 + seed)) + .06f * Mathf.Sin(u * 21 + v * 5)));
                map.Add(new(u * to.magnitude * 1.4f, v * 1.8f));
            }
            for (int y = 0; y < deep; y++)
            for (int x = 0; x < wide; x++)
            {
                if (hand.NextDouble() < .04 + .34 * y / deep) continue;
                int k = y * (wide + 1) + x;
                faces.AddRange(new[] { k, k + wide + 1, k + 1, k + 1, k + wide + 1, k + wide + 2 });
            }
            var mesh = new Mesh { name = "Torn net" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, map);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
