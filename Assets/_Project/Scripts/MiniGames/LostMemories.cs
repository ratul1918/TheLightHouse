using System;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class LostMemories : ArcadeChallenge
    {
        static readonly int[] Scatter = { 2, 0, 3, 1 };
        static readonly Color Paper = new Color32(181,154,112,255);
        static readonly Color Tape = new Color32(68,44,36,255);
        readonly int[] slots = { -1,-1,-1,-1 };
        int selected = -1, cursor, dragging = -1;
        bool atSlots;
        Vector2 pointer;
        internal Action<int> Inspect { get; set; }
        int contacts;
        internal override int Contact => contacts;
        internal override string PrimaryAction => "Join strips";
        internal override string InspectAction => "Inspect fragment";
        int failedTests;
        internal override int Mistakes => failedTests;
        internal override int Score
        {
            get
            {
                int count = 0;
                for (int i = 0; i < slots.Length; i++) if (slots[i] == i) count++;
                return count;
            }
        }

        static Vector2 Piece(int i, bool target) => new(192 + i*192, target ? 253 : 112);
        int At(int i, bool target) => target ? slots[i] : Array.IndexOf(slots,Scatter[i]) < 0 ? Scatter[i] : -1;

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            if (step.y != 0) atSlots = step.y > 0;
            cursor = Mathf.Clamp(cursor + step.x, 0, slots.Length - 1);
        }

        internal override void Act(ChallengeAction action)
        {
            switch (action)
            {
                case ChallengeAction.Select: Select(cursor,atSlots); break;
                case ChallengeAction.Remove when atSlots:
                    slots[cursor] = -1;
                    contacts++;
                    Status = "Fragment returned to the tray.";
                    break;
                case ChallengeAction.Inspect:
                    int fragment = selected >= 0 ? selected : At(cursor,atSlots);
                    if (fragment >= 0) Inspect?.Invoke(fragment);
                    break;
                case ChallengeAction.Test:
                    if (Score == slots.Length) Win();
                    else
                    {
                        failedTests++;
                        Status = "The splice breaks. Match the torn edge profiles from left to right.";
                    }
                    break;
            }
        }

        void Select(int index, bool target)
        {
            cursor = index;
            atSlots = target;
            if (target && selected >= 0)
            {
                int old = Array.IndexOf(slots,selected);
                if (old >= 0) slots[old] = slots[index];
                slots[index] = selected;
                contacts++;
                selected = -1;
                Status = "Fragment seated. Check its seam with the neighboring strip.";
            }
            else
            {
                selected = At(index,target);
                if (selected >= 0) Status = "Fragment selected. Inspect it or move it into the splicer.";
            }
        }

        internal override void Point(Vector2 p, bool released)
        {
            bool target = p.y >= 184;
            int i = Mathf.RoundToInt((p.x-192)/192);
            if (i < 0 || i >= slots.Length || Mathf.Abs(p.x-Piece(i,target).x) > 88 || Mathf.Abs(p.y-Piece(i,target).y) > 54) return;
            if (!released)
            {
                if (target && selected >= 0) return;
                int piece = At(i,target);
                if (piece >= 0) { dragging = piece; pointer = p; }
                return;
            }
            if (target && dragging >= 0) selected = dragging;
            Select(i,target);
        }

        internal override void Drag(Vector2 from, Vector2 to) => pointer = to;
        internal override void StopPointer() => dragging = -1;

        static float Edge(int index, int step)
        {
            if (index == 0 || index == 4) return 0;
            return Mathf.Sin(step*index*1.55f) * (7 + index*2);
        }

        static void DrawStrip(ArcadeBoard board, Vector2 p, int fragment, bool ghost)
        {
            Color paper = ghost ? new(.87f,.75f,.53f,.84f) : Paper;
            for (int i = 0; i < 9; i++)
            {
                float y = p.y-43+i*9.6f;
                float left = Edge(fragment,i), right = Edge(fragment+1,i);
                board.Fill(p.x-79+left,y,158+right-left,9.9f,paper);
            }
            board.Panel(p.x-62,p.y-22,124,43,Tape,Ink);
            for (int i = 0; i < 7; i++)
            {
                board.Fill(p.x-58+i*18,p.y-33,7,4,Tape);
                board.Fill(p.x-57+i*18,p.y-33,6,1,Bone);
            }
            for (int i = 0; i < 33; i++)
            {
                float x = p.x-60+i*3.75f;
                float amplitude = 3 + 15*Mathf.Abs(Mathf.Sin((fragment*33+i)*.71f)*Mathf.Cos(i*1.27f+fragment));
                board.Line(new(x,p.y-amplitude),new(x,p.y+amplitude),1.8f,Bone);
            }
            for (int i = 0; i < 7; i++) board.Fill(p.x-58+i*18,p.y+29,7,3,Tape);
        }

        internal override void Draw(ArcadeBoard b)
        {
            b.Frame(new(.23f,.13f,.078f),new(.26f,.19f,.128f),23);
            b.Box(new(480,253),new(770,123),Copper,new(.131f,.106f,.089f));
            b.Box(new(480,112),new(770,113),Copper,new(.16f,.116f,.084f));
            for (int i = 0; i < slots.Length; i++)
            {
                foreach (bool target in Rows)
                {
                    var p = Piece(i,target);
                    int placed = At(i,target);
                    Color rim = cursor == i && target == atSlots || placed >= 0 && placed == selected ? Bone : Copper;
                    b.Box(p,new(177,101),rim,Ink);
                    if (placed >= 0) DrawStrip(b,p,placed,false);
                    else if (target) b.Line(p+new Vector2(-55,0),p+new Vector2(55,0),1,Copper);
                }
            }
            for (int i=1;i<slots.Length;i++)
            {
                int left=slots[i-1], right=slots[i];
                if (left<0 || right<0) continue;
                bool match = left+1==right;
                b.Disc(Piece(i,true)+new Vector2(-96,0),6,match ? Green : Red,12);
            }
            if (dragging >= 0) DrawStrip(b,new(Mathf.Clamp(pointer.x,103,857),Mathf.Clamp(pointer.y,65,335)),dragging,true);
        }

        static readonly bool[] Rows = { true, false };
    }
}
