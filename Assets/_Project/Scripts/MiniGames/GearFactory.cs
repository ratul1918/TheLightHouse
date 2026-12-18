using System;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class GearFactory : ArcadeChallenge
    {
        const int Drive = 0, Output = 5;
        const float Tolerance = 3f, TestDuration = 1.55f;
        static readonly int[] Radii = { 48, 30, 64 };
        static readonly Vector2[] Bearings = { new(150,200), new(262,200), new(340,200), new(434,200), new(340,310), new(558,200) };
        static readonly Vector2[] Rack = { new(780,284), new(871,184), new(772,115) };
        readonly int[] mounted = { 64, 0, 0, 0, 0, 60 };
        readonly int[] rotation = new int[Bearings.Length];
        readonly float[] angles = new float[Bearings.Length];
        readonly int[] propagation = new int[Bearings.Length];
        int selected, cursor = 1;
        float testClock;
        bool testing, rackFocused;
        int contacts;
        internal override int Contact => contacts;
        internal override string PrimaryAction => "Engage drive";
        int failedTests;
        internal override int Mistakes => failedTests;
        internal override int Score => rotation[Output] != 0 ? 1 : 0;

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            if (testing)
            {
                testClock += dt;
                for (int i = 0; i < rotation.Length; i++)
                    if (rotation[i] != 0) angles[i] = Mathf.Repeat(angles[i] + rotation[i] * 3600f / mounted[i] * dt, 360);
                if (testClock >= TestDuration)
                {
                    testing = false;
                    if (rotation[Output] == 1) Win();
                    else
                    {
                        failedTests++;
                        Status = rotation[Output] == -1 ? "The output turns backward. Change the transmission." :
                        "Drive stops early. Check the pitch marks and bearing gaps.";
                    }
                }
                return;
            }
            if (step == Vector2Int.zero) return;
            if (rackFocused)
            {
                if (step.x < 0) rackFocused = false;
                else selected = Mathf.Clamp(selected - step.y, 0, Radii.Length - 1);
                return;
            }
            if (step.y != 0) cursor = step.y > 0 ? 4 : 2;
            else
            {
                int next = cursor == 4 ? 2 : cursor + step.x;
                if (next > 3) rackFocused = true;
                else cursor = Mathf.Max(1, next);
            }
        }

        internal override void Act(ChallengeAction action)
        {
            if (testing) return;
            switch (action)
            {
                case ChallengeAction.Select when rackFocused: rackFocused = false; break;
                case ChallengeAction.Select: Mount(cursor); break;
                case ChallengeAction.Remove:
                    mounted[cursor] = 0;
                    contacts++;
                    Status = "Gear removed from bearing.";
                    Array.Clear(rotation, 0, rotation.Length);
                    break;
                case ChallengeAction.Test:
                    if (Propagate()) { testing = true; testClock = 0; Status = "Drive engaged…"; }
                    else
                    {
                        failedTests++;
                        Status = "The gears bind. Change the loop or remove an extra gear.";
                    }
                    break;
            }
        }

        void Mount(int at)
        {
            int size = Radii[selected];
            for (int i = 1; i < Output; i++)
                if (i != at && mounted[i] == size)
                { Status = "That gear is already in use. Remove it to move it."; return; }
            for (int i = 0; i < Bearings.Length; i++)
                if (i != at && mounted[i] > 0 && Gap(i, at) + Tolerance < mounted[i] + size)
                { Status = "Those gears overlap at this bearing."; return; }
            mounted[at] = size;
            contacts++;
            Array.Clear(rotation, 0, rotation.Length);
            Status = "Gear seated. Engage the drive when the chain is complete.";
        }

        static float Gap(int a, int b) => Vector2.Distance(Bearings[a], Bearings[b]);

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
                    if (i == current || mounted[i] == 0 || Mathf.Abs(Gap(current, i) - mounted[i] - mounted[current]) > Tolerance) continue;
                    int sign = -rotation[current];
                    if (rotation[i] == -sign) return false;
                    if (rotation[i] == sign) continue;
                    rotation[i] = sign;
                    propagation[count++] = i;
                }
            }
            return true;
        }

        internal override void Point(Vector2 p, bool released)
        {
            if (testing) return;
            if (!released)
            {
                for (int i = 0; i < Rack.Length; i++)
                    if (Vector2.Distance(p, Rack[i]) <= Radii[i] + 7)
                    { selected = i; rackFocused = true; return; }
                return;
            }
            if (Vector2.Distance(p, new(434, 105)) < 32) { Status = "This bearing is seized."; return; }
            int at = -1;
            float distance = 58;
            for (int i = 1; i < Output; i++)
            {
                float current = Vector2.Distance(p, Bearings[i]);
                if (current >= distance) continue;
                distance = current;
                at = i;
            }
            if (at < 0) return;
            cursor = at;
            rackFocused = false;
            Mount(at);
        }

        internal override void Draw(ArcadeBoard board)
        {
            board.Frame(new(.26f,.155f,.076f), new(.18f,.125f,.082f), 32);
            board.Box(new(820,200), new(218,344), Copper, new(.094f,.068f,.048f));
            board.Line(Bearings[Drive], Bearings[Output], 44, Ink);
            board.Line(Bearings[Drive], Bearings[Output], 36, Copper);
            Vector2 seized = new(434,105);
            board.Ring(seized,24,5,Copper);
            board.Line(seized + new Vector2(-15,-15), seized + new Vector2(15,15), 4, Red);
            for (int i = 0; i < Bearings.Length; i++)
            {
                var p = Bearings[i];
                bool focused = cursor == i && !rackFocused;
                board.Ring(p, mounted[i] == 0 ? 27 : mounted[i] + 8, 2.5f, focused ? Bone : Copper, 24);
                if (focused && mounted[i] == 0)
                    board.Ring(p,Radii[selected],1.8f,Brass,36);
                if (mounted[i] > 0) board.Gear(p, mounted[i], angles[i], rotation[i] != 0 ? Brass : Copper);
                else
                {
                    board.Disc(p, 13, Brass, 18);
                    board.Disc(p, 6, Ink, 14);
                }
            }
            board.Arrow(new(65,200), Vector2.right, 19, Brass);
            board.Arrow(new(650,200), Vector2.right, 21, rotation[Output] == 1 ? Green : Brass);
            for (int i = 0; i < Rack.Length; i++)
            {
                board.Ring(Rack[i], Radii[i] + 7, 2, i == selected ? Bone : Copper, 24);
                bool installed = Array.IndexOf(mounted, Radii[i], 1, 4) >= 0;
                if (installed) board.Line(Rack[i]+new Vector2(-9,0),Rack[i]+new Vector2(9,0),3,Copper);
                if (!installed) board.Gear(Rack[i], Radii[i], 8, Brass);
            }
        }
    }
}
