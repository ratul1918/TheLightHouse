using System.Collections.Generic;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class MechanicalLabyrinth : ArcadeChallenge
    {
        const float Pitch = 56, Pull = 620, Friction = 2.3f, Turn = 150, Threshold = .74f;
        static readonly Vector2 Center = new(480,200);
        enum Well { Plain, Start, Catch, Drain, Exit }
        readonly List<Vector2> wells = new();
        readonly List<Well> kinds = new();
        readonly List<(int A, int B)> grooves = new();
        readonly List<int> route = new();
        readonly bool[] caught;
        internal FuelStorageLock Cabinet { get; set; }
        float angle, turning, distance, speed, clock, settledUntil, sinking;
        int chamber, next = -1, lives = 3, wheel;

        // The shackle. Rust holds it at three points and it sinks when nobody is pulling.
        const float Tooth = .31f;
        float lift, strain, grip;
        int teeth;

        internal override string PrimaryAction => Cabinet ? "Pull shackle" : null;
        protected override string LiveStatus => Cabinet
            ? strain > .1f ? "Rusted fast. Keep pulling." : teeth == 0 ? "Wheels aligned   ·   The shackle is heavy" : $"It is giving   ·   {teeth}/3"
            : $"{Score}/3 catches   ·   {lives} balls   ·   " + (chamber == route[^1] && Score < 3 ? "The exit needs all three catches" :
              $"tilt {Mathf.RoundToInt(Mathf.DeltaAngle(0,angle))}°");
        internal override int Contact => Cabinet ? teeth : wheel;
        internal override int Mistakes => 3 - lives;
        internal override int Score
        {
            get
            {
                if (Cabinet) return teeth;
                int total = 0;
                foreach (bool set in caught) if (set) total++;
                return total;
            }
        }

        internal MechanicalLabyrinth(int seed)
        {
            var dice = new Dice(seed);
            var path = new List<Vector2Int>();
            while (!Walk(dice, path)) { }
            var used = new Dictionary<Vector2Int, int>();
            foreach (var cell in path) route.Add(Cut(cell, Well.Plain, used));
            for (int i = 1; i < path.Count; i++) grooves.Add((route[i-1], route[i]));
            kinds[route[0]] = Well.Start;
            kinds[route[^1]] = Well.Exit;
            for (int i = 1; i <= 3; i++) kinds[route[i * (path.Count - 1) / 4]] = Well.Catch;
            // Dead ends beside the way. Three of them have no floor.
            var spots = new int[path.Count - 2];
            for (int i = 0; i < spots.Length; i++) spots[i] = i + 1;
            int branches = 0;
            foreach (int at in dice.Mix(spots))
                foreach (var side in dice.Mix((Vector2Int[])Directions.Clone()))
                {
                    var cell = path[at] + side;
                    if (branches == 5 || !Inside(cell) || used.ContainsKey(cell)) continue;
                    grooves.Add((route[at], Cut(cell, branches < 3 ? Well.Drain : Well.Plain, used)));
                    branches++;
                    break;
                }
            caught = new bool[wells.Count];
            chamber = route[0];
            angle = dice.Next(4) * 90;
            settledUntil = .5f;
        }

        static bool Inside(Vector2Int p) => Mathf.Abs(p.x) <= 2 && Mathf.Abs(p.y) <= 2 && Mathf.Abs(p.x) + Mathf.Abs(p.y) < 4;

        static bool Walk(Dice dice, List<Vector2Int> path)
        {
            path.Clear();
            Vector2Int at;
            do at = new(dice.Between(-2, 2), dice.Between(-2, 2)); while (!Inside(at));
            path.Add(at);
            int length = dice.Between(10, 12), turns = 0;
            while (path.Count < length)
            {
                bool moved = false;
                foreach (var side in dice.Mix((Vector2Int[])Directions.Clone()))
                {
                    var next = at + side;
                    if (!Inside(next) || path.Contains(next)) continue;
                    if (path.Count > 1 && side != at - path[^2]) turns++;
                    path.Add(at = next);
                    moved = true;
                    break;
                }
                if (!moved) return false;
            }
            return turns >= 5;
        }

        int Cut(Vector2Int cell, Well kind, Dictionary<Vector2Int, int> used)
        {
            used[cell] = wells.Count;
            wells.Add((Vector2)cell * Pitch);
            kinds.Add(kind);
            return wells.Count - 1;
        }

        internal override void Act(ChallengeAction action)
        {
            if (Cabinet && action == ChallengeAction.Test) { grip = Mathf.Max(grip, clock + .55f); Cue("device.crank.strain", .22f, .8f); }
        }

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            clock += dt;
            if (Cabinet) { Haul(dt, direction.y); return; }
            turning = Mathf.MoveTowards(turning, -direction.x * Turn, dt * 720);
            angle = Mathf.Repeat(angle + turning * dt, 360);
            wheel = Mathf.FloorToInt(angle / 18f);
            if (sinking > 0)
            {
                if ((sinking -= dt) > 0) return;
                if (--lives == 0) { Fail("The last ball fell into a drain."); return; }
                chamber = route[0];
                settledUntil = clock + .4f;
                return;
            }
            var gravity = Polar(-90 - angle, 1);
            if (next >= 0) Roll(dt, gravity);
            else if (clock >= settledUntil) next = Downhill(gravity);
            Loop("device.mechanism", .16f * Mathf.Clamp01(Mathf.Abs(speed) / 230), .8f + Mathf.Abs(speed) * .0016f);
        }

        void Roll(float dt, Vector2 gravity)
        {
            var slide = (wells[next] - wells[chamber]).normalized;
            speed += (Pull * Vector2.Dot(gravity, slide) - Friction * speed) * dt;
            distance += speed * dt;
            if (distance <= 0) { Rest(.08f); return; }
            if (distance < Pitch) return;
            float carried = distance - Pitch;
            chamber = next;
            if (kinds[chamber] == Well.Catch && !caught[chamber])
            {
                caught[chamber] = true;
                Cue("device.fuse.seat", .36f, 1.15f);
            }
            if (kinds[chamber] == Well.Exit && Score == 3) { Loop("device.mechanism", 0); Win(); return; }
            if (kinds[chamber] == Well.Drain)
            {
                sinking = .55f;
                Cue("device.lock.denied", .3f, .8f);
                Rest(0);
                return;
            }
            // A straight groove carries the ball on. A corner or a fork stops it, and a lip above a drain holds it longer.
            int ahead = Neighbour(chamber, slide), trap = 0, ways = 0;
            foreach (var (a, b) in grooves) if (a == chamber || b == chamber) ways++;
            foreach (var (a, b) in grooves) if ((a == chamber ? kinds[b] : b == chamber ? kinds[a] : Well.Plain) == Well.Drain) trap++;
            if (ahead >= 0 && ways == 2 && Vector2.Dot(gravity, slide) > .2f) { next = ahead; distance = carried; return; }
            Rest(trap > 0 ? .5f : ways > 2 ? .42f : .16f);
            Cue("device.lock.wheel", .16f, 1.3f);
        }

        void Rest(float seconds)
        {
            speed = distance = 0;
            next = -1;
            settledUntil = clock + seconds;
        }

        int Neighbour(int from, Vector2 heading)
        {
            foreach (var (a, b) in grooves)
            {
                int other = a == from ? b : b == from ? a : -1;
                if (other >= 0 && Vector2.Dot((wells[other] - wells[from]).normalized, heading) > .9f) return other;
            }
            return -1;
        }

        int Downhill(Vector2 gravity)
        {
            float best = Threshold;
            int found = -1;
            foreach (var (a, b) in grooves)
            {
                int other = a == chamber ? b : b == chamber ? a : -1;
                if (other < 0) continue;
                float weight = Vector2.Dot(gravity, (wells[other] - wells[chamber]).normalized);
                if (weight <= best) continue;
                best = weight;
                found = other;
            }
            return found;
        }

        void Haul(float dt, float pull)
        {
            if (!Cabinet.MatchesCombination) { Fail("The wheels shifted. Check the service tag."); return; }
            if (clock < grip) pull = 1;
            float held = teeth * Tooth;
            if (pull <= .1f)
            {
                strain = Mathf.MoveTowards(strain, 0, dt * 2);
                lift = Mathf.MoveTowards(lift, held, dt * .3f);
                Loop("device.crank.chain", 0);
                return;
            }
            float stop = (teeth + 1) * Tooth;
            if (lift < stop) lift = Mathf.Min(stop, lift + pull * dt * .62f);
            else
            {
                strain += pull * dt;
                if (strain >= .38f)
                {
                    strain = 0;
                    teeth++;
                    Cue("device.lock.wheel", .5f, .6f);
                    if (Bench && teeth == 2) Bench.Flicker(.3f);
                    if (teeth == 3) { Loop("device.crank.chain", 0); lift = 1; Win(); return; }
                }
            }
            Loop("device.crank.chain", .22f, .55f + strain * .5f);
        }

        internal override void Drag(Vector2 prior, Vector2 current)
        {
            if (Cabinet) { if (current.y > prior.y) grip = Mathf.Max(grip, clock + .16f); return; }
            Vector2 a = prior - Center, b = current - Center;
            if (a.sqrMagnitude < 36 || b.sqrMagnitude < 36) return;
            angle = Mathf.Repeat(angle + Mathf.Clamp(Vector2.SignedAngle(a,b), -9, 9), 360);
        }

        int Onward(int from)
        {
            int at = route.IndexOf(from);
            if (at >= 0) return route[Mathf.Min(at + 1, route.Count - 1)];
            foreach (var (a, b) in grooves) if (b == from) return a;
            return route[0];
        }

        internal override (Vector2, Vector2Int) Expert(float dt)
        {
            int goal = Onward(chamber);
            var heading = wells[goal] - wells[chamber];
            // Finish the groove first, then lean toward the next one.
            if (next == goal && distance > Pitch * .5f && next != route[^1]) heading = wells[Onward(next)] - wells[next];
            float target = -90 - Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg;
            float error = Mathf.DeltaAngle(angle, target);
            return (Mathf.Abs(error) < 4 ? Vector2.zero : new(-Mathf.Clamp(error / 25, -1, 1), 0), default);
        }

        Vector2 World(Vector2 p)
        {
            float a = angle * Mathf.Deg2Rad;
            return Center + new Vector2(p.x*Mathf.Cos(a)-p.y*Mathf.Sin(a),p.x*Mathf.Sin(a)+p.y*Mathf.Cos(a));
        }

        void DrawLock(ArcadeBoard board)
        {
            board.Frame(Copper, Ink, 28);
            float shake = strain > 0 ? Mathf.Sin(clock * 74) * 2.2f * Mathf.Clamp01(strain * 3) : 0;
            float top = 262 + 66 * lift;
            var hook = new Vector2(480 + shake, top);
            for (int i = 0; i < 18; i++)
            {
                Vector2 a = hook + Polar(i * 10, 62), b = hook + Polar(i * 10 + 10, 62);
                board.Line(a, b, 27, Ink);
                board.Line(a, b, 22, new(.48f,.47f,.42f));
                board.Line(a + Vector2.up * 4, b + Vector2.up * 4, 5, new(.74f,.71f,.62f));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                float x = hook.x + 62 * i;
                board.Fill(x - 13, top - 130, 26, 132, Ink);
                board.Panel(x - 11, top - 130, 22, 132, new(.30f,.29f,.26f), new(.48f,.47f,.42f));
                board.Fill(x - 7, top - 130, 4, 130, new(.70f,.67f,.58f,.5f));
                for (int n = 0; n < 7; n++)
                    board.Fill(x - 11 + (n * 5) % 13, top - 26 - n * 15, 8, 6, new(.50f,.24f,.10f,.75f));
            }
            board.Panel(311, 66, 338, 162, new(0,0,0,.45f), new(0,0,0,.2f));
            board.Box(new(480,151), new(326,152), Brass, new(.34f,.22f,.12f));
            board.Panel(323, 206, 314, 14, new(.22f,.14f,.08f), Copper);
            for (int i = 0; i < 4; i++)
            {
                int x = 369 + i * 74;
                board.Box(new(x,144), new(54,104), Copper, Ink);
                for (int k = -2; k <= 2; k++)
                    board.Panel(x - 23, 136 + k * 19, 46, 16, k == 0 ? new(.42f,.33f,.20f) : new(.16f,.13f,.10f), k == 0 ? Brass : new(.28f,.22f,.16f));
                board.Fill(x - 23, 143, 46, 2, Green);
            }
            for (int i = 0; i < 3; i++)
            {
                var lamp = new Vector2(716, 112 + 58 * i);
                if (i < teeth) board.Glow(lamp, 32, Brass);
                board.Ring(lamp, 15, 3, Copper, 20);
                board.Disc(lamp, 10, i < teeth ? Brass : Ink, 16);
                if (i == teeth) board.Fill(lamp.x + 26, lamp.y - 3, 70 * Mathf.Clamp01(strain / .38f), 6, Red);
            }
            board.Arrow(new(238,190), Vector2.up, 40, Brass);
        }

        internal override void Draw(ArcadeBoard board)
        {
            if (Cabinet) { DrawLock(board); return; }
            board.Frame(new(.18f,.10f,.068f), new(.17f,.118f,.078f), 42);
            board.Disc(Center + new Vector2(5,-7), 184, new(0,0,0,.5f), 56);
            board.Disc(Center, 182, Ink, 56);
            board.Disc(Center, 173, Copper, 56);
            board.Glow(Center + Vector2.up * 33, 144, Brass);
            board.Ring(Center, 151, 3, Ink, 64);
            board.Ring(Center, 178, 5, Brass, 56);
            board.Ring(Center, 157, 1, Brass, 56);
            for (int i = 0; i < 36; i++)
                board.Line(Center + Polar(i * 10 + angle, 164), Center + Polar(i * 10 + angle, 172), i % 9 == 0 ? 4 : 1, Bone);
            foreach (var (a, b) in grooves)
            {
                Vector2 p = World(wells[a]), q = World(wells[b]);
                board.Line(p, q, 25, Brass);
                board.Line(p, q, 19, new(.05f,.04f,.03f));
                board.Line(p + Vector2.down * 5, q + Vector2.down * 5, 3, new(.34f,.23f,.13f));
            }
            for (int i = 0; i < wells.Count; i++)
            {
                Vector2 p = World(wells[i]);
                bool open = Score == 3;
                Color rim = kinds[i] switch
                {
                    Well.Catch => caught[i] ? Green : Brass,
                    Well.Exit => open ? Green : Bone,
                    Well.Drain => Red,
                    _ => Copper
                };
                if (kinds[i] == Well.Catch && !caught[i] || kinds[i] == Well.Exit && open) board.Glow(p, 27, rim);
                board.Disc(p, 14, rim, 18);
                board.Disc(p, 10, Ink, 18);
                if (kinds[i] == Well.Exit) board.Ring(p, 5, 2, rim, 12);
                if (kinds[i] == Well.Catch) board.Disc(p, 4, caught[i] ? Green : Copper, 10);
                if (kinds[i] != Well.Drain) continue;
                board.Line(p + new Vector2(-6,-6), p + new Vector2(6,6), 2, Red);
                board.Line(p + new Vector2(-6,6), p + new Vector2(6,-6), 2, Red);
            }
            Vector2 ball = World(next < 0 ? wells[chamber] : Vector2.MoveTowards(wells[chamber], wells[next], distance));
            float size = sinking > 0 ? sinking / .55f : 1;
            board.Glow(ball, 27 * size, Bone);
            board.Disc(ball + Vector2.down * 3, 10 * size, Ink, 18);
            board.Disc(ball, 9 * size, new(.62f,.62f,.60f), 20);
            board.Disc(ball + new Vector2(-1,1.5f), 6.5f * size, Bone, 16);
            board.Disc(ball + new Vector2(-2.5f,3), 2.4f * size, Color.white, 10);
            board.Arrow(new(716,214), Vector2.down, 25, Brass);
            for (int i = 0; i < 3; i++)
            {
                var lamp = new Vector2(236, 250 - i * 49);
                if (i < Score) board.Glow(lamp, 32, Green);
                board.Disc(lamp, 13, Copper, 18);
                board.Disc(lamp, 9, i < Score ? Green : Ink, 16);
            }
        }
    }
}
