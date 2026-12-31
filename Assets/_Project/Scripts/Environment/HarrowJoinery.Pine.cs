using UnityEngine;

namespace TheLightHouse
{
    internal static partial class HarrowJoinery
    {
        /// <summary>
        /// A shore pine as wood and crown in one frame, foot at the origin, blown towards +X. Kind 0 is an open pine, 1 a close fir,
        /// 2 a torn pine that has lost its lower limbs. The same seed gives the wood and both crowns.
        /// </summary>
        internal static Mesh Pine(int kind, bool wood, bool near)
        {
            var b = new Builder(1);
            var dice = new System.Random(911 + kind * 37);
            float Roll(float low, float high) => Mathf.Lerp(low, high, (float)dice.NextDouble());
            float tall = 4.9f + kind * .4f, lean = kind == 1 ? .3f : .95f;
            Vector3 Stem(float t) => new(lean * t * t + .05f * Mathf.Sin(t * 7 + kind), tall * t, .16f * Mathf.Sin(t * 4.1f + kind * 2) * t);
            float Girth(float t) => Mathf.Lerp(.165f, .012f, Mathf.Pow(t, .8f)) + .11f * Mathf.Exp(-t * 26);

            if (wood)
            {
                Limb(b, Stem, Girth, 14, 10);
                for (int i = 0; i < 5; i++)
                {
                    float turn = i * 72 + Roll(-20, 20), reach = Roll(.34f, .62f);
                    var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
                    Limb(b, t => way * (.09f + reach * t) + Vector3.up * (.17f * (1 - t) * (1 - t) - .09f * t), t => Mathf.Lerp(.075f, .02f, t), 4, 6);
                }
                dice = new System.Random(77 + kind);
                for (int i = 0; i < 11; i++)
                {
                    // Dead snags under the crown, longer on the sheltered side.
                    float at = Roll(.13f, kind == 1 ? .26f : .5f), turn = i * 137.5f + Roll(-25, 25);
                    var way = Quaternion.Euler(0, turn, 0) * Vector3.forward;
                    float reach = Roll(.14f, .5f) * (1 + .5f * way.x), rise = Roll(-.16f, .12f);
                    var from = Stem(at);
                    Limb(b, t => from + way * (reach * t) + Vector3.up * (rise * t * t + .02f * Mathf.Sin(t * 5)), t => Mathf.Lerp(.022f, .006f, t), 3, 5);
                }
                Crown(kind, true, Stem, new System.Random(911 + kind * 37), (from, flat, reach, rise, droop, _) =>
                    Limb(b, t => from + flat * (reach * .8f * t) + Vector3.up * (rise * .8f * t - droop * .64f * t * t), t => Mathf.Lerp(.026f, .005f, t) * (.6f + .4f * reach), 2, 4));
                return b.Finish("Shore pine wood " + kind, Vector3.one);
            }

            var heart = Stem(Mathf.Lerp(Foot(kind), 1, .4f));
            Crown(kind, near, Stem, dice, (from, flat, reach, rise, droop, roll) =>
            {
                Vector3 Spine(float t) => from + flat * (reach * t) + Vector3.up * (rise * t - droop * t * t);
                var across = Vector3.Cross(Vector3.up, flat);
                float full = kind == 1 ? .62f : .72f;
                if (!near)
                {
                    // Far off a limb is one spray, and a second one carries the depth of the crown.
                    Bough(b, Spine(.05f), Spine(1) - Spine(.05f), reach * 1.05f, reach * .85f, roll, 1, heart);
                    Bough(b, Spine(.25f), Spine(1) - Spine(.25f) + across * (roll > 0 ? .5f : -.5f) * reach, reach * .7f, reach * .6f, roll + 65, 1, heart);
                    return;
                }
                // Sprays leave the limb left and right in turn, shorter towards the tip, none of them in one plane.
                Bough(b, Spine(.5f), Spine(1) - Spine(.5f), reach * .62f, reach * full * .8f, roll, 1, heart);
                for (int k = 0; k < 4; k++)
                {
                    float t = .2f + k * .19f, hand = (k & 1) == 0 ? 1 : -1;
                    var out_ = flat * .8f + across * (hand * (1.05f - .5f * t)) + Vector3.up * ((k % 3 - 1) * .24f + .1f);
                    Bough(b, Spine(t), out_.normalized, reach * (.66f - .3f * t), reach * full * (.8f - .3f * t), hand * 26 + roll * .7f, 1, heart);
                }
            });
            // The leader.
            for (int i = 0; i < 3; i++)
                Bough(b, Stem(.84f + i * .045f), Quaternion.Euler(0, 40 + i * 120, 0) * Vector3.forward * .35f + Vector3.up, .62f - i * .06f, .46f, 60 * i, 1, heart);
            return b.Finish((near ? "Shore pine crown " : "Shore pine crown far ") + kind, Vector3.one);
        }

        static float Foot(int kind) => kind switch { 1 => .16f, 2 => .47f, _ => .33f };

        // The limbs of one crown. The wood and the needles both walk this list, so every spray hangs on a real limb.
        static void Crown(int kind, bool near, System.Func<float, Vector3> stem, System.Random dice, System.Action<Vector3, Vector3, float, float, float, float> grow)
        {
            float Roll(float low, float high) => Mathf.Lerp(low, high, (float)dice.NextDouble());
            int limbs = kind switch { 1 => 40, 2 => 25, _ => 31 };
            for (int i = 0; i < limbs; i++)
            {
                float tier = (i + .5f) / limbs, at = Mathf.Lerp(Foot(kind), .95f, Mathf.Pow(tier, .92f));
                var way = Quaternion.Euler(0, i * 137.508f + Roll(-16, 16), 0) * Vector3.forward;
                float spread = kind == 1 ? Mathf.Lerp(1.65f, .42f, tier) : Mathf.Lerp(1.55f, .7f, tier) * (1 - .35f * Mathf.Pow(Mathf.Abs(tier * 2 - .75f), 3));
                // Wind shortens the limbs that face it and drags the others after it.
                float reach = spread * Roll(.72f, 1.2f) * (1 + (kind == 1 ? .1f : .27f) * way.x);
                var pull = Vector3.ProjectOnPlane(way + Vector3.right * (kind == 1 ? .06f : .22f), Vector3.up).normalized;
                float rise = kind == 1 ? Mathf.Lerp(-.18f, .42f, tier) : Mathf.Lerp(.05f, .75f, tier), droop = Mathf.Lerp(.42f, .06f, tier), roll = Roll(-34, 34);
                if (near || i % 3 != 0) grow(stem(at), pull, reach, rise * reach, droop * reach, roll);
            }
        }

        static void Limb(Builder b, System.Func<float, Vector3> along, System.Func<float, float> girth, int steps, int sides)
        {
            Vector3 Rim(int s, int k, out Vector3 way)
            {
                float t = s / (float)steps;
                var run = (along(Mathf.Min(1, t + .02f)) - along(Mathf.Max(0, t - .02f))).normalized;
                var side = Vector3.Cross(run, Mathf.Abs(run.y) > .8f ? Vector3.forward : Vector3.up).normalized;
                float a = k * Mathf.PI * 2 / sides;
                way = side * Mathf.Cos(a) + Vector3.Cross(run, side) * Mathf.Sin(a);
                return along(t) + way * girth(t);
            }
            for (int s = 0; s < steps; s++)
            for (int k = 0; k < sides; k++)
            {
                Vector3 p = Rim(s, k, out var a), q = Rim(s, k + 1, out var c), r = Rim(s + 1, k + 1, out var d), u = Rim(s + 1, k, out var e);
                int m = b.Mark;
                b.Quad(0, p, q, r, u, (a + c + d + e).normalized, new Rect(k / (float)sides, s / (float)steps, 1f / sides, 1f / steps));
                b.Face(m, a, c, d, e);
            }
        }

        // One needled spray: a strip folded along its stalk, so it has a body from below and from the side.
        static void Bough(Builder b, Vector3 from, Vector3 way, float reach, float wide, float roll, int steps, Vector3 heart)
        {
            way = way.normalized;
            var side = Quaternion.AngleAxis(roll, way) * Vector3.Cross(Mathf.Abs(way.y) > .9f ? Vector3.right : Vector3.up, way).normalized;
            var sag = Vector3.Cross(way, side).normalized * (wide * .16f);
            if (sag.y > 0) sag = -sag;
            Vector3 Out(Vector3 at) => (Vector3.Scale(at - heart, new(1, .8f, 1)).normalized + Vector3.up * .25f).normalized;
            for (int s = 0; s < steps; s++)
            {
                float t0 = s / (float)steps, t1 = (s + 1f) / steps;
                Vector3 p = from + way * (reach * t0), q = from + way * (reach * t1);
                for (int half = -1; half <= 1; half += 2)
                {
                    var edge = side * (half * wide * .5f) + sag;
                    int m = b.Mark;
                    b.Quad(0, p, p + edge, q + edge, q, Vector3.up, new Rect(.5f, t0, half * .5f, t1 - t0));
                    b.Face(m, Out(p), Out(p + edge), Out(q + edge), Out(q));
                }
            }
        }
    }
}
