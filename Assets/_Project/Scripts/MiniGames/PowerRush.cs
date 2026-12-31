using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class PowerRush : ArcadeChallenge
    {
        const float LeadIn = 1.5f, PerfectWindow = .14f, GoodWindow = .26f, ScrollSpeed = 127;
        // A crank goes round, so most of a phrase does too: right, down, left, up. Then it turns back on itself.
        readonly int[] pattern = new int[32];
        static readonly int[] LaneOrder = { 2, 3, 1, 0 };
        static readonly Color[] LaneColors = { new(.58f,.79f,.78f), new(.71f,.79f,.57f), new(.91f,.83f,.68f), new(.94f,.66f,.39f) };
        readonly float cadence;
        float time, feedbackUntil, assistSeconds;
        int judgedLane, noteIndex, combo, attempts, points, errors;
        string judgement;
        internal bool Campaign { get; set; }
        internal bool Healthy { get; set; }
        internal bool Assisted { get; set; }
        internal bool UsedAssist => assistSeconds > 0;
        internal int ManualAttempts => attempts;
        internal string TimingCue => Assisted ? "Assisted" :
            time < feedbackUntil ? judgement : "Arrow timing   ·   brass line";
        internal string Source => UsedAssist ? attempts > 0 ? "Mixed" : "Assisted" : attempts > 0 ? "Manual" : "Stored";
        internal string ManualReading => attempts == 0 ? "No manual input" :
            $"{attempts-errors}/{attempts} manual   ·   {50 * points / attempts}% timing";
        internal bool Stroke { get; private set; }
        internal bool Perfect { get; private set; }
        internal float Rotor { get; set; }
        internal float Charge { get; set; }
        internal float WatchProgress { get; set; } = -1f;
        internal float Stamina { get; set; } = 1;
        protected override string LiveStatus => Assisted ? "Assisted cranking" :
            attempts == 0 ? "Match the arrow when it crosses the brass line" : $"{(time < feedbackUntil ? judgement : "Timing line")}   ·   {combo} steady strokes   ·   {50 * points / attempts}% accuracy";
        internal override int Mistakes => errors;
        internal override int Score => points;

        int beat;
        internal PowerRush(float cadence, int seed)
        {
            this.cadence = cadence;
            var dice = new Dice(seed);
            int lane = dice.Next(4), turn = dice.Next(2) == 0 ? 1 : 3, run = dice.Between(4, 6);
            for (int i = 0; i < pattern.Length; i++)
            {
                pattern[i] = lane;
                if (--run > 0) { lane = (lane + turn) % 4; continue; }
                run = dice.Between(3, 7);
                if (dice.Next(3) == 0) lane = (lane + 2) % 4;
                else { turn = 4 - turn; lane = (lane + turn) % 4; }
            }
        }

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            Stroke = false;
            float offset = time - NoteTime(noteIndex);
            // The pawl drops on every beat, one pitch for each quarter of the turn.
            for (; time >= NoteTime(beat); beat++)
                if (!Assisted && time - NoteTime(beat) < .1f)
                    Cue("device.ratchet", Campaign ? .09f : .17f, .82f + .09f * System.Array.IndexOf(LaneOrder, Lane(beat)));
            if (Assisted)
            {
                assistSeconds += dt;
                if (offset > 0) noteIndex++;
                return;
            }
            if (offset > GoodWindow)
            {
                // In the live watch the operator can rest or listen between turns.
                do { if (!Campaign) Judge("Miss", 0); noteIndex++; }
                while (time - NoteTime(noteIndex) > GoodWindow);
            }
            if (step != Vector2Int.zero)
            {
                offset = time - NoteTime(noteIndex);
                if (Mathf.Abs(offset) <= GoodWindow)
                {
                    if (step == Directions[Lane(noteIndex)])
                    {
                        Perfect = Mathf.Abs(offset) <= PerfectWindow;
                        Stroke = true;
                        if (!Campaign) Cue(Perfect ? "device.fuse.seat" : "device.ratchet", .26f, .95f + Mathf.Min(combo, 12) * .025f);
                        Judge(Perfect ? "Perfect" : "Good", Perfect ? 2 : 1);
                    }
                    else Judge("Wrong direction", 0);
                    noteIndex++;
                }
                else Judge("Off beat", 0);
            }
            if (attempts >= 8 && points == 0 && (Campaign ? !UsedAssist : assistSeconds < .5f)) Fail("The dynamo missed eight strokes. Retry or use assisted cranking.");
        }

        void Judge(string text, int value)
        {
            judgedLane = Lane(noteIndex);
            judgement = text;
            feedbackUntil = time + .65f;
            points += value;
            attempts++;
            if(value==0)errors++;
            combo = value == 0 ? 0 : combo + 1;
        }

        float NoteTime(int note) => LeadIn + note * cadence;
        internal Vector2Int Due => Directions[Lane(noteIndex)];
        int Lane(int note) => pattern[note % pattern.Length];
        static float LaneX(int i) => 120 + System.Array.IndexOf(LaneOrder, i) * 105;

        internal override void Draw(ArcadeBoard b)
        {
            b.Frame(new(.13f,.10f,.09f),new(.09f,.15f,.15f), 27);
            for (int i = 0; i < 4; i++)
            {
                float x = LaneX(i);
                b.Box(new(x,199), new(86,337), Copper, new(.072f,.12f,.126f));
                b.Fill(x-40,100-GoodWindow*ScrollSpeed,80,GoodWindow*ScrollSpeed*2,new(.75f,.58f,.28f,.18f));
                b.Fill(x-40,100-PerfectWindow*ScrollSpeed,80,PerfectWindow*ScrollSpeed*2,new(.75f,.58f,.28f,.19f));
                for (int n = 0; n < 7; n++) b.Line(new(x-39,48+n*47),new(x+39,48+n*47),1,new(.5f,.58f,.66f,.36f));
                var p = new Vector2(x,100);
                if (i == judgedLane && time < feedbackUntil)
                {
                    float fade = (feedbackUntil - time) / .65f;
                    Color hit = judgement == "Perfect" ? Bone : judgement == "Good" ? Green : Red;
                    hit.a = fade;
                    b.Glow(p, 52, hit);
                    b.Ring(p, 40 - fade * 14, 4, hit);
                }
                b.Ring(p, 25, 3, LaneColors[i], 16);
                b.Arrow(p, Directions[i], 13, LaneColors[i]);
            }
            b.Line(new(76,100),new(479,100),2,Bone);
            for (int note = noteIndex; note < noteIndex + 7; note++)
            {
                float y = 100 + (NoteTime(note) - time) * ScrollSpeed;
                if (y < 40 || y > 350) continue;
                int lane = Lane(note);
                var p = new Vector2(LaneX(lane), y);
                b.Glow(p, 38, LaneColors[lane]);
                b.Disc(p, 21, new(.075f,.10f,.15f));
                b.Disc(p, 17, LaneColors[lane], 12);
                b.Arrow(p, Directions[lane], 10, Ink);
            }
            if (Campaign)
            {
                DrawInstrument(b);
                return;
            }
            Vector2 hub = new(720,214);
            b.Disc(hub, 127, Ink);
            b.Ring(hub, 124, 4, Copper, 50);
            b.Ring(hub, 97, 1.5f, Brass, 44);
            for (int i = 0; i < 48; i++)
            {
                float angle = 225 - i * 270f / 47;
                b.Line(hub + Polar(angle,110), hub + Polar(angle, 119), i % 4 == 0 ? 4 : 2, i < Charge * 48 ? Green : Copper);
            }
            b.Glow(hub, 104, new(.12f,.96f,.58f, Charge));
            b.Gear(hub, 63, Rotor, Color.Lerp(Copper, Brass, Charge));
            b.Disc(hub, 15, Ink);
            b.Disc(hub, 8, Charge > .35f ? Green : Red);
            b.Box(new(720,55), new(212,13), Copper, Ink);
            b.Fill(616,51,208*Stamina,8,Brass);
        }

        // The handwheel follows the physical handle. The needle reads actual lamp charge.
        void DrawInstrument(ArcadeBoard b)
        {
            Vector2 centre = new(720,210);
            Color patina = new(.28f,.55f,.48f);
            Color enamel = new(.86f,.80f,.65f);
            Color lamp = Healthy ? new(.56f,.85f,.65f) : new(.97f,.43f,.22f);
            b.Disc(centre + Vector2.down*5,151,Ink,64);
            b.Disc(centre,148,Copper,64);
            b.Ring(centre,144,3,Brass,64);
            b.Disc(centre,137,Ink,64);
            b.Disc(centre,128,enamel,64);
            for(int i=0;i<8;i++)
            {
                Vector2 screw=centre+Polar(i*45,140);
                b.Disc(screw,4,Brass,10);
                b.Line(screw-Polar(i*31,3),screw+Polar(i*31,3),1.5f,Ink);
            }
            for(int i=0;i<=40;i++)
            {
                float angle=205-i*5.75f;
                bool major=i%5==0;
                b.Line(centre+Polar(angle,major?98:109),centre+Polar(angle,121),major?3:1.5f,Ink);
                if(i<Charge*40) b.Line(centre+Polar(angle,124),centre+Polar(angle,128),9,patina);
            }
            // A second scale below the dial records earned light time. Unlike
            // the needle, its brass segments hold when the beam goes dark.
            if (WatchProgress >= 0)
                for (int i=0;i<12;i++)
                {
                    float x=617+i*17.5f;
                    b.Fill(x,14,14,11,Copper);
                    float fill=Mathf.Clamp01(WatchProgress*12-i);
                    if (fill>0) b.Fill(x,14,14*fill,11,Brass);
                }
            float reading=205-Mathf.Clamp01(Charge)*230;
            b.Line(centre-Polar(reading,14),centre+Polar(reading,111),5,Ink);
            b.Line(centre+Polar(reading,80),centre+Polar(reading,110),3,new(.71f,.16f,.06f));
            b.Disc(centre,10,Copper);
            b.Disc(centre,5,Brass);
            Vector2 wheel=centre+Vector2.down*72;
            b.Disc(wheel,54,Ink,40);
            b.Ring(wheel,47,5,Copper,40);
            for(int i=0;i<3;i++)b.Line(wheel,wheel+Polar(Rotor+i*120,45),7,Brass);
            b.Disc(wheel,12,patina);
            Vector2 knob=wheel+Polar(Rotor,45);
            b.Disc(knob,10,Ink);
            b.Disc(knob,7,Brass);
            Vector2 pilot=new(883,210);
            b.Disc(pilot,14,Copper);
            b.Glow(pilot,30,lamp);
            b.Disc(pilot,9,lamp);
            b.Box(new(720,43),new(212,12),Copper,Ink);
            b.Fill(616,40,208*Mathf.Clamp01(Stamina),6,Stamina<.2f?Red:Brass);
        }
    }
}
