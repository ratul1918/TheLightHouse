using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    // Things that used to be single boxes: the flooded generator, the transmitter, a desk, a bunk, a fence and loose paper.
    internal static partial class HarrowJoinery
    {
        static readonly Quaternion AlongX = Quaternion.Euler(0, 0, -90), AlongZ = Quaternion.Euler(90, 0, 0);

        static void Turned(Builder b, int part, Vector3 at, Quaternion turn, int sides, params float[] radiusHeight)
        {
            var line = new Vector2[radiusHeight.Length / 2];
            for (int i = 0; i < line.Length; i++) line[i] = new(radiusHeight[i * 2], radiusHeight[i * 2 + 1]);
            int k = b.Mark;
            b.Lathe(part, line, sides);
            b.Turn(k, turn, at);
        }

        /// <summary>A gauge or knob facing -Z. Part a is the rim, part c the dial.</summary>
        static void Dial(Builder b, int rim, int face, Vector3 at, float r)
        {
            var out_ = Quaternion.Euler(-90, 0, 0);
            Turned(b, rim, at, out_, 20, r * .8f, 0, r, .004f, r, .022f, r * .86f, .028f, r * .84f, .018f);
            Turned(b, face, at, out_, 20, r * .85f, .017f, 0, .017f);
            b.Box(rim, at + new Vector3(r * .22f, r * .2f, -.019f), new(r * .5f, .004f, .003f), 0, 0);
        }

        /// <summary>Marine diesel set, 2 x 1.5 x 1, centred. Part 0 paint, 1 iron, 2 brass, 3 dial.</summary>
        internal static Mesh Generator()
        {
            var b = new Builder(4);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(1, new(0, -.72f, s * .36f), new(1.98f, .03f, .13f), .1f, 0);
                b.Box(1, new(0, -.66f, s * .36f), new(1.98f, .10f, .03f), .2f, 0);
                b.Box(1, new(0, -.60f, s * .36f), new(1.98f, .03f, .13f), .3f, 0);
                for (int i = 0; i < 4; i++) Turned(b, 1, new(-.8f + i * .53f, -.585f, s * .4f), Quaternion.identity, 6, .022f, 0, .022f, .02f, 0, .02f);
            }
            for (int i = 0; i < 4; i++) b.Box(1, new(-.85f + i * .57f, -.65f, 0), new(.09f, .09f, .70f), .4f, 0);

            // Crankcase, sump and two finned pots.
            b.Box(0, new(-.32f, -.36f, 0), new(.92f, .40f, .50f), .1f, .2f);
            b.Box(1, new(-.32f, -.55f, 0), new(.80f, .08f, .42f), .5f, .2f);
            b.Box(1, new(-.32f, -.15f, 0), new(.96f, .035f, .54f), .5f, .4f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 2; i++)
                {
                    var hatch = new Vector3(-.54f + i * .44f, -.36f, s * .256f);
                    b.Box(1, hatch, new(.30f, .24f, .016f), .3f, .1f);
                    for (int c = 0; c < 4; c++)
                        Turned(b, 1, hatch + new Vector3((c % 2 * 2 - 1) * .125f, (c / 2 * 2 - 1) * .095f, s * .008f), Quaternion.Euler(s * 90, 0, 0), 6, .013f, 0, .013f, .012f, 0, .012f);
                }
            for (int p = 0; p < 2; p++)
            {
                float x = -.54f + p * .44f;
                Turned(b, 0, new(x, -.135f, 0), Quaternion.identity, 20, .13f, 0, .13f, .36f, .10f, .39f, 0, .39f);
                for (int f = 0; f < 7; f++)
                    Turned(b, 1, new(x, -.09f + f * .042f, 0), Quaternion.identity, 20, .13f, 0, .185f, .003f, .185f, .012f, .13f, .015f);
                b.Box(0, new(x, .285f, 0), new(.24f, .07f, .20f), .7f, .1f);
                b.Box(1, new(x + .04f, .35f, .02f), new(.17f, .02f, .03f), .2f, .1f);
                Turned(b, 1, new(x - .06f, .32f, 0), Quaternion.identity, 8, .018f, 0, .018f, .05f, 0, .05f);
                // Pushrods and injector pipe.
                for (int s = -1; s <= 1; s += 2) Turned(b, 1, new(x + s * .04f, -.13f, -.20f), Quaternion.identity, 8, .009f, 0, .009f, .44f);
                Turned(b, 2, new(x, .32f, .06f), Quaternion.identity, 10, .022f, 0, .022f, .035f, .010f, .05f, .010f, .10f, 0, .10f);
            }
            var feed = new List<Vector3>();
            for (int i = 0; i <= 12; i++) feed.Add(new(Mathf.Lerp(-.54f, .02f, i / 12f), .42f + Mathf.Sin(i * Mathf.PI / 6) * .035f, .06f));
            Pipe(b, 2, feed.ToArray(), .008f);

            // Manifold, stack and rain flap.
            Turned(b, 1, new(-.68f, .16f, .215f), AlongX, 12, .034f, 0, .042f, .01f, .042f, .60f, .034f, .61f);
            Turned(b, 1, new(-.70f, .16f, .215f), Quaternion.identity, 14, .045f, 0, .045f, .22f, .062f, .23f, .062f, .27f, .040f, .28f, .040f, .56f, .032f, .56f, .032f, .40f);
            b.Box(1, new(-.68f, .735f, .215f), new(.10f, .008f, .09f), .1f, .1f);

            // Flywheel with six spokes and a belt pulley behind.
            Turned(b, 1, new(-.86f, -.24f, 0), AlongX, 36, .33f, -.035f, .43f, -.045f, .43f, .045f, .33f, .035f, .33f, -.035f);
            Turned(b, 1, new(-.86f, -.24f, 0), AlongX, 18, 0, -.07f, .075f, -.07f, .085f, .07f, 0, .07f);
            for (int i = 0; i < 6; i++)
            {
                int k = b.Mark;
                b.Box(1, new(0, .20f, 0), new(.03f, .28f, .055f), .2f, .1f);
                b.Turn(k, Quaternion.Euler(i * 60 + 11, 0, 0), new(-.86f, -.24f, 0));
            }

            // Alternator, bell ends and terminal box.
            Turned(b, 1, new(.14f, -.26f, 0), AlongX, 24, 0, 0, .10f, 0, .12f, .06f, .24f, .08f, .30f, .13f);
            Turned(b, 0, new(.26f, -.26f, 0), AlongX, 30, .30f, 0, .315f, .015f, .315f, .46f, .30f, .475f);
            Turned(b, 1, new(.735f, -.26f, 0), AlongX, 24, .30f, 0, .27f, .06f, .16f, .10f, .09f, .10f, .08f, .16f, 0, .16f);
            for (int i = 0; i < 12; i++)
            {
                int k = b.Mark;
                b.Box(1, new(0, .318f, 0), new(.42f, .02f, .025f), .2f, .1f);
                b.Turn(k, Quaternion.Euler(i * 30, 0, 0), new(.49f, -.26f, 0));
            }
            for (int s = -1; s <= 1; s += 2) b.Box(1, new(.49f, -.555f, s * .2f), new(.42f, .09f, .10f), .3f, .1f);

            // Day tank on straps, with a sight glass and a cap.
            Turned(b, 0, new(-.06f, .51f, .02f), AlongX, 24, 0, 0, .10f, .004f, .155f, .03f, .165f, .06f, .165f, .74f, .155f, .77f, .10f, .796f, 0, .80f);
            for (int i = 0; i < 2; i++)
            {
                Turned(b, 1, new(.10f + i * .42f, .51f, .02f), AlongX, 24, .165f, 0, .172f, 0, .172f, .035f, .165f, .035f);
                for (int s = -1; s <= 1; s += 2) b.Box(1, new(.12f + i * .42f, .21f, .02f + s * .14f), new(.035f, .40f, .035f), .4f, .1f);
            }
            Turned(b, 2, new(.5f, .665f, .02f), Quaternion.identity, 16, .035f, 0, .035f, .025f, .048f, .028f, .048f, .05f, 0, .055f);
            Turned(b, 3, new(.755f, .40f, .02f), Quaternion.identity, 10, .010f, 0, .010f, .22f);

            // Switchboard.
            b.Box(0, new(.44f, .205f, -.30f), new(.50f, .34f, .16f), .4f, .5f);
            b.Box(1, new(.44f, .205f, -.383f), new(.46f, .30f, .010f), .4f, .1f);
            Dial(b, 2, 3, new(.32f, .27f, -.388f), .062f);
            Dial(b, 2, 3, new(.49f, .27f, -.388f), .062f);
            for (int i = 0; i < 4; i++)
            {
                b.Box(2, new(.27f + i * .1f, .13f, -.392f), new(.035f, .05f, .010f), .1f, .1f);
                b.Box(1, new(.27f + i * .1f, i == 2 ? .145f : .118f, -.41f), new(.012f, .012f, .04f), .1f, .1f);
            }
            // Starting handle left in its dog.
            Turned(b, 1, new(.89f, -.26f, 0), AlongX, 10, .018f, 0, .018f, .05f);
            b.Box(1, new(.945f, -.33f, 0), new(.022f, .18f, .035f), .1f, .1f);
            return b.Finish("Flooded diesel set", Vector3.one);
        }

        /// <summary>A round pipe or cable through the points.</summary>
        static void Pipe(Builder b, int part, Vector3[] line, float r, int sides = 8)
        {
            for (int i = 1; i < line.Length; i++)
            {
                var along = line[i] - line[i - 1];
                Turned(b, part, line[i - 1], Quaternion.FromToRotation(Vector3.up, along.normalized), sides, r, -r * .3f, r, along.magnitude + r * .3f);
            }
        }

        /// <summary>Hidden transmitter: a steel rack .8 x 1.4 x .8, centred, facing -Z. Part 0 crackle paint, 1 iron, 2 brass, 3 dial, 4 valves.</summary>
        internal static Mesh Transmitter()
        {
            var b = new Builder(5);
            b.Box(0, new(0, .02f, .06f), new(.74f, 1.28f, .62f), .1f, .1f);
            b.Box(1, new(0, -.66f, .02f), new(.80f, .08f, .74f), .3f, .1f);
            b.Box(1, new(0, .675f, .04f), new(.79f, .03f, .70f), .3f, .4f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(1, new(s * .365f, .02f, -.265f), new(.045f, 1.28f, .03f), .2f, .1f);
                for (int i = 0; i < 7; i++) b.Box(1, new(s * .378f, .30f + i * .042f, .08f), new(.014f, .012f, .40f), .1f, .1f);
                Pipe(b, 1, new Vector3[] { new(s * .383f, -.10f, -.04f), new(s * .42f, -.08f, -.04f), new(s * .42f, -.08f, .14f), new(s * .383f, -.10f, .14f) }, .012f);
            }
            float y = .655f;
            foreach (float tall in new[] { .27f, .36f, .28f, .30f })
            {
                y -= tall * .5f;
                b.Box(0, new(0, y, -.262f), new(.68f, tall - .012f, .022f), y, .3f);
                for (int c = 0; c < 4; c++)
                    Turned(b, 2, new((c % 2 * 2 - 1) * .325f, y + (c / 2 * 2 - 1) * (tall * .5f - .03f), -.273f), Quaternion.Euler(-90, 0, 0), 8, .011f, 0, .011f, .006f, 0, .008f);
                y -= tall * .5f;
            }
            for (int i = 0; i < 3; i++) Dial(b, 1, 3, new(-.21f + i * .21f, .53f, -.273f), .068f);
            // Valve window.
            b.Box(1, new(0, .205f, -.276f), new(.50f, .24f, .012f), .1f, .1f);
            b.Box(3, new(0, .205f, -.283f), new(.46f, .20f, .004f), .1f, .1f);
            for (int i = 0; i < 4; i++)
                Turned(b, 4, new(-.165f + i * .11f, .125f, -.293f), Quaternion.identity, 14, .022f, 0, .026f, .02f, .026f, .09f, .014f, .125f, 0, .13f);
            for (int i = 0; i < 5; i++) b.Box(1, new(-.2f + i * .1f, .205f, -.327f), new(.006f, .22f, .006f), .1f, .1f);
            // Tuning wheels and switches.
            Turned(b, 1, new(-.18f, -.115f, -.273f), Quaternion.Euler(-90, 0, 0), 24, .075f, 0, .085f, .012f, .085f, .03f, .03f, .036f, .025f, .055f, 0, .055f);
            Turned(b, 1, new(.18f, -.115f, -.273f), Quaternion.Euler(-90, 0, 0), 24, .075f, 0, .085f, .012f, .085f, .03f, .03f, .036f, .025f, .055f, 0, .055f);
            for (int i = 0; i < 3; i++) b.Box(2, new(0, -.06f - i * .055f, -.285f), new(.05f, .018f, .03f), .1f, .1f);
            // Morse key shelf and headphones left on their hook.
            b.Box(1, new(0, -.30f, -.34f), new(.50f, .018f, .15f), .1f, .1f);
            b.Box(2, new(-.10f, -.28f, -.35f), new(.07f, .02f, .10f), .1f, .1f);
            b.Box(2, new(-.10f, -.262f, -.35f), new(.018f, .008f, .12f), .1f, .1f);
            Turned(b, 1, new(-.10f, -.258f, -.405f), Quaternion.identity, 12, .018f, 0, .018f, .012f, 0, .014f);
            var band = new List<Vector3>();
            for (int i = 0; i <= 14; i++) { float a = i * Mathf.PI / 14; band.Add(new(.20f + Mathf.Cos(a) * .075f, -.44f + Mathf.Sin(a) * .085f, -.30f)); }
            Pipe(b, 1, band.ToArray(), .006f);
            for (int s = -1; s <= 1; s += 2) Turned(b, 1, new(.20f + s * .075f - s * .012f, -.455f, -.30f), s < 0 ? AlongX : Quaternion.Euler(0, 0, 90), 14, .034f, 0, .036f, .012f, .028f, .022f, 0, .022f);
            // Feed-through and the aerial going up into the dark.
            Turned(b, 3, new(-.2f, .69f, .15f), Quaternion.identity, 14, .045f, 0, .03f, .02f, .045f, .04f, .03f, .06f, .045f, .08f, .02f, .10f, 0, .10f);
            Pipe(b, 2, new Vector3[] { new(-.2f, .78f, .15f), new(-.21f, .95f, .17f), new(-.16f, 1.20f, .24f), new(-.05f, 1.62f, .34f), new(.02f, 2.3f, .38f) }, .004f, 5);
            return b.Finish("Hidden transmitter", Vector3.one);
        }

        /// <summary>Keeper's writing desk, foot at the origin, knees at -Z. Part 0 wood, 1 brass, 2 paper, 3 leather.</summary>
        internal static Mesh Desk(float wide, float deep, float tall)
        {
            var b = new Builder(4);
            float w = wide * .5f, d = deep * .5f;
            for (int i = 0; i < 4; i++)
                b.Box(0, new((i % 2) * .008f - .004f, tall - .02f, -d + (i + .5f) * deep / 4), new(wide, .036f, deep / 4 - .003f), i * .13f, .1f * i);
            b.Box(0, new(0, tall + .04f, d - .02f), new(wide, .09f, .025f), .6f, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (w - .26f);
                b.Box(0, new(x, tall * .53f, .02f), new(.44f, tall - .15f, deep - .12f), .3f + s * .1f, .2f);
                b.Box(0, new(x, .045f, .02f), new(.46f, .09f, deep - .09f), .5f, .3f);
                for (int i = 0; i < 3; i++)
                {
                    float y = .20f + i * (tall - .24f) / 3;
                    b.Box(0, new(x, y, -d + .070f), new(.39f, (tall - .27f) / 3, .022f), .17f * i, .4f);
                    b.Box(1, new(x, y, -d + .053f), new(.11f, .012f, .014f), 0, 0);
                    for (int e = -1; e <= 1; e += 2) b.Box(1, new(x + e * .05f, y, -d + .058f), new(.012f, .022f, .010f), 0, 0);
                }
            }
            b.Box(0, new(0, tall - .085f, -d + .075f), new(wide - .94f, .09f, .022f), .8f, .2f);
            b.Box(0, new(0, tall * .45f, d - .06f), new(wide - .94f, tall * .5f, .02f), .1f, .5f);
            // A chart under a ruler, the shut log and an ink pot.
            b.Box(2, new(-.12f, tall + .0005f, -.05f), new(.62f, .003f, .46f), 0, 0);
            b.Box(1, new(-.05f, tall + .006f, -.17f), new(.42f, .006f, .032f), 0, 0);
            int k = b.Mark;
            b.Box(2, Vector3.zero, new(.20f, .042f, .285f), 0, 0);
            for (int e = -1; e <= 1; e += 2) b.Box(3, new(0, e * .024f, 0), new(.22f, .006f, .30f), 0, 0);
            b.Box(3, new(-.108f, 0, 0), new(.007f, .05f, .30f), 0, 0);
            b.Turn(k, Quaternion.Euler(0, 14, 0), new(w - .33f, tall + .028f, .02f));
            Turned(b, 1, new(w - .62f, tall - .002f, d - .16f), Quaternion.identity, 14, .035f, 0, .038f, .03f, .020f, .042f, .020f, .055f, .014f, .055f, .014f, .02f, 0, .02f);
            return b.Finish("Keeper's desk", Vector3.one);
        }

        /// <summary>Boarded yard screen, foot at the origin, length along Z. Part 0 wood, 1 iron.</summary>
        internal static Mesh Screen(float length, float tall)
        {
            var b = new Builder(2);
            var chance = new System.Random(41);
            float R(float a, float c) => Mathf.Lerp(a, c, (float)chance.NextDouble());
            for (int i = 0; i < 3; i++)
            {
                float z = (i - 1) * (length * .5f - .07f);
                b.Box(0, new(.035f, tall * .5f - .1f, z), new(.13f, tall + .2f, .13f), .1f * i, .2f);
                b.Box(1, new(.035f, tall + .004f, z), new(.16f, .012f, .16f), .1f, .1f);
            }
            for (int i = 0; i < 3; i++) b.Box(0, new(.02f, .35f + i * (tall - .75f) * .5f, 0), new(.05f, .11f, length - .1f), .3f * i, .1f);
            int boards = Mathf.RoundToInt(length / .17f);
            float pitch = length / boards;
            for (int i = 0; i < boards; i++)
            {
                if (i == 7 || i == 15) continue; // blown out
                float top = tall - R(.02f, .16f) - (i == 8 ? .7f : 0), foot = R(.01f, .06f);
                int k = b.Mark;
                b.Box(0, new(0, (top - foot) * .5f, 0), new(.024f, top - foot, pitch - R(.006f, .02f)), R(0, .9f), R(0, 1));
                b.Turn(k, Quaternion.Euler(R(-.9f, .9f), 0, 0), new(-.018f, foot, -length * .5f + (i + .5f) * pitch));
                for (int r = 0; r < 3; r++) b.Box(1, new(-.032f, .35f + r * (tall - .75f) * .5f, -length * .5f + (i + .5f) * pitch), new(.006f, .014f, .014f), 0, 0);
            }
            int fallen = b.Mark;
            b.Box(0, Vector3.zero, new(.024f, tall - .4f, pitch - .02f), .7f, .2f);
            b.Turn(fallen, Quaternion.Euler(84, 0, 12), new(-.32f, .04f, -.5f));
            return b.Finish("Yard screen", Vector3.one);
        }

        /// <summary>One loose page of the shared sheet, face up at the origin, its foot towards -Z.</summary>
        internal static Mesh Page(int cell, float curl)
        {
            const float w = .22f, h = .3025f;
            const int nx = 6, nz = 8;
            var b = new Builder(1);
            Vector3 At(int i, int j)
            {
                float u = i / (float)nx * 2 - 1, v = j / (float)nz * 2 - 1;
                float lift = curl * (.018f * Mathf.Pow(Mathf.Max(0, u * .7f + v * .7f), 3) + .012f * Mathf.Pow(Mathf.Max(0, -u * .8f - v * .6f), 3)) + .0015f * Mathf.Sin(u * 3 + v * 4) * curl;
                return new(u * w * .5f, .002f + Mathf.Max(0, lift), v * h * .5f);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    Vector3 a = At(i, j), c = At(i + 1, j), d = At(i + 1, j + 1), e = At(i, j + 1);
                    var n = Vector3.Cross(e - a, c - a).normalized;
                    var map = new Rect((cell % 4 + i / (float)nx) * .25f, (1 - cell / 4 + j / (float)nz) * .5f, .25f / nx, .5f / nz);
                    b.Quad(0, a, c, d, e, n, map);
                    var back = Vector3.down * .0006f;
                    b.Quad(0, a + back, c + back, d + back, e + back, -n, new Rect(map.x, map.y, .0005f, .0005f));
                }
            return b.Finish("Loose page", Vector3.one);
        }

        /// <summary>Corked bottle on its side with a rolled page in it, resting at the origin, neck to +X. Part 0 glass, 1 cork, 2 paper.</summary>
        internal static Mesh Bottle()
        {
            var b = new Builder(3);
            Turned(b, 0, new(-.13f, .041f, 0), AlongX, 24, 0, .012f, .030f, .002f, .039f, .006f, .040f, .15f, .034f, .175f, .017f, .20f, .015f, .26f, .019f, .262f, .019f, .275f, .013f, .275f);
            Turned(b, 1, new(.13f, .041f, 0), AlongX, 12, .013f, 0, .014f, .03f, 0, .031f);
            Turned(b, 2, new(-.115f, .036f, 0), AlongX, 16, .010f, .002f, .021f, 0, .022f, .15f, .010f, .148f);
            return b.Finish("Bottle", Vector3.one);
        }

        /// <summary>Square nail, head at the origin, facing +Z.</summary>
        internal static Mesh Nail()
        {
            var b = new Builder(1);
            b.Box(0, new(0, 0, .010f), new(.013f, .013f, .005f), 0, 0);
            b.Box(0, new(0, 0, -.01f), new(.005f, .005f, .04f), 0, 0);
            return b.Finish("Nail", Vector3.one);
        }
        /// <summary>Potbelly stove, .9 tall, foot at the origin, door to -Z. Part 0 iron, 1 embers.</summary>
        internal static Mesh Stove()
        {
            var b = new Builder(2);
            for (int i = 0; i < 4; i++)
            {
                int k = b.Mark;
                b.Box(0, new(0, .07f, .20f), new(.045f, .14f, .05f), .1f, .1f);
                b.Box(0, new(0, .012f, .235f), new(.06f, .024f, .09f), .1f, .1f);
                b.Turn(k, Quaternion.Euler(0, 45 + i * 90, 0), Vector3.zero);
            }
            Turned(b, 0, Vector3.zero, Quaternion.identity, 32, 0, .12f, .20f, .12f, .235f, .14f, .235f, .165f, .20f, .19f, .205f, .23f, .25f, .31f, .275f, .40f, .27f, .50f, .235f, .60f, .20f, .67f, .20f, .70f,
                .245f, .715f, .25f, .74f, .24f, .755f, .20f, .765f, .19f, .80f, .11f, .85f, .078f, .86f, .078f, .95f);
            foreach (float y in new[] { .30f, .52f }) Turned(b, 0, Vector3.zero, Quaternion.identity, 32, y < .4f ? .245f : .262f, y - .012f, y < .4f ? .262f : .278f, y, y < .4f ? .252f : .262f, y + .012f);
            // Fire door standing off the belly, with bars, hinges and a coil handle.
            b.Box(0, new(0, .40f, -.283f), new(.23f, .20f, .020f), .3f, .2f);
            b.Box(1, new(0, .40f, -.2945f), new(.16f, .115f, .004f), 0, 0);
            for (int i = 0; i < 5; i++) b.Box(0, new(-.066f + i * .033f, .40f, -.300f), new(.011f, .125f, .010f), .1f, .1f);
            for (int e = -1; e <= 1; e += 2) b.Box(0, new(-.115f, .40f + e * .065f, -.292f), new(.05f, .025f, .02f), .1f, .1f);
            Turned(b, 0, new(.09f, .40f, -.30f), Quaternion.Euler(-90, 0, 0), 10, .008f, 0, .008f, .035f, .013f, .036f, .013f, .085f, 0, .088f);
            b.Box(0, new(0, .175f, -.235f), new(.20f, .055f, .05f), .5f, .2f);
            b.Box(0, new(0, .115f, -.29f), new(.30f, .014f, .17f), .5f, .2f);
            for (int i = 0; i < 2; i++) Turned(b, 0, new(-.08f + i * .16f, .768f, -.02f), Quaternion.identity, 18, .070f, 0, .070f, .008f, .058f, .010f, 0, .010f);
            return b.Finish("Potbelly stove", Vector3.one);
        }

        /// <summary>Iron-bound sea chest, foot at the origin, lock to -Z. Part 0 planks, 1 iron, 2 blanket.</summary>
        internal static Mesh SeaChest(Vector3 size)
        {
            var b = new Builder(3);
            float x = size.x * .5f, z = size.z * .5f, body = size.y * .60f, crown = size.y * .27f;
            for (int i = 0; i < 4; i++)
            {
                float y = .06f + (i + .5f) * (body - .06f) / 4, tall = (body - .06f) / 4 - .005f;
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(0, new(0, y, s * (z - .025f)), new(size.x - .03f, tall, .035f), i * .15f, .2f + s * .1f);
                    b.Box(0, new(s * (x - .025f), y, 0), new(.035f, tall, size.z - .06f), i * .15f, .5f);
                }
            }
            b.Box(0, new(0, .035f, 0), new(size.x, .07f, size.z), .7f, .1f);
            b.Box(0, new(0, body + .02f, 0), new(size.x, .05f, size.z), .8f, .3f);
            const int staves = 9;
            for (int i = 0; i < staves; i++)
            {
                float a = Mathf.PI * (i + .5f) / staves, wide = Mathf.PI * (z + crown) * .5f / staves;
                int k = b.Mark;
                b.Box(0, Vector3.zero, new(size.x - .02f, .03f, wide), i * .1f, .4f);
                b.Turn(k, Quaternion.Euler(a * Mathf.Rad2Deg - 90, 0, 0), new(0, body + .04f + Mathf.Sin(a) * crown, -Mathf.Cos(a) * (z - .015f)));
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 12; i++)
                {
                    float a = Mathf.PI * (i + .5f) / 12;
                    b.Box(0, new(s * (x - .025f), body + .04f + Mathf.Sin(a) * crown * .5f, -Mathf.Cos(a) * (z - .03f)), new(.03f, Mathf.Sin(a) * crown, Mathf.Abs(Mathf.Sin(a)) * .16f + .03f), .3f, .1f);
                }
                float band = s * x * .62f;
                for (int e = -1; e <= 1; e += 2) b.Box(1, new(band, body * .5f + .01f, e * (z + .002f)), new(.05f, body, .012f), .2f, .1f);
                for (int i = 0; i < 14; i++)
                {
                    float a = Mathf.PI * (i + .5f) / 14;
                    int k = b.Mark;
                    b.Box(1, Vector3.zero, new(.05f, .010f, Mathf.PI * (z + crown) * .5f / 14 + .006f), .2f, .1f);
                    b.Turn(k, Quaternion.Euler(a * Mathf.Rad2Deg - 90, 0, 0), new(band, body + .042f + Mathf.Sin(a) * (crown + .018f), -Mathf.Cos(a) * (z + .004f)));
                }
                var loop = new List<Vector3>();
                for (int i = 0; i <= 10; i++) { float a = i * Mathf.PI / 10; loop.Add(new(s * (x + .012f + Mathf.Sin(a) * .035f), body * .72f - Mathf.Sin(a) * .10f, Mathf.Cos(a) * .11f)); }
                Pipe(b, 1, loop.ToArray(), .012f);
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 2; i++) b.Box(1, new(s * (x - .04f), .07f + i * (body - .10f), e * (z - .002f)), new(.10f, .07f, .010f), .1f, .1f);
            }
            b.Box(1, new(0, body - .02f, -z - .004f), new(.13f, .15f, .016f), .1f, .1f);
            b.Box(1, new(0, body + .05f, -z - .012f), new(.05f, .13f, .014f), .1f, .1f);
            return b.Finish("Sea chest", Vector3.one);
        }

        /// <summary>Iron room key lying flat on the origin, bow to -Z.</summary>
        internal static Mesh RoomKey()
        {
            var b = new Builder(1);
            var bow = new List<Vector3>();
            for (int i = 0; i <= 18; i++) { float a = i * Mathf.PI / 9; bow.Add(new(Mathf.Sin(a) * .026f, .006f, -.062f + Mathf.Cos(a) * .021f)); }
            Pipe(b, 0, bow.ToArray(), .0045f);
            Turned(b, 0, new(0, .006f, -.042f), AlongZ, 12, 0, 0, .008f, 0, .008f, .010f, .0055f, .013f, .0055f, .115f, .007f, .117f, .007f, .124f, 0, .126f);
            b.Box(0, new(.014f, .006f, .066f), new(.022f, .004f, .008f), 0, 0);
            b.Box(0, new(.013f, .006f, .053f), new(.020f, .004f, .009f), 0, 0);
            b.Box(0, new(.021f, .006f, .060f), new(.005f, .004f, .020f), 0, 0);
            return b.Finish("Room key", Vector3.one);
        }

        /// <summary>A door bar in its two iron hooks, centred, facing +Z. Part 0 oak, 1 iron.</summary>
        internal static Mesh DoorBar(float width)
        {
            var b = new Builder(2);
            b.Loft(0, new Vector3[] { new(-width * .5f, 0, 0), new(-width * .2f, .004f, .002f), new(width * .22f, -.003f, 0), new(width * .5f, .002f, .001f) },
                new Vector2[] { new(.056f, .034f), new(.060f, .037f), new(.058f, .036f), new(.053f, .033f) }, Vector3.forward, false, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * (width * .5f - .10f);
                b.Box(1, new(x, -.068f, -.004f), new(.045f, .010f, .096f), 0, 0);
                b.Box(1, new(x, -.030f, .043f), new(.045f, .086f, .009f), 0, .1f);
                b.Box(1, new(x, -.010f, -.050f), new(.070f, .230f, .010f), 0, .2f);
            }
            return b.Finish("Door bar", Vector3.one);
        }

        /// <summary>A crank pin lying along X on a shelf, a ring through its head and a canvas label tied to it. Part 0 iron, 1 label.</summary>
        internal static Mesh ShearPin()
        {
            var b = new Builder(2);
            b.Loft(0, new Vector3[] { new(-.13f, 0, 0), new(-.118f, 0, 0), new(.095f, 0, 0), new(.12f, 0, 0) },
                new Vector2[] { new(.006f, .006f), new(.013f, .013f), new(.013f, .013f), new(.013f, .013f) }, Vector3.up, false, 12);
            b.Loft(0, new Vector3[] { new(.11f, 0, 0), new(.116f, 0, 0), new(.142f, 0, 0), new(.148f, 0, 0) },
                new Vector2[] { new(.018f, .018f), new(.022f, .022f), new(.022f, .022f), new(.018f, .018f) }, Vector3.up, false, 12);
            var ring = new Vector3[13];
            var thick = new Vector2[13];
            for (int i = 0; i < 13; i++)
            {
                float a = i / 12f * Mathf.PI * 2;
                ring[i] = new(.172f + Mathf.Cos(a) * .030f, -.014f, Mathf.Sin(a) * .030f);
                thick[i] = new(.0035f, .0035f);
            }
            b.Loft(0, ring, thick, Vector3.up, false, 6);
            b.Box(1, new(.225f, -.019f, .035f), new(.085f, .003f, .045f), 0, 0);
            return b.Finish("Crank pin", Vector3.one);
        }

        /// <summary>An iron storm shutter hung from its left edge at the origin, facing +Z. Part 0 iron, 1 boards.</summary>
        internal static Mesh StormShutter(float width, float tall)
        {
            var b = new Builder(2);
            float h = tall * .5f;
            for (int s = -1; s <= 1; s += 2) b.Box(0, new(width * .5f, s * (h - .03f), 0), new(width, .06f, .045f), 0, 0);
            b.Box(0, new(.03f, 0, 0), new(.06f, tall, .045f), 0, 0);
            b.Box(0, new(width - .03f, 0, 0), new(.06f, tall, .045f), 0, .1f);
            b.Box(0, new(width * .5f, 0, .012f), new(width, .05f, .03f), 0, .2f);
            int slats = Mathf.Max(3, Mathf.RoundToInt((width - .12f) / .15f));
            float each = (width - .12f) / slats;
            for (int i = 0; i < slats; i++) b.Box(1, new(.06f + each * (i + .5f), 0, (i % 2) * .004f), new(each - .006f, tall - .1f, .022f), i * .11f, i * .07f);
            b.Box(0, new(width - .10f, -.05f, .05f), new(.03f, .16f, .03f), 0, .3f);
            return b.Finish("Storm shutter", Vector3.one);
        }

        /// <summary>Lean-to over the transmitter, foot at the origin, open to -Z. Part 0 wood, 1 iron.</summary>
        internal static Mesh LeanTo()
        {
            var b = new Builder(2);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(0, new(s * .74f, .92f, -.60f), new(.09f, 2.24f, .09f), .1f, .2f);
                b.Box(0, new(s * .74f, .76f, .56f), new(.09f, 1.92f, .09f), .3f, .1f);
                for (int i = 0; i < 6; i++) b.Box(0, new(s * .79f, .92f + (i % 2) * .02f, -.45f + i * .19f), new(.022f, 1.66f - i * .045f, .178f), i * .14f, .4f);
            }
            for (int i = 0; i < 8; i++) b.Box(0, new(-.66f + i * .19f, .84f, .61f), new(.178f, 1.62f + (i % 3) * .02f, .022f), i * .11f, .3f);
            b.Box(0, new(0, .035f, 0), new(1.5f, .07f, 1.2f), .6f, .2f);
            int k = b.Mark;
            for (int i = 0; i < 9; i++) b.Box(0, new(-.84f + i * .21f, 0, 0), new(.205f, .026f, 1.62f), i * .1f, .5f);
            for (int i = 0; i < 2; i++) b.Box(1, new(0, .018f, -.4f + i * .8f), new(1.92f, .008f, .045f), .1f, .1f);
            b.Turn(k, Quaternion.Euler(14, 0, 0), new(0, 1.90f, -.03f));
            return b.Finish("Lean-to", Vector3.one);
        }
    }
}
