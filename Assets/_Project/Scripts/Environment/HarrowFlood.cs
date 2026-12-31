using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    public sealed partial class HarrowDressing
    {
        // The sea comes a little further up each night. Bags at the doors, and what it lifted off the shore.
        void Rise(int act)
        {
            var water = RisingWater.Begin(gameObject, act);
            if (!water) return;
            foreach (var r in FindObjectsByType<MeshRenderer>())
                if (r.name is "Shallow courtyard floodwater" or "Flooded Courtyard Water Surface" || r.name.StartsWith("Churned Seafoam Patch ") || r.name.StartsWith("Foam Ring ")) r.enabled = false;
                // Marks on the ground would show through the water that covers them.
                else if (r.name.StartsWith("Trace of ") && r.bounds.center is var mark && mark.y < water.Level && water.Surface(mark.x, mark.z) > mark.y + .1f) r.enabled = false;

            var sack = Weathered("Sandbag", "forest_ground_04", new(.40f, .345f, .25f));
            int rows = Mathf.Clamp(Mathf.CeilToInt((water.Height + .12f) / HarrowJoinery.BagRise), 1, 8);
            for (int i = 0; i < RisingWater.Porches.Length; i++)
            {
                var porch = RisingWater.Porches[i];
                int seed = i;
                var wall = Set("Sandbags", Build("bags" + i, () => HarrowJoinery.Sandbags(rows, porch.half, porch.reach, RisingWater.Gap, seed)), sack,
                    porch.at + Vector3.up * water.Settings.yard, Quaternion.LookRotation(porch.way));
                if (rows < 3) continue;
                float tall = rows * HarrowJoinery.BagRise;
                void Bar(Vector3 centre, Vector3 size)
                {
                    // One carving obstacle to an object.
                    var part = new GameObject("Bags");
                    part.transform.SetParent(wall, false);
                    var box = part.AddComponent<BoxCollider>();
                    box.center = centre;
                    box.size = size;
                    var cut = part.AddComponent<NavMeshObstacle>();
                    cut.shape = NavMeshObstacleShape.Box;
                    cut.center = centre;
                    cut.size = new(Mathf.Max(.06f, size.x - .3f), size.y, Mathf.Max(.06f, size.z - .3f));
                    cut.carving = true;
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    Bar(new(side * porch.half, tall * .5f, porch.reach * .5f), new(.36f, tall, porch.reach + .3f));
                    float run = porch.half - RisingWater.Gap;
                    Bar(new(side * (RisingWater.Gap + run * .5f), tall * .5f, porch.reach), new(run, tall, .36f));
                }
            }
            Flotsam(act, water);
        }

        void Flotsam(int act, RisingWater water)
        {
            var grey = Weathered("Soaked timber", "wood_planks_grey", new(.17f, .155f, .14f));
            var wood = Weathered("Soaked planks", "weathered_brown_planks", new(.24f, .19f, .15f));
            var iron = Tinted("Prop iron", Finish("Metal063")[0], new(.27f, .255f, .24f), .34f);
            var hand = new System.Random(600 + act);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)hand.NextDouble());
            int count = water.Settings.For(act).flotsam, placed = 0;
            for (int tries = 0; placed < count && tries < count * 40; tries++)
            {
                // Most of it lies in the yard, where the wind has driven it.
                bool yard = placed % 4 != 3;
                float x = yard ? R(-12, 5.2f) : R(-11, 11), z = yard ? R(-18.5f, -10.2f) : R(5.5f, 13);
                float top = water.Surface(x, z);
                var at = new Vector3(x, top, z);
                if (float.IsNegativeInfinity(top) || water.Depth(new(x, water.Settings.yard, z)) < .06f) continue;
                bool shut = Physics.CheckSphere(new(x, Mathf.Max(top, .3f) + .55f, z), .62f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                foreach (var porch in RisingWater.Porches) shut |= (porch.World(0, 1) - at).magnitude < 2.6f;
                if (shut) continue;
                int kind = water.Height < .3f ? 0 : placed % 5;
                int cut = placed % 3;
                var turn = Quaternion.Euler(0, R(0, 360), 0);
                var piece = kind switch
                {
                    1 => Set("Floating barrel", Build("keg", HarrowJoinery.Keg), wood, at, turn * Quaternion.Euler(0, 0, 84)),
                    3 => Set("Floating crate", Build("crate", HarrowJoinery.Crate), wood, at, turn * Quaternion.Euler(9, 0, 6)),
                    _ => Set("Floating board", Build("board" + cut, () => HarrowJoinery.Board(cut)), cut == 1 ? wood : grey, at, turn)
                };
                if (kind == 1) piece.GetComponent<MeshRenderer>().sharedMaterials = new[] { wood, iron };
                var drift = piece.gameObject.AddComponent<Afloat>();
                drift.draught = kind == 1 ? .06f : kind == 3 ? .10f : -.004f;
                drift.turn = R(8, 40);
                drift.reach = kind is 1 or 3 ? .35f : .5f;
                placed++;
            }
        }
    }

    internal static partial class HarrowJoinery
    {
        internal const float BagRise = .135f;

        /// <summary>Courses of sandbags on three sides of a doorway, open in the middle of the front. +Z is out, the wall is at the origin.</summary>
        internal static Mesh Sandbags(int rows, float half, float reach, float gap, int seed)
        {
            var b = new Builder(1);
            var hand = new System.Random(31 + seed);
            float R(float by) => ((float)hand.NextDouble() - .5f) * by;
            void Bag(Vector3 at, float turn)
            {
                int first = b.Mark;
                var spine = new Vector3[9];
                var girth = new Vector2[9];
                for (int i = 0; i < 9; i++)
                {
                    // Drawn shut at both ends.
                    float a = i is 0 or 8 ? (i - 4) / 4f : (i - 4) / 3f * .97f, fat = Mathf.Pow(Mathf.Max(.02f, 1 - Mathf.Pow(Mathf.Abs(a), 3.4f)), .5f);
                    spine[i] = new(a * .285f, .012f * Mathf.Sin(a * 3 + seed), 0);
                    girth[i] = i is 0 or 8 ? new(.012f, .008f) : new(.165f * Mathf.Lerp(.35f, 1, fat), .083f * Mathf.Lerp(.25f, 1, fat));
                }
                b.Loft(0, spine, girth, Vector3.forward, false, 10);
                b.Turn(first, Quaternion.Euler(R(7), turn + R(11), R(7)), at + new Vector3(R(.03f), 0, R(.03f)));
            }
            void Run(Vector3 from, Vector3 to, float turn, int row)
            {
                float length = (to - from).magnitude;
                int n = Mathf.Max(1, Mathf.RoundToInt(length / .53f));
                for (int i = 0; i <= n; i++)
                {
                    float at = (i + (row % 2 == 0 ? 0 : .5f)) / n;
                    if (at > 1.02f) continue;
                    // The top course was never finished.
                    if (row == rows - 1 && row > 1 && hand.NextDouble() < .22) continue;
                    Bag(Vector3.Lerp(from, to, at) + Vector3.up * (row * BagRise + .07f), turn);
                }
            }
            for (int row = 0; row < rows; row++)
                for (int side = -1; side <= 1; side += 2)
                {
                    Run(new(side * half, 0, .22f), new(side * half, 0, reach), 90, row);
                    Run(new(side * half, 0, reach), new(side * (gap + .24f), 0, reach), 0, row);
                    // A second thickness at the foot, where it has to hold.
                    if (row < rows / 2) Run(new(side * (half - .27f), 0, .3f), new(side * (half - .27f), 0, reach - .3f), 90, row);
                }
            // One slid off into the gap and burst.
            if (rows > 2) Bag(new(gap - .28f, .06f, reach - .5f), 40);
            return b.Finish("Sandbags", Vector3.one);
        }

        internal static Mesh Board(int kind)
        {
            var b = new Builder(1);
            float length = 1.1f + kind * .62f;
            b.Box(0, Vector3.zero, new(length, .034f, .17f + .03f * kind), .13f * kind, .1f * kind);
            if (kind == 2)
            {
                b.Box(0, new(-.55f, -.03f, .02f), new(.09f, .04f, .52f), .6f, 0);
                b.Box(0, new(-.1f, 0, .27f), new(1.35f, .034f, .19f), .4f, .3f);
            }
            return b.Finish("Loose board", Vector3.one);
        }

        internal static Mesh Keg()
        {
            var b = new Builder(2);
            b.Lathe(0, new Vector2[] { new(0, -.37f), new(.225f, -.37f), new(.235f, -.40f), new(.255f, -.40f), new(.295f, -.2f), new(.31f, 0), new(.295f, .2f), new(.255f, .40f), new(.235f, .40f), new(.225f, .37f), new(0, .37f) }, 22);
            foreach (float y in new[] { -.33f, -.15f, .15f, .33f })
            {
                float wide = .312f - .33f * y * y;
                b.Lathe(1, new Vector2[] { new(wide - .02f, y - .022f), new(wide + .004f, y - .022f), new(wide + .004f, y + .022f), new(wide - .02f, y + .022f) }, 22);
            }
            return b.Finish("Loose barrel", Vector3.one);
        }

        internal static Mesh Crate()
        {
            var b = new Builder(1);
            for (int i = 0; i < 4; i++)
            {
                float at = -.21f + i * .14f;
                for (int side = -1; side <= 1; side += 2)
                {
                    b.Box(0, new(0, at, side * .28f), new(.62f, .118f, .02f), .1f * i, .2f * i);
                    b.Box(0, new(side * .30f, at, 0), new(.02f, .118f, .54f), .1f * i + .4f, .2f * i);
                }
                if (i != 2) b.Box(0, new(0, .275f, -.21f + i * .14f), new(.64f, .02f, .125f), .2f * i, .1f);
            }
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2) b.Box(0, new(x * .275f, 0, z * .255f), new(.05f, .55f, .05f), .7f, 0);
            b.Box(0, new(0, -.27f, 0), new(.6f, .02f, .55f), .5f, .3f);
            return b.Finish("Loose crate", Vector3.one);
        }
    }
}
