using System;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    /// <summary>
    /// Five cast gears and six bearings. Two different trains reach the output on every board, one over the
    /// shaft and one under it, and mixed answers count as long as the last wheel turns the right way.
    /// </summary>
    internal sealed class GearFactory : ArcadeChallenge
    {
        const int Drive = 0, Output = 7, Middle = 6;
        const float Shaft = 58, Tolerance = 3f, TestDuration = 2.3f;
        static readonly int[] Radii = { 34, 41, 49, 58, 68 };
        static readonly Vector2[] Rack = { new(748,72), new(866,98), new(750,164), new(874,214), new(766,290) };
        readonly Vector2[] bearings = new Vector2[Output + 1];
        readonly int[] answer = new int[Output + 1];
        readonly int[] mounted = new int[Output + 1];
        readonly int[] rotation = new int[Output + 1];
        readonly float[] angles = new float[Output + 1], seated = new float[Output + 1];
        readonly int[] propagation = new int[Output + 1];
        int selected = 2, cursor = 1, contacts, failedTests;
        float time, testClock, speed;
        bool testing, jammed, rackFocused, dragging;
        Vector2 pointer, carried;

        internal override int Contact => contacts;
        internal override string PrimaryAction => "Engage drive";
        internal override int Mistakes => failedTests;
        internal override int Score => rotation[Output] != 0 ? 1 : 0;

        internal GearFactory(int seed)
        {
            var dice = new Dice(seed);
            mounted[Drive] = mounted[Output] = (int)Shaft;
            Array.Fill(seated, -9f);
            do
            {
                float y = dice.Range(178, 222);
                bearings[Drive] = new(112, y);
                bearings[Output] = new(dice.Range(484, 540), y + dice.Range(-26, 26));
            }
            while (!Train(dice, 1, 1) || !Train(dice, 4, -1));
        }

        // Three gears that touch end to end and nothing else, bowed above the shaft or below it.
        bool Train(Dice dice, int first, int side)
        {
            for (int attempt = 0; attempt < 500; attempt++)
            {
                int[] pick = dice.Mix(new[] { 0, 1, 2, 3, 4 });
                float a = Radii[pick[0]], b = Radii[pick[1]], c = Radii[pick[2]];
                Vector2 one = bearings[Drive] + Polar(side * dice.Range(12, 78), Shaft + a);
                Vector2 three = bearings[Output] + Polar(180 - side * dice.Range(12, 78), Shaft + c);
                Vector2 span = three - one;
                float gap = span.magnitude, near = a + b, far = b + c;
                if (gap >= near + far - 1 || gap <= a + c + 10) continue;
                float along = (near * near - far * far + gap * gap) / (2 * gap);
                float away = Mathf.Sqrt(Mathf.Max(0, near * near - along * along));
                Vector2 unit = span / gap;
                Vector2 two = one + unit * along + new Vector2(-unit.y, unit.x) * (away * (dice.Next(3) == 0 ? -side : side));
                if (!Fits(one, a) || !Fits(two, b) || !Fits(three, c)) continue;
                if (Close(two, bearings[Drive], b + Shaft) || Close(three, bearings[Drive], c + Shaft) ||
                    Close(one, bearings[Output], a + Shaft) || Close(two, bearings[Output], b + Shaft)) continue;
                bool crowded = false;
                for (int i = 1; i < first; i++)
                    crowded |= Close(one, bearings[i], 38) || Close(two, bearings[i], 38) || Close(three, bearings[i], 38);
                if (crowded) continue;
                bearings[first] = one; bearings[first + 1] = two; bearings[first + 2] = three;
                answer[first] = pick[0]; answer[first + 1] = pick[1]; answer[first + 2] = pick[2];
                return true;
            }
            return false;
        }

        static bool Fits(Vector2 p, float radius) => p.x > 34 + radius && p.x < 672 - radius && p.y > 30 + radius && p.y < 370 - radius;
        static bool Close(Vector2 a, Vector2 b, float reach) => (a - b).sqrMagnitude < (reach + 8) * (reach + 8);

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            // Cast iron follows the hand late.
            carried = Vector2.Lerp(carried, pointer, 1 - Mathf.Exp(-dt * 9));
            if (testing)
            {
                testClock += dt;
                bool reaches = rotation[Output] != 0;
                float load = jammed ? .16f : reaches ? .8f : 1;
                speed = Mathf.MoveTowards(speed, testClock > TestDuration - .5f && !reaches ? 0 : load, dt * (jammed ? 1.6f : .75f));
                float shudder = jammed ? Mathf.Sin(time * 60) * 2 : 0;
                for (int i = 0; i < rotation.Length; i++)
                    if (rotation[i] != 0 && mounted[i] > 0)
                        angles[i] = Mathf.Repeat(angles[i] + rotation[i] * (7200f / mounted[i] * speed * dt + shudder), 360);
                Loop("device.crank.gear", .34f * speed, .6f + .55f * speed);
                if (testClock < (jammed ? .7f : TestDuration)) return;
                testing = false;
                speed = 0;
                Loop("device.crank.gear", 0);
                if (!jammed && rotation[Output] == 1) { Win(); return; }
                failedTests++;
                Cue("device.lock.denied", .34f, .7f);
                Status = jammed ? "The gears bind. Change the loop or remove an extra gear." :
                    rotation[Output] == -1 ? "The output turns backward. Change the number of gears." :
                    "The drive stops early. Look for a gap between the rims.";
                if (jammed) Array.Clear(rotation, 0, rotation.Length);
                return;
            }
            if (step == Vector2Int.zero) return;
            if (rackFocused)
            {
                if (step.x < 0) rackFocused = false;
                else selected = (selected + (step.y != 0 ? step.y : step.x) + Radii.Length) % Radii.Length;
                return;
            }
            int best = 0;
            float score = float.MaxValue;
            for (int i = 1; i <= Middle; i++)
            {
                Vector2 away = bearings[i] - bearings[cursor];
                float ahead = Vector2.Dot(away, step);
                if (i == cursor || ahead < 8) continue;
                float cost = ahead + 2 * Mathf.Abs(away.x * step.y - away.y * step.x);
                if (cost >= score) continue;
                score = cost;
                best = i;
            }
            if (best > 0) cursor = best;
            else if (step.x > 0) rackFocused = true;
        }

        internal override void Act(ChallengeAction action)
        {
            if (testing) return;
            switch (action)
            {
                case ChallengeAction.Select when rackFocused: rackFocused = false; break;
                case ChallengeAction.Select: Mount(cursor); break;
                case ChallengeAction.Remove when mounted[cursor] > 0:
                    mounted[cursor] = 0;
                    contacts++;
                    Status = "Gear lifted off its bearing.";
                    Array.Clear(rotation, 0, rotation.Length);
                    break;
                case ChallengeAction.Test:
                    jammed = !Propagate();
                    testing = true;
                    testClock = speed = 0;
                    Status = "Drive engaged…";
                    Cue("device.fuse.pull", .3f, .7f);
                    break;
            }
        }

        bool InUse(int size) => Array.IndexOf(mounted, size, 1, Middle) >= 0 && size > 0;

        void Mount(int at)
        {
            int size = Radii[selected], from = Array.IndexOf(mounted, size, 1, Middle);
            for (int i = 0; i < mounted.Length; i++)
                if (i != at && i != from && mounted[i] > 0 && Gap(i, at) + Tolerance < mounted[i] + size)
                { Status = "Those gears overlap at this bearing."; Cue("device.lock.denied", .2f, 1.1f); return; }
            if (from > 0) mounted[from] = 0;
            mounted[at] = size;
            seated[at] = time;
            contacts++;
            Array.Clear(rotation, 0, rotation.Length);
            Cue("device.fuse.seat", .38f, 1.1f - size * .008f);
            Status = "Gear seated. Engage the drive when the train is complete.";
        }

        float Gap(int a, int b) => Vector2.Distance(bearings[a], bearings[b]);
        bool Touches(int a, int b, float size) => Mathf.Abs(Gap(a, b) - mounted[a] - size) <= Tolerance;

        bool Propagate()
        {
            Array.Clear(rotation, 0, rotation.Length);
            rotation[Drive] = 1;
            propagation[0] = Drive;
            int count = 1;
            for (int index = 0; index < count; index++)
            {
                int current = propagation[index];
                for (int i = 0; i < mounted.Length; i++)
                {
                    if (i == current || mounted[i] == 0 || !Touches(current, i, mounted[i])) continue;
                    int sign = -rotation[current];
                    if (rotation[i] == -sign) return false;
                    if (rotation[i] == sign) continue;
                    rotation[i] = sign;
                    propagation[count++] = i;
                }
            }
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Counts every way to seat different gears that turns the output forward.</summary>
        internal int Answers(int at = 1, int used = 0)
        {
            if (at > Middle) return Propagate() && rotation[Output] == 1 ? 1 : 0;
            int total = Answers(at + 1, used);
            for (int g = 0; g < Radii.Length; g++)
            {
                if ((used & (1 << g)) != 0) continue;
                bool clear = true;
                for (int i = 0; i < mounted.Length; i++)
                    clear &= i == at || mounted[i] == 0 || Gap(i, at) + Tolerance >= mounted[i] + Radii[g];
                if (!clear) continue;
                mounted[at] = Radii[g];
                total += Answers(at + 1, used | 1 << g);
                mounted[at] = 0;
            }
            return total;
        }

        internal void Solve(bool lower)
        {
            for (int i = lower ? 4 : 1, n = 0; n < 3; i++, n++) { selected = answer[i]; Mount(i); }
            Act(ChallengeAction.Test);
        }
#endif

        internal override void Point(Vector2 p, bool released)
        {
            if (testing) return;
            pointer = p;
            if (!released)
            {
                for (int i = 0; i < Rack.Length; i++)
                    if (Vector2.Distance(p, Rack[i]) <= Radii[i] + 6)
                    { selected = i; rackFocused = dragging = true; carried = Rack[i]; return; }
                for (int i = 1; i <= Middle; i++)
                    if (mounted[i] > 0 && Vector2.Distance(p, bearings[i]) < mounted[i])
                    { selected = Array.IndexOf(Radii, mounted[i]); cursor = i; dragging = true; carried = bearings[i]; return; }
                return;
            }
            dragging = false;
            int at = 0;
            float nearest = 46;
            for (int i = 1; i <= Middle; i++)
            {
                float current = Vector2.Distance(p, bearings[i]);
                if (current >= nearest) continue;
                nearest = current;
                at = i;
            }
            if (at == 0) return;
            bool same = cursor == at && mounted[at] == Radii[selected];
            cursor = at;
            rackFocused = false;
            if (!same) Mount(at);
        }

        internal override void Drag(Vector2 from, Vector2 to) => pointer = to;
        internal override void StopPointer() => dragging = false;

        internal override void Draw(ArcadeBoard board)
        {
            board.Frame(new(.26f,.155f,.076f), new(.18f,.125f,.082f), 32);
            board.Box(new(812,200), new(240,344), Copper, new(.094f,.068f,.048f));
            board.Line(bearings[Drive], bearings[Output], 40, Ink);
            board.Line(bearings[Drive], bearings[Output], 32, new(.27f,.18f,.11f));
            for (float t = .06f; t < 1; t += .11f)
                board.Disc(Vector2.Lerp(bearings[Drive], bearings[Output], t), 3, Ink, 8);
            // The two trains, scribed on the back plate.
            for (int i = 0; i < 2; i++)
            {
                Color scribe = new(.62f,.45f,.27f,.34f);
                int first = 1 + 3 * i;
                board.Line(bearings[Drive], bearings[first], 2, scribe);
                board.Line(bearings[first], bearings[first + 1], 2, scribe);
                board.Line(bearings[first + 1], bearings[first + 2], 2, scribe);
                board.Line(bearings[first + 2], bearings[Output], 2, scribe);
            }
            for (int i = 0; i < bearings.Length; i++)
            {
                var p = bearings[i];
                bool focused = cursor == i && !rackFocused;
                if (mounted[i] == 0)
                {
                    board.Ring(p, 22, 2.5f, focused ? Bone : Copper, 24);
                    board.Disc(p, 13, Brass, 18);
                    board.Disc(p, 6, Ink, 14);
                    if (focused || rackFocused || dragging) Preview(board, i, focused);
                    continue;
                }
                float drop = Mathf.Clamp01((time - seated[i]) / .22f);
                float knock = (1 - drop) * 5 * Mathf.Sin(time * 70);
                Vector2 at = p + new Vector2(knock, (1 - drop) * 9);
                if (testing && jammed && rotation[i] != 0) at += Polar(time * 900 + i * 70, 1.6f);
                board.Gear(at, mounted[i], angles[i], rotation[i] != 0 && (testing || Outcome == ChallengeOutcome.Won) ? Brass : new(.55f,.38f,.22f));
                if (focused) board.Ring(at, mounted[i] + 9, 2, Bone, 40);
            }
            board.Arrow(new(40, bearings[Drive].y), Vector2.right, 14, Brass);
            board.Arrow(new(bearings[Output].x + 92, bearings[Output].y), Vector2.right, 19, rotation[Output] == 1 ? Green : Brass);
            for (int i = 0; i < Rack.Length; i++)
            {
                bool away = InUse(Radii[i]) || dragging && selected == i;
                board.Ring(Rack[i], Radii[i] * .4f, 2, Copper, 20);
                if (!away) board.Gear(Rack[i], Radii[i] - 2, 8, i == selected ? Brass : new(.60f,.44f,.26f));
                if (i == selected) board.Ring(Rack[i], away ? Radii[i] * .4f + 5 : Radii[i] + 5, 2, Bone, 30);
            }
            if (dragging)
            {
                board.Disc(carried + new Vector2(5,-9), Radii[selected], new(0,0,0,.4f), 30);
                board.Gear(carried, Radii[selected], (carried.x - carried.y) * .3f, Brass);
            }
        }

        // The rim of the gear in hand, drawn on an empty bearing. A bright bead shows each rim it would meet.
        void Preview(ArcadeBoard board, int at, bool focused)
        {
            int size = Radii[selected], from = Array.IndexOf(mounted, size, 1, Middle);
            if (!focused) return;
            bool blocked = false;
            for (int i = 0; i < mounted.Length; i++)
            {
                if (mounted[i] == 0 || i == from) continue;
                float gap = Gap(i, at) - mounted[i] - size;
                blocked |= gap < -Tolerance;
                if (Mathf.Abs(gap) > Tolerance) continue;
                var meet = Vector2.MoveTowards(bearings[at], bearings[i], size);
                board.Glow(meet, 20, Green);
                board.Disc(meet, 4, Bone, 10);
            }
            board.Ring(bearings[at], size, 1.8f, blocked ? Red : Brass, 40);
        }
    }
}
