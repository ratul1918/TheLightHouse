using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class SignalEscape : ArcadeChallenge
    {
        enum Kind { Barrier, Wave, Fragment, Relay }
        readonly struct Encounter
        {
            internal readonly float Distance;
            internal readonly int Lane;
            internal readonly Kind Type;
            internal Encounter(float distance, int lane, Kind type) { Distance = distance; Lane = lane; Type = type; }
        }

        const float Speed = 151, PlayerX = 177, LaneSpacing = 96, Receiver = 2850;
        const float MoveInterval = .2f;
        static readonly Encounter[] Route =
        {
            new(340,1,Kind.Barrier), new(500,2,Kind.Fragment), new(675,0,Kind.Wave), new(875,1,Kind.Relay),
            new(1050,1,Kind.Barrier), new(1245,0,Kind.Fragment), new(1410,2,Kind.Wave), new(1615,2,Kind.Relay),
            new(1820,1,Kind.Barrier), new(2020,1,Kind.Fragment), new(2195,0,Kind.Wave), new(2440,0,Kind.Relay),
            new(2625,2,Kind.Barrier)
        };
        internal RadioSignalTracker ReceiverDial { get; set; }
        float stable, distance, time, hurtUntil, moveAt;
        int checks;
        float Lock => ReceiverDial ? Mathf.Clamp01(stable / ReceiverDial.LockSeconds) : 0;
        internal override string PrimaryAction => ReceiverDial ? "Test carrier" : null;

        internal override void Point(Vector2 point, bool released)
        {
            if (ReceiverDial && !released)
                ReceiverDial.Scan(Mathf.InverseLerp(96, 864, point.x) - ReceiverDial.Frequency);
        }
        internal override void Drag(Vector2 from, Vector2 to) => Point(to, false);
        internal override void Act(ChallengeAction action)
        {
            if (!ReceiverDial || action != ChallengeAction.Test || Lock >= 1) return;
            if (++checks >= 3) Fail("No stable carrier. Tune toward the high bars and let the needle settle.");
        }

        void Tune(float dt, Vector2Int step)
        {
            var dial = ReceiverDial;
            dial.Scan((step.x != 0 ? step.x : step.y) * dial.CaptureBand * .15f);
            bool aligned = Mathf.Abs(dial.DialError) < dial.CaptureBand * .1f;
            stable = aligned ? stable + dt : 0;
            if (Lock >= 1) Win();
        }

        void DrawReceiver(ArcadeBoard b)
        {
            b.Frame(new(.11f,.17f,.13f), new(.038f,.13f,.107f), 29);
            var dial = ReceiverDial;
            float carrier = dial.Frequency - dial.DialError;
            for (int i=0; i<=96; i++)
            {
                float x = 96 + 8*i;
                float signal = Mathf.Clamp01(1 - Mathf.Abs(i/96f-carrier) / Mathf.Max(.01f,dial.CaptureBand));
                float noise = Mathf.PerlinNoise(i,time*3)*42;
                b.Fill(x-2,138,4,noise+signal*160,signal>.9f ? Brass : Green);
                b.Fill(x-1,105,2,i%8==0 ? 22 : 9,Bone);
            }
            float needle = 96 + dial.Frequency * 768;
            b.Line(new(needle,96),new(needle,341),4,Brass);
            b.Disc(new(needle,90),9,Brass);
            b.Fill(96,48,768,12,Ink);
            b.Fill(96,48,768*Lock,12,Green);
        }
        float pulse = LaneY(1);
        int lane = 1, encounter, fragments, relays, integrity = 3;
        protected override string LiveStatus => ReceiverDial ? $"Dial {ReceiverDial.Frequency:P1}   ·   {(stable > 0 ? "Hold steady" : "Static")}   ·   Lock {Lock:P0}   ·   Bad tests {checks}/3" : $"{fragments}/3 fragments   ·   {relays}/3 relays   ·   integrity {integrity}";
        internal override int Mistakes => ReceiverDial ? checks : 3 - integrity;
        internal override int Score => ReceiverDial ? Mathf.FloorToInt(Lock * 6) : fragments + relays;

        static float LaneY(int lane) => 104 + lane * LaneSpacing;
        static float EncounterY(Encounter item, float time) => LaneY(item.Lane) + (item.Type == Kind.Wave ? Mathf.Sin(time * 3) * 29 : 0);

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            if (ReceiverDial) { Tune(dt,step); return; }
            if (step.y != 0 || Mathf.Abs(direction.y) > .5f && time >= moveAt)
            {
                lane = Mathf.Clamp(lane + (direction.y > 0 ? 1 : -1), 0, 2);
                moveAt = time + MoveInterval;
            }
            pulse = Mathf.MoveTowards(pulse, LaneY(lane), dt * 620);
            distance += dt * Speed;
            while (encounter < Route.Length && Route[encounter].Distance <= distance)
            {
                var item = Route[encounter++];
                float eventTime = item.Distance / Speed;
                if (Mathf.Abs(pulse - EncounterY(item, eventTime)) > 37)
                {
                    if (item.Type is Kind.Fragment or Kind.Relay)
                    {
                        Fail(item.Type == Kind.Fragment ? "Signal missed. Follow the gold diamond." :
                            "Relay missed. Cross the green gate on its channel.");
                        return;
                    }
                    continue;
                }
                switch (item.Type)
                {
                    case Kind.Fragment: fragments++; break;
                    case Kind.Relay: relays++; break;
                    default:
                        hurtUntil = time + .65f;
                        if (--integrity == 0) { Fail("Interference broke the signal."); return; }
                        break;
                }
            }
            if (distance < Receiver) return;
            if (fragments == 3 && relays == 3) Win();
            else Fail("The receiver needs all three fragments and all three relays.");
        }

        internal override void Draw(ArcadeBoard b)
        {
            if (ReceiverDial) { DrawReceiver(b); return; }
            b.Frame(new(.11f,.17f,.13f), new(.038f,.13f,.107f), 29);
            for (int i = 0; i < 112; i++)
            {
                float phase = (i * 8 + distance * .38f) * .032f;
                float height = 19 + Mathf.Sin(phase) * 9 + Mathf.Sin(phase * 3) * 4;
                b.Fill(32 + i * 8, 33, 7, height, new(.13f,.52f,.39f,.47f));
            }
            b.Glow(new(PlayerX, pulse), 56, time < hurtUntil ? Red : Green);
            b.Fill(40,359,880,3,Copper);
            b.Fill(40,359,880*Mathf.Clamp01(distance/Receiver),3,Green);
            float scroll = distance % 60;
            for (int i = 0; i < 3; i++)
                b.Line(new(25,LaneY(i)), new(936,LaneY(i)), 2, new(.23f,.52f,.39f));
            for (int i = 1; i < 16; i++)
            {
                float x = 29 + i * 60 - scroll;
                if (x >= 30 && x <= 930) b.Line(new(x,42),new(x,353),1,new(.26f,.70f,.49f,.32f));
            }
            for (int i = encounter; i < Route.Length; i++)
            {
                var item = Route[i];
                float x = PlayerX + item.Distance - distance;
                if (x > 896) break;
                Vector2 p = new(x, EncounterY(item,time));
                switch (item.Type)
                {
                    case Kind.Relay:
                        b.Box(p,new(34,68), Green, new(.06f,.22f,.17f));
                        b.Ring(p,10,2,Green,12); break;
                    case Kind.Fragment:
                        b.Glow(p, 41, Brass);
                        b.Box(p,new(28,28),Brass, new(.17f,.24f,.12f));
                        b.Disc(p,7,Bone,4); break;
                    case Kind.Barrier:
                        b.Box(p,new(46,64),Red, new(.25f,.13f,.12f));
                        for (int y = -23; y <= 18; y += 13) b.Line(p + new Vector2(-17,y),p + new Vector2(17,y+8),2,Red);
                        break;
                    default:
                        b.Ring(p,32,2,Red,20);
                        for (int j = -3; j < 3; j++)
                            b.Line(p + new Vector2(j*9,Mathf.Sin(j+time*7)*20),
                                p + new Vector2((j+1)*9,Mathf.Sin(j+1+time*7)*20),3,Red);
                        break;
                }
            }
            float receiverX = PlayerX + Receiver - distance;
            if (receiverX < 895) b.Box(new(receiverX,200),new(53,279),Brass,new(.07f,.25f,.18f));
            for (int i = 1; i < 19; i++)
            {
                Vector2 a = new(PlayerX - i * 6,pulse + Mathf.Sin(i*.7f-time*14)*i*.57f);
                Vector2 z = new(PlayerX - (i-1)*6,pulse + Mathf.Sin((i-1)*.7f-time*14)*(i-1)*.57f);
                b.Line(a,z,3,new(.45f,.94f,.64f,1-i/20f));
            }
            b.Disc(new(PlayerX,pulse),14,time < hurtUntil ? Red : Green);
            b.Disc(new(PlayerX,pulse),5,Bone);
        }
    }
}
