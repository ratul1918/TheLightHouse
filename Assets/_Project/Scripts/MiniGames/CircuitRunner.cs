using System.Collections.Generic;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    /// <summary>
    /// A new nest of wiring each time. Lighting a contact wakes a spark. The first burns along the trail the
    /// keeper leaves, the others take the shortest way to them. No wire is a dead end, so there is always a way round.
    /// </summary>
    internal sealed class CircuitRunner : ArcadeChallenge
    {
        const int Width = 12, Height = 6, Contacts = 3;
        const float Cell = 52, MoveInterval = .12f, TimeLimit = 75, Trial = .04f, Rest = 2.4f;
        sealed class Spark
        {
            internal Vector2Int home, cell, target;
            internal Vector2 shown;
            internal float interval, next, wakes;
            internal int trail;
            internal bool awake;
        }

        // One bit for each of Directions.
        readonly int[,] links = new int[Width, Height];
        readonly bool[,,] powered = new bool[Width, Height, 2];
        readonly Vector2Int[] contacts = new Vector2Int[Contacts];
        readonly Spark[] sparks = { new() { interval = .36f }, new() { interval = .66f }, new() { interval = .86f } };
        readonly List<Vector2Int> trail = new();
        readonly int[,] distance = new int[Width, Height];
        readonly Queue<Vector2Int> pending = new();
        readonly Vector2Int origin, output;
        Vector2Int position;
        Vector2 pulse;
        float time, moveAt, immunityUntil;
        int lit, lives = 3;

        protected override string LiveStatus => $"{Mathf.CeilToInt(TimeLimit - time)}s   ·   {Score}/{Contacts} contacts   ·   {lives} attempts   ·   " +
            (time < immunityUntil ? "Tripped. Start again from the input." : Score == Contacts ? "Output live. Reach the square." :
            sparks[1].awake ? "It is hunting you. Keep moving." : "Follow the copper.");
        internal override int Mistakes => 3 - lives;
        internal override int Score => PopCount(lit);

        // Three hunters on random wiring can box a keeper in. Each board is played through by a careful runner
        // before it is dealt, and one that costs the runner more than a single attempt is dealt again.
        internal static CircuitRunner Deal(int seed)
        {
            for (int draw = 0; ; draw++)
            {
                int candidate = unchecked(seed + draw * 7919);
                var trial = new CircuitRunner(candidate);
                for (int i = 0; i < 1500 && trial.Outcome == ChallengeOutcome.Playing && trial.Mistakes < 2; i++)
                {
                    var (direction, step) = trial.Expert(Trial);
                    trial.Update(Trial, direction, step);
                }
                if (trial.Outcome == ChallengeOutcome.Won || draw == 20) return new CircuitRunner(candidate);
            }
        }

        CircuitRunner(int seed)
        {
            var dice = new Dice(seed);
            Weave(dice);
            origin = new(0, dice.Next(Height));
            output = new(Width - 1, dice.Next(Height));
            int best = -1;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                Vector2Int a = Any(dice), b = Any(dice), c = Any(dice);
                int apart = Mathf.Min(Steps(a, b), Steps(b, c), Steps(a, c));
                apart = Mathf.Min(apart, Steps(origin, a), Steps(origin, b));
                apart = Mathf.Min(apart, Steps(origin, c), Mathf.Min(Steps(output, a), Steps(output, b), Steps(output, c)));
                if (apart <= best) continue;
                best = apart;
                contacts[0] = a; contacts[1] = b; contacts[2] = c;
            }
            sparks[0].home = origin;
            sparks[1].home = Farthest(origin, output);
            sparks[2].home = Farthest(origin, output, sparks[1].home);
            foreach (var spark in sparks) spark.cell = spark.target = spark.home;
            foreach (var spark in sparks) spark.shown = Coordinate(spark.home);
            position = origin;
            pulse = Coordinate(origin);
            trail.Add(origin);
        }

        static Vector2Int Any(Dice dice) => new(dice.Next(Width), dice.Next(Height));
        static Vector2 Coordinate(Vector2Int p) => new(178 + p.x * Cell, 70 + p.y * Cell);
        static bool Inside(Vector2Int p) => p.x >= 0 && p.y >= 0 && p.x < Width && p.y < Height;
        bool Linked(Vector2Int cell, int side) => (links[cell.x, cell.y] & (1 << side)) != 0;

        void Join(Vector2Int cell, int side)
        {
            var other = cell + Directions[side];
            links[cell.x, cell.y] |= 1 << side;
            links[other.x, other.y] |= 1 << ((side + 2) % 4);
        }

        // A depth first walk reaches every cell once. Each end it leaves is then joined to a neighbour.
        void Weave(Dice dice)
        {
            var path = new Stack<Vector2Int>();
            var seen = new bool[Width, Height];
            var sides = new[] { 0, 1, 2, 3 };
            var start = Any(dice);
            seen[start.x, start.y] = true;
            path.Push(start);
            while (path.Count > 0)
            {
                var cell = path.Peek();
                bool moved = false;
                foreach (int side in dice.Mix(sides))
                {
                    var next = cell + Directions[side];
                    if (!Inside(next) || seen[next.x, next.y]) continue;
                    Join(cell, side);
                    seen[next.x, next.y] = moved = true;
                    path.Push(next);
                    break;
                }
                if (!moved) path.Pop();
            }
            for (int extra = -Width * Height; extra < 14; extra++)
            {
                int index = extra + Width * Height;
                var cell = extra < 0 ? new Vector2Int(index % Width, index / Width) : Any(dice);
                if (extra < 0 && PopCount(links[cell.x, cell.y]) > 1) continue;
                foreach (int side in dice.Mix(sides))
                {
                    if (!Inside(cell + Directions[side]) || Linked(cell, side)) continue;
                    Join(cell, side);
                    break;
                }
            }
        }

        // Distances to one cell, over the wires.
        void Measure(Vector2Int from)
        {
            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++) distance[x, y] = int.MaxValue;
            distance[from.x, from.y] = 0;
            pending.Clear();
            pending.Enqueue(from);
            while (pending.TryDequeue(out var cell))
                for (int side = 0; side < 4; side++)
                {
                    var next = cell + Directions[side];
                    if (!Linked(cell, side) || distance[next.x, next.y] != int.MaxValue) continue;
                    distance[next.x, next.y] = distance[cell.x, cell.y] + 1;
                    pending.Enqueue(next);
                }
        }

        int Steps(Vector2Int a, Vector2Int b)
        {
            Measure(a);
            return distance[b.x, b.y];
        }

        // The cell whose shortest way to any of the points is longest.
        Vector2Int Farthest(params Vector2Int[] points)
        {
            var near = new int[Width, Height];
            bool first = true;
            foreach (var point in points)
            {
                Measure(point);
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                        near[x, y] = first ? distance[x, y] : Mathf.Min(near[x, y], distance[x, y]);
                first = false;
            }
            var best = points[0];
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (near[x, y] > near[best.x, best.y]) best = new(x, y);
            return best;
        }

        Vector2Int Toward(Vector2Int from)
        {
            var best = from;
            for (int side = 0; side < 4; side++)
            {
                var next = from + Directions[side];
                if (Linked(from, side) && distance[next.x, next.y] < distance[best.x, best.y]) best = next;
            }
            return best;
        }

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            if (time >= TimeLimit) { Fail("The circuit lost its supply. Try again."); return; }
            if (direction != Vector2.zero && (step != Vector2Int.zero || time >= moveAt))
            {
                int side = System.Array.IndexOf(Directions, step != Vector2Int.zero ? step : MiniGameInput.Cardinal(direction));
                if (side >= 0 && Linked(position, side))
                {
                    var next = position + Directions[side];
                    var low = side < 2 ? position : next;
                    powered[low.x, low.y, side % 2] = true;
                    foreach (var spark in sparks)
                        if (spark.awake && time >= spark.wakes && spark.cell == next) { position = next; Trip(); return; }
                    position = next;
                    trail.Add(next);
                }
                moveAt = time + MoveInterval;
            }
            for (int i = 0; i < Contacts; i++)
            {
                if (position != contacts[i] || (lit & (1 << i)) != 0) continue;
                lit |= 1 << i;
                Cue("device.fuse.live", .34f, .9f + .1f * Score);
                Wake(sparks[Mathf.Min(Score, 2)], .7f);
            }
            if (!sparks[0].awake && trail.Count > 3) Wake(sparks[0], .5f);
            pulse = Vector2.MoveTowards(pulse, Coordinate(position), dt * 760);
            if (Hunt(dt)) return;
            if (position == output && Score == Contacts) { Loop("device.torch.buzz", 0); Win(); }
        }

        void Wake(Spark spark, float delay)
        {
            if (spark.awake) return;
            spark.awake = true;
            spark.trail = 0;
            // A hunter wakes far from the keeper and never camps on the way out.
            if (spark != sparks[0]) spark.home = Farthest(position, output, spark == sparks[1] ? position : sparks[1].cell);
            spark.cell = spark.target = spark.home;
            spark.shown = Coordinate(spark.home);
            spark.next = spark.wakes = time + delay;
        }

        bool Hunt(float dt)
        {
            float nearest = 6;
            bool measured = false;
            foreach (var spark in sparks)
            {
                if (!spark.awake) continue;
                if (time >= spark.next && time >= immunityUntil)
                {
                    spark.next = time + spark.interval;
                    if (spark == sparks[0])
                    {
                        var left = spark.cell;
                        spark.trail = Mathf.Min(spark.trail + 1, trail.Count - 1);
                        spark.cell = trail[spark.trail];
                        spark.target = trail[Mathf.Min(spark.trail + 1, trail.Count - 1)];
                        Burn(left, spark.cell);
                    }
                    else
                    {
                        if (!measured) { Measure(position); measured = true; }
                        var next = Toward(spark.cell);
                        bool taken = System.Array.Exists(sparks, other => other != spark && other.awake && other.cell == next && next != position);
                        if (!taken) spark.cell = next;
                        spark.target = Toward(spark.cell);
                    }
                }
                spark.shown = Vector2.MoveTowards(spark.shown, Coordinate(spark.cell), dt * Cell / spark.interval * 1.7f);
                if (spark.cell == position && time >= immunityUntil && time >= spark.wakes) { Trip(); return Outcome != ChallengeOutcome.Playing; }
                nearest = Mathf.Min(nearest, Vector2.Distance(spark.shown, pulse) / Cell);
            }
            Loop("device.torch.buzz", .16f * Mathf.Clamp01(1.2f - nearest / 5), 1.2f - nearest * .06f);
            return false;
        }

        // The spark that follows puts the light out behind it.
        void Burn(Vector2Int a, Vector2Int b)
        {
            var side = b - a;
            if (side == Vector2Int.zero) return;
            var low = side.x + side.y > 0 ? a : b;
            powered[low.x, low.y, side.x != 0 ? 0 : 1] = false;
        }

        void Trip()
        {
            Cue("device.fuse.fault", .4f);
            if (Bench) Bench.Flicker(.55f);
            if (--lives == 0) { Fail("A spark reached you three times. The board tripped."); return; }
            position = origin;
            trail.Clear();
            trail.Add(origin);
            immunityUntil = time + 1.3f;
            foreach (var spark in sparks)
            {
                bool was = spark.awake;
                spark.awake = false;
                if (was && spark != sparks[0]) Wake(spark, Rest);
            }
        }

        internal override (Vector2, Vector2Int) Expert(float dt)
        {
            if (time < moveAt) return default;
            // Wires near a spark cost more, so the expert goes round rather than through.
            var danger = new float[Width, Height];
            foreach (var spark in sparks)
            {
                if (!spark.awake || spark.wakes > time + .4f) continue;
                Measure(spark.cell);
                for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++)
                    danger[x, y] += distance[x, y] switch { 0 => 400, 1 => 90, 2 => 25, 3 => 6, _ => 0 };
            }
            var cost = new float[Width, Height];
            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++) cost[x, y] = 1e6f;
            if (Score == Contacts) cost[output.x, output.y] = 0;
            for (int i = 0; i < Contacts; i++) if ((lit & (1 << i)) == 0) cost[contacts[i].x, contacts[i].y] = 0;
            for (bool changed = true; changed;)
            {
                changed = false;
                for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++) for (int side = 0; side < 4; side++)
                {
                    var next = new Vector2Int(x, y) + Directions[side];
                    if (!Linked(new(x, y), side)) continue;
                    float through = cost[next.x, next.y] + danger[next.x, next.y] + 1;
                    if (through >= cost[x, y] - .001f) continue;
                    cost[x, y] = through;
                    changed = true;
                }
            }
            int pick = -1;
            float best = float.MaxValue;
            for (int side = 0; side < 4; side++)
            {
                if (!Linked(position, side)) continue;
                var next = position + Directions[side];
                float total = cost[next.x, next.y] + danger[next.x, next.y];
                if (total >= best) continue;
                best = total;
                pick = side;
            }
            if (best < 90) return ((Vector2)Directions[pick], Directions[pick]);
            // Nothing safe leads there yet. Draw the sparks off and look again.
            pick = -1;
            best = danger[position.x, position.y];
            for (int side = 0; side < 4; side++)
            {
                if (!Linked(position, side)) continue;
                var next = position + Directions[side];
                if (danger[next.x, next.y] >= best) continue;
                best = danger[next.x, next.y];
                pick = side;
            }
            return pick < 0 ? default : ((Vector2)Directions[pick], Directions[pick]);
        }
#if UNITY_EDITOR
        internal bool Whole
        {
            get
            {
                Measure(origin);
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                        if (distance[x, y] == int.MaxValue || PopCount(links[x, y]) < 2) return false;
                return contacts[0] != contacts[1] && contacts[1] != contacts[2] && contacts[0] != contacts[2];
            }
        }
#endif

        internal override void Draw(ArcadeBoard board)
        {
            board.Frame(new(.18f,.12f,.08f), new(.074f,.13f,.13f), 24);
            for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
            {
                var cell = new Vector2Int(x, y);
                var p = Coordinate(cell);
                for (int i = 0; i < 2; i++)
                {
                    if (!Linked(cell, i)) continue;
                    var end = Coordinate(cell + Directions[i]);
                    board.Line(p, end, 12, Ink);
                    if (powered[x,y,i])
                    {
                        board.Line(p, end, 17, new(.1f,1,.61f,.14f));
                        board.Line(p, end, 7, Green);
                        board.Line(p, end, 2, Color.white);
                        continue;
                    }
                    bool corroded = (x * 7 + y * 13 + i * 5) % 9 == 0;
                    board.Line(p, end, 7, corroded ? new(.30f,.36f,.29f) : Copper);
                    board.Line(p, end, 2, corroded ? new(.42f,.56f,.46f) : Brass);
                }
                board.Disc(p, 5, Copper, 10);
            }
            for (int i = 0; i < Contacts; i++)
            {
                var lamp = new Vector2(84, 264 - 64 * i);
                bool on = i < Score;
                if (on) board.Glow(lamp, 40, Green);
                board.Ring(lamp, 19, 3, Copper);
                board.Disc(lamp, 13, on ? Green : Ink);
                board.Disc(lamp + new Vector2(-4, 5), 3, new(1,1,1,on ? .7f : .16f), 10);
            }
            board.Arrow(new(865, Coordinate(output).y), Vector2.right, 20, Score == Contacts ? Green : Copper);
            board.Box(Coordinate(origin), new(25, 25), Brass, Ink);
            if (Score == Contacts) board.Glow(Coordinate(output), 54, Green);
            board.Box(Coordinate(output), new(28, 28), Score == Contacts ? Green : Brass, Ink);
            for (int i = 0; i < Contacts; i++)
            {
                var p = Coordinate(contacts[i]);
                bool on = (lit & (1 << i)) != 0;
                board.Glow(p, 39, on ? Green : Brass);
                board.Disc(p, 15, Ink);
                board.Ring(p, 13, 4, on ? Green : Brass, 16);
                board.Disc(p, 5, Bone);
            }
            foreach (var spark in sparks)
            {
                if (!spark.awake) continue;
                float wait = Mathf.Clamp01((spark.next - time) / spark.interval);
                if (spark.target != spark.cell)
                    board.Ring(Coordinate(spark.target), 9 + 6 * wait, 2, new(1,.45f,.3f,.55f), 12);
                if (time < spark.wakes)
                {
                    // Still gathering. It cannot hurt yet, and the closing ring says when it will.
                    board.Ring(spark.shown, 8 + 14 * Mathf.Clamp01(spark.wakes - time), 2, Red, 16);
                    board.Disc(spark.shown, 4, Red, 8);
                    continue;
                }
                board.Glow(spark.shown, 34 + 5 * Mathf.Sin(time * 31), Red);
                for (int i = 0; i < 5; i++)
                {
                    // Short jagged arcs, a new shape several times a second.
                    float turn = i * 72 + Mathf.Floor(time * 17) * 47;
                    var knee = spark.shown + Polar(turn, 11);
                    board.Line(spark.shown, knee, 2.4f, new(1,.72f,.5f));
                    board.Line(knee, knee + Polar(turn + 55 * (i % 2 * 2 - 1), 8), 1.6f, Red);
                }
                board.Disc(spark.shown, 7, Bone, 8);
            }
            board.Glow(pulse, 46, Green);
            if (time < immunityUntil) board.Ring(pulse, 20, 2, Bone);
            board.Disc(pulse, 15 + 3 * Mathf.Sin(time * 10), new(.34f, .93f, .64f, .25f));
            board.Disc(pulse, 8, Green, 16);
            board.Disc(pulse, 3, Bone, 10);
        }
    }
}
