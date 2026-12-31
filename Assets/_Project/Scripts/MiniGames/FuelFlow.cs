using System;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class FuelFlow : ArcadeChallenge
    {
        const int Width = 5, Height = 4;
        const float FlowStep = .24f;
        static readonly int[] Parts = { 5, 3, 7 };
        static readonly Color Amber = new Color32(252, 195, 85, 255);
        readonly int[] type = new int[Width * Height], rotation = new int[Width * Height];
        readonly int[] available = { 0, 0, 1 };
        readonly bool[] blocked = new bool[Width * Height];
        readonly int[] route;
        readonly int Supply, Tank;
        readonly int[] visit = new int[Width * Height], depth = new int[Width * Height];
        int selected, cursor, visitCount, leakCell = -1, leakDirection;
        float flowClock;
        bool testing, connected, rackFocused;
        bool changed = true;

        internal bool ConsumeRedraw()
        {
            bool redraw = changed;
            changed = false;
            return redraw;
        }
        int failedTests;
        internal override int Mistakes => failedTests;
        internal override int Score => connected ? visitCount : 0;
        int contacts;
        internal override int Contact => contacts;
        internal override string PrimaryAction => "Test flow";

        // The hose is laid first and the obstructions around it, so a dry run always exists. The rack holds what
        // that run needs, one spare elbow and a junction that leaks unless its third end is closed.
        internal FuelFlow(int seed)
        {
            Array.Fill(type, -1);
            var dice = new Dice(seed);
            var path = new System.Collections.Generic.List<int>();
            int bends;
            do bends = Lay(dice, path); while (bends < 4 || bends > 6 || path.Count < 7 || path.Count > 11);
            route = path.ToArray();
            Supply = cursor = route[0];
            Tank = route[^1];
            available[1] = bends + 1;
            available[0] = route.Length - bends + dice.Next(2);
            var cells = new int[blocked.Length];
            for (int i = 0; i < cells.Length; i++) cells[i] = i;
            int stones = dice.Between(4, 6);
            foreach (int cell in dice.Mix(cells))
                if (stones > 0 && !path.Contains(cell)) { blocked[cell] = true; stones--; }
        }

        static int Lay(Dice dice, System.Collections.Generic.List<int> path)
        {
            path.Clear();
            int cell = dice.Next(Height) * Width, end = dice.Next(Height) * Width + Width - 1, heading = 0, bends = 0;
            path.Add(cell);
            while (cell != end)
            {
                int chosen = -1;
                foreach (int side in dice.Mix(new[] { 0, 1, 2, 3 }))
                {
                    int x = cell % Width + Directions[side].x, y = cell / Width + Directions[side].y;
                    if (x < 0 || y < 0 || x >= Width || y >= Height || path.Contains(y * Width + x)) continue;
                    chosen = side;
                    cell = y * Width + x;
                    break;
                }
                if (chosen < 0) return 0;
                if (chosen != heading) bends++;
                heading = chosen;
                path.Add(cell);
            }
            return heading == 0 ? bends : bends + 1;
        }

#if UNITY_EDITOR
        internal void Solve()
        {
            int entry = 2;
            for (int i = 0; i < route.Length; i++)
            {
                int exit = 0;
                if (i + 1 < route.Length)
                {
                    int step = route[i + 1] - route[i];
                    exit = step == 1 ? 0 : step == Width ? 1 : step == -1 ? 2 : 3;
                }
                int ports = 1 << entry | 1 << exit;
                selected = ports is 5 or 10 ? 0 : 1;
                cursor = route[i];
                Place(cursor);
                for (int n = 0; n < 4 && Ports(cursor) != ports; n++) Act(ChallengeAction.Rotate);
                entry = (exit + 2) % 4;
            }
            Act(ChallengeAction.Test);
        }
#endif

        static Vector2 Cell(int i) => new(130 + i % Width * 122, 66 + i / Width * 87);
        static Vector2 Rack(int i) => new(825, 287 - i * 87);
        bool Usable(int i) => i >= 0 && i < type.Length && !blocked[i];
        int Ports(int i) => type[i] < 0 ? 0 : ((Parts[type[i]] << rotation[i]) | (Parts[type[i]] >> (4 - rotation[i]))) & 15;

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            if (testing)
            {
                changed = true;
                flowClock += dt;
                bool leaking = leakCell >= 0 && flowClock > (visitCount - 1) * FlowStep;
                Loop("device.pour.stream", leaking ? .12f : .26f, .82f + flowClock * .05f);
                if (leaking) Loop("device.steam", .34f, 1.25f);
                if (flowClock >= (visitCount + 1) * FlowStep + (leakCell >= 0 ? 1.1f : 0))
                {
                    testing = false;
                    Loop("device.pour.stream", 0);
                    Loop("device.steam", 0);
                    if (connected) Win();
                    else
                    {
                        failedTests++;
                        Cue("device.pour.stop", .3f);
                        Status = "Pressure lost. Seal the flashing outlet and test again.";
                    }
                }
                return;
            }
            if (step == Vector2Int.zero) return;
            changed = true;
            if (rackFocused)
            {
                if (step.x < 0) rackFocused = false;
                else if (step.y != 0) selected = Mathf.Clamp(selected - step.y, 0, Parts.Length - 1);
                return;
            }
            int column = cursor % Width + step.x;
            if (column >= Width) { rackFocused = true; return; }
            int row = Mathf.Clamp(cursor / Width + step.y, 0, Height - 1);
            cursor = row * Width + Mathf.Max(0, column);
        }

        internal override void Act(ChallengeAction action)
        {
            if (testing) return;
            changed = true;
            switch (action)
            {
                case ChallengeAction.Test: Test(); return;
                case ChallengeAction.Select when rackFocused: rackFocused = false; return;
                case ChallengeAction.Select: Place(cursor); return;
                case ChallengeAction.Rotate when Usable(cursor) && type[cursor] >= 0:
                    rotation[cursor] = (rotation[cursor] + 1) % 4;
                    contacts++;
                    break;
                case ChallengeAction.Remove when Usable(cursor) && type[cursor] >= 0:
                    available[type[cursor]]++;
                    type[cursor] = -1;
                    contacts++;
                    break;
            }
            HideFlow();
        }

        void HideFlow()
        {
            connected = false;
            visitCount = 0;
            leakCell = -1;
            Status = $"Rack   ·   {available[0]} straight   ·   {available[1]} elbow   ·   {available[2]} junction";
        }

        void Place(int at)
        {
            if (!Usable(at)) { Status = "This section is blocked."; return; }
            if (type[at] == selected) { Act(ChallengeAction.Rotate); return; }
            if (available[selected] == 0) { Status = "No more pipes of this type. Remove or reuse a piece."; return; }
            if (type[at] >= 0) available[type[at]]++;
            type[at] = selected;
            contacts++;
            available[selected]--;
            rotation[at] = 0;
            HideFlow();
        }

        internal override void Point(Vector2 point, bool released)
        {
            if (testing) return;
            changed = true;
            for (int i = 0; i < Parts.Length; i++)
                if (!released && (point - Rack(i)).sqrMagnitude < 40 * 40)
                { selected = i; rackFocused = true; return; }
            if (!released) return;
            for (int i = 0; i < type.Length; i++)
                if (Mathf.Abs(point.x - Cell(i).x) < 58 && Mathf.Abs(point.y - Cell(i).y) < 41)
                {
                    cursor = i;
                    rackFocused = false;
                    Place(i);
                    return;
                }
        }

        void Test()
        {
            Array.Fill(depth, -1);
            visitCount = 0;
            leakCell = -1;
            leakDirection = 2;
            flowClock = 0;
            connected = false;
            testing = true;
            Status = "Pressure test running…";
            if ((Ports(Supply) & 4) == 0) { leakCell = Supply; return; }
            visit[visitCount++] = Supply;
            depth[Supply] = 0;
            for (int head = 0; head < visitCount; head++)
            {
                int cell = visit[head];
                var p = new Vector2Int(cell % Width, cell / Width);
                for (int side = 0; side < 4; side++)
                {
                    if ((Ports(cell) & (1 << side)) == 0) continue;
                    if (cell == Supply && side == 2) continue;
                    if (cell == Tank && side == 0) { connected = true; continue; }
                    var n = p + Directions[side];
                    int next = n.y * Width + n.x;
                    int reverse = 1 << ((side + 2) % 4);
                    if (n.x < 0 || n.x >= Width || !Usable(next) || (Ports(next) & reverse) == 0)
                    {
                        leakCell = cell;
                        leakDirection = side;
                        continue;
                    }
                    if (depth[next] >= 0) continue;
                    depth[next] = depth[cell] + 1;
                    visit[visitCount++] = next;
                }
            }
            connected &= leakCell < 0;
        }

        internal override void Draw(ArcadeBoard board)
        {
            board.Frame(new(.21f,.12f,.07f), new(.15f,.105f,.074f), 29);
            for (int i=0; i<10; i++)
                board.Fill(923,53+30*i,8,23, testing && flowClock > i*FlowStep ? Amber : Copper);
            board.Fill(748, 31, 155, 338, new(.085f,.066f,.047f));
            board.Line(new(30, Cell(Supply).y), Cell(Supply) - new Vector2(56, 0), 24, Copper);
            board.Line(Cell(Tank) + new Vector2(52, 0), new(737, Cell(Tank).y), 24, Copper);
            board.Disc(new(43, Cell(Supply).y), 17, Brass);
            board.Disc(new(721, Cell(Tank).y), 17, connected ? Amber : Brass);
            board.Arrow(new(43, Cell(Supply).y), Vector2.right, 11, Ink);
            board.Arrow(new(721, Cell(Tank).y), Vector2.right, 11, Ink);
            for (int i = 0; i < type.Length; i++)
            {
                var p = Cell(i);
                bool blocked = !Usable(i);
                Color rim = i == cursor && !rackFocused ? Bone : Copper;
                board.Box(p, new(112, 80), rim, blocked ? new(.20f,.12f,.10f) : Ink);
                if (blocked)
                {
                    board.Line(p + new Vector2(-17,-12), p + new Vector2(17,12), 4, Copper);
                    board.Line(p + new Vector2(-17,12), p + new Vector2(17,-12), 4, Copper);
                }
                else DrawPipe(board, p, Ports(i), flowClock, visitCount > 0 ? depth[i] : -1, 61, 44);
            }
            for (int i = 0; i < Parts.Length; i++)
            {
                var p = Rack(i);
                board.Box(p, new(100, 69), i == selected ? Bone : Copper, Ink);
                DrawPipe(board, p, Parts[i], 0, -1, 26, 24);
                for (int k = 0; k < available[i]; k++) board.Disc(p + new Vector2(-36 + 9 * k, -25), 2.7f, Amber, 10);
            }
            if (leakCell >= 0 && flowClock > (visitCount - 1) * FlowStep)
            {
                var d = (Vector2)Directions[leakDirection];
                Vector2 p = Cell(leakCell) + Vector2.Scale(d, new(53, 36));
                board.Ring(p, 14 + 5 * Mathf.Sin(flowClock * 13), 4, Red, 16);
                float spill = flowClock - Mathf.Max(0, visitCount - 1) * FlowStep;
                for (int i = 0; i < 16; i++)
                {
                    // Thrown out by the pressure, then falling.
                    float age = Mathf.Repeat(spill * 1.7f + i * .0625f, 1);
                    if (age > spill * 1.7f) continue;
                    float spread = Mathf.Sin(i * 12.9f) * 46;
                    var drop = p + (d * 58 + new Vector2(-d.y, d.x) * spread) * age + Vector2.down * (120 * age * age);
                    if (drop.y > 24) board.Disc(drop, 4.5f * (1 - age * .6f), new(1,.68f,.24f,1 - age), 8);
                }
            }
        }

        static void DrawPipe(ArcadeBoard board, Vector2 p, int mask, float time, int depth, float width, float height)
        {
            if (mask == 0) return;
            for (int j = 0; j < 4; j++)
            {
                if ((mask & (1 << j)) == 0) continue;
                Vector2 end = p + Vector2.Scale(Directions[j], new(width, height));
                board.Line(p + Vector2.down * 3, end + Vector2.down * 3, 22, Color.black);
                board.Line(p, end, 20, Copper);
                board.Line(p, end, 13, Brass);
                board.Line(p, end, 9, new(.03f,.03f,.03f));
                float travel = (time - depth * FlowStep) / FlowStep;
                if (depth >= 0 && travel > 0)
                {
                    board.Glow(p, 31, new(1,.56f,.12f,.61f));
                    Vector2 reach = Vector2.Lerp(p, end, travel);
                    board.Line(p, reach, 9, new(.80f,.44f,.08f));
                    board.Line(p + Vector2.up * 1.6f, reach + Vector2.up * 1.6f, 4, Amber);
                    // Bubbles run with the fuel and keep running once the pipe is full.
                    for (int k = 0; k < 2; k++)
                    {
                        float along = Mathf.Repeat(time * 1.9f + k * .5f + j * .21f, 1);
                        if (along < travel) board.Disc(Vector2.Lerp(p, end, along), 2.4f, Bone, 8);
                    }
                }
            }
            board.Disc(p, 6, depth >= 0 && time > depth * FlowStep ? Amber : Brass, 12);
        }
    }
}
