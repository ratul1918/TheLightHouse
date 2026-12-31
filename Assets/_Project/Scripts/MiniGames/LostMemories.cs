using System;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    /// <summary>
    /// Six strips of one sentence. The torn edges narrow it down, but two strips always share the same tear and
    /// some lie the wrong way round, so the last of it can only be settled by listening.
    /// </summary>
    internal sealed class LostMemories : ArcadeChallenge
    {
        internal const int Strips = 6;
        static readonly Color Paper = new Color32(181,154,112,255);
        static readonly Color Tape = new Color32(68,44,36,255);
        readonly int[] tray;
        readonly int[] slots = { -1,-1,-1,-1,-1,-1 };
        readonly int[] tears = new int[Strips + 1];
        readonly bool[] turned = new bool[Strips];
        readonly int twin;
        int selected = -1, cursor, dragging = -1, contacts, failedTests;
        bool atSlots;
        Vector2 pointer;
        /// <summary>Plays strips in order. A strip that lies backward is sent as its complement and runs backward.</summary>
        internal Action<int[]> Inspect { get; set; }
        internal int Playing { get; set; } = -1;
        internal override int Contact => contacts;
        internal override string PrimaryAction => "Join strips";
        internal override string InspectAction => "Listen";
        internal override int Mistakes => failedTests;
        internal override int Score
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Strips; i++) if (slots[i] == i && !turned[i]) count++;
                return count;
            }
        }

        internal LostMemories(int seed)
        {
            var dice = new Dice(seed);
            var shapes = dice.Mix(new[] { 1, 2, 3, 4, 5 });
            for (int i = 1; i < Strips; i++) tears[i] = shapes[i - 1];
            twin = dice.Between(1, 3);
            tears[twin + 1] = tears[twin + 2] = tears[twin];
            tray = new[] { 0, 1, 2, 3, 4, 5 };
            do dice.Mix(tray); while (InOrder());
            var backward = dice.Mix(new[] { 0, 1, 2, 3, 4, 5 });
            turned[backward[0]] = turned[backward[1]] = true;
        }

        bool InOrder()
        {
            int home = 0;
            for (int i = 0; i < Strips; i++) if (tray[i] == i) home++;
            return home > 1;
        }

        static Vector2 Piece(int i, bool target) => new(107 + i * 149.2f, target ? 253 : 112);
        int At(int i, bool target) => target ? slots[i] : Array.IndexOf(slots, tray[i]) < 0 ? tray[i] : -1;

        // The mark on one side of a strip as it lies. A strip turned round shows its tears swapped and upside down.
        int Side(int strip, bool right)
        {
            if (turned[strip]) return -tears[right ? strip : strip + 1];
            return tears[right ? strip + 1 : strip];
        }
        bool Fits(int left, int right) => Side(left, true) != 0 && Side(left, true) == Side(right, false);

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            if (step.y != 0) atSlots = step.y > 0;
            cursor = Mathf.Clamp(cursor + step.x, 0, Strips - 1);
        }

        internal override void Act(ChallengeAction action)
        {
            int here = selected >= 0 ? selected : At(cursor, atSlots);
            switch (action)
            {
                case ChallengeAction.Select: Select(cursor, atSlots); break;
                case ChallengeAction.Rotate when here >= 0:
                    turned[here] = !turned[here];
                    contacts++;
                    Status = "Strip turned round.";
                    break;
                case ChallengeAction.Remove when atSlots && slots[cursor] >= 0:
                    slots[cursor] = -1;
                    contacts++;
                    Status = "Strip returned to the tray.";
                    break;
                case ChallengeAction.Inspect when here >= 0: Listen(here); break;
                case ChallengeAction.Test: Join(); break;
            }
        }

        // A strip in the splicer plays on into whatever is joined after it, so a wrong seam can be heard.
        void Listen(int strip)
        {
            int at = Array.IndexOf(slots, strip), count = 1;
            if (at >= 0) while (at + count < Strips && slots[at + count] >= 0) count++;
            var run = new int[count];
            for (int i = 0; i < count; i++)
            {
                int next = at >= 0 ? slots[at + i] : strip;
                run[i] = turned[next] ? ~next : next;
            }
            Inspect?.Invoke(run);
        }

        void Join()
        {
            if (Score == Strips) { Cue("device.tape.button", .4f, .8f); Win(); return; }
            failedTests++;
            Cue("device.lock.denied", .25f, 1.2f);
            if (Array.IndexOf(slots, -1) >= 0) { Status = "The reel still has a gap."; return; }
            bool seams = true;
            for (int i = 1; i < Strips; i++) seams &= Fits(slots[i - 1], slots[i]);
            Status = seams ? "Every edge fits, but the voice jumps. Listen across the joins." :
                "The splice breaks. A red lamp marks a tear that does not meet.";
        }

        void Select(int index, bool target)
        {
            cursor = index;
            atSlots = target;
            if (target && selected >= 0)
            {
                int old = Array.IndexOf(slots, selected);
                if (old >= 0) slots[old] = slots[index];
                slots[index] = selected;
                contacts++;
                selected = -1;
                Status = "Strip seated. Listen from here to hear it run into the next one.";
            }
            else
            {
                selected = At(index, target);
                if (selected >= 0) Status = "Strip in hand. Listen to it, turn it, or lay it in the splicer.";
            }
        }

        internal override void Point(Vector2 p, bool released)
        {
            bool target = p.y >= 184;
            int i = Mathf.RoundToInt((p.x - 107) / 149.2f);
            if (i < 0 || i >= Strips || Mathf.Abs(p.x - Piece(i,target).x) > 72 || Mathf.Abs(p.y - Piece(i,target).y) > 54) return;
            if (!released)
            {
                if (target && selected >= 0) return;
                int piece = At(i, target);
                if (piece >= 0) { dragging = piece; pointer = p; }
                return;
            }
            if (target && dragging >= 0) selected = dragging;
            Select(i, target);
        }

        internal override void Drag(Vector2 from, Vector2 to) => pointer = to;
        internal override void StopPointer() => dragging = -1;

#if UNITY_EDITOR
        internal void Solve()
        {
            for (int i = 0; i < Strips; i++) { slots[i] = i; turned[i] = false; }
            Act(ChallengeAction.Test);
        }
        /// <summary>How many full orders fit by shape alone.</summary>
        internal int FitsByShape()
        {
            Array.Clear(turned, 0, Strips);
            return Lay(0, 0);
        }
        int Lay(int at, int used)
        {
            if (at == Strips) return tears[slots[Strips - 1] + 1] == 0 ? 1 : 0;
            int total = 0;
            for (int s = 0; s < Strips; s++)
            {
                if ((used & (1 << s)) != 0 || (at == 0 ? tears[s] != 0 : !Fits(slots[at - 1], s))) continue;
                slots[at] = s;
                total += Lay(at + 1, used | 1 << s);
            }
            return total;
        }
#endif

        static float Edge(int tear, int step)
        {
            if (tear == 0) return 0;
            if (tear < 0) return -Edge(-tear, 8 - step);
            return Mathf.Sin(step * tear * 1.55f + tear) * (5 + tear * 1.3f);
        }

        void DrawStrip(ArcadeBoard board, Vector2 p, int strip, bool ghost)
        {
            int left = Side(strip, false), right = Side(strip, true);
            bool heard = Playing == strip;
            Color paper = ghost ? new(.87f,.75f,.53f,.84f) : heard ? Bone : Paper;
            for (int i = 0; i < 9; i++)
            {
                float y = p.y - 43 + i * 9.6f, a = Edge(left, i), z = Edge(right, i);
                board.Fill(p.x - 61 + a, y, 122 + z - a, 9.9f, paper);
                board.Fill(p.x - 61 + a, y, 2, 9.9f, new(.35f,.24f,.14f,.6f));
                board.Fill(p.x + 59 + z, y, 2, 9.9f, new(.35f,.24f,.14f,.6f));
            }
            board.Panel(p.x - 45, p.y - 21, 90, 41, Tape, Ink);
            // Punched along the top edge only. Holes underneath mean the strip lies backward.
            float holes = p.y + (turned[strip] ? -34 : 28);
            for (int i = 0; i < 6; i++) board.Fill(p.x - 44 + i * 17, holes, 8, 5, Tape);
            for (int i = 0; i < 26; i++)
            {
                int n = turned[strip] ? 25 - i : i;
                float x = p.x - 43 + i * 3.45f;
                float height = 2 + 15 * Mathf.Abs(Mathf.Sin((strip * 33 + n) * .71f) * Mathf.Cos(n * 1.27f + strip));
                board.Line(new(x, p.y - height), new(x, p.y + height), 1.7f, heard ? Brass : Bone);
            }
        }

        internal override void Draw(ArcadeBoard b)
        {
            b.Frame(new(.23f,.13f,.078f), new(.26f,.19f,.128f), 23);
            b.Box(new(480,253), new(904,123), Copper, new(.131f,.106f,.089f));
            b.Box(new(480,112), new(904,113), Copper, new(.16f,.116f,.084f));
            for (int i = 0; i < Strips; i++)
            {
                foreach (bool target in Rows)
                {
                    var p = Piece(i, target);
                    int placed = At(i, target);
                    Color rim = cursor == i && target == atSlots || placed >= 0 && placed == selected ? Bone : Copper;
                    b.Box(p, new(143,101), rim, Ink);
                    if (placed >= 0) DrawStrip(b, p, placed, false);
                    else if (target) b.Line(p + new Vector2(-40,0), p + new Vector2(40,0), 1, Copper);
                }
            }
            for (int i = 1; i < Strips; i++)
            {
                if (slots[i-1] < 0 || slots[i] < 0) continue;
                var lamp = Piece(i, true) + new Vector2(-74.6f, 63);
                bool fits = Fits(slots[i-1], slots[i]);
                b.Glow(lamp, 18, fits ? Brass : Red);
                b.Disc(lamp, 6, fits ? Brass : Red, 12);
            }
            if (dragging >= 0) DrawStrip(b, new(Mathf.Clamp(pointer.x,90,870), Mathf.Clamp(pointer.y,65,335)), dragging, true);
        }

        static readonly bool[] Rows = { true, false };
    }
}
