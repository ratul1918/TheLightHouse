using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class PowerRush : ArcadeChallenge
    {
        const float LeadIn = 1.5f, PerfectWindow = .14f, GoodWindow = .26f, ScrollSpeed = 127;
        static readonly int[] Pattern = { 2, 1, 3, 0, 1, 2, 0, 3, 2, 0, 3, 1 };
        static readonly int[] LaneOrder = { 2, 3, 1, 0 };
        static readonly Color[] LaneColors = { new(.45f,.80f,.85f), new(.62f,.85f,.68f), new(.77f,.68f,.98f), new(.94f,.70f,.44f) };
        readonly float cadence;
        float time, feedbackUntil, assistSeconds;
        int judgedLane, noteIndex, combo, attempts, points, errors;
        string judgement;
        internal bool Assisted { get; set; }
        internal bool Stroke { get; private set; }
        internal bool Perfect { get; private set; }
        internal float Rotor { get; set; }
        internal float Charge { get; set; }
        internal float Stamina { get; set; } = 1;
        protected override string LiveStatus => Assisted ? "Assisted cranking" : $"{(time < feedbackUntil ? judgement : "Timing line")}   ·   {combo} steady strokes   ·   {(attempts == 0 ? 100 : 50 * points / attempts)}% accuracy";
        internal override int Mistakes => errors;
        internal override int Score => points;

        internal PowerRush(float cadence) => this.cadence = cadence;

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            Stroke = false;
            float offset = time - NoteTime(noteIndex);
            if (Assisted)
            {
                assistSeconds += dt;
                if (offset > 0) noteIndex++;
                return;
            }
            if (offset > GoodWindow)
            {
                do { Judge("Miss", 0); noteIndex++; }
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
                        Judge(Perfect ? "Perfect" : "Good", Perfect ? 2 : 1);
                    }
                    else Judge("Wrong direction", 0);
                    noteIndex++;
                }
                else Judge("Off beat", 0);
            }
            if (attempts >= 8 && points == 0 && assistSeconds < .5f) Fail("The dynamo missed eight strokes. Retry or use assisted cranking.");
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
        static int Lane(int note) => Pattern[note % Pattern.Length];
        static float LaneX(int i) => 120 + System.Array.IndexOf(LaneOrder, i) * 105;

        internal override void Draw(ArcadeBoard b)
        {
            b.Frame(new(.13f,.10f,.09f),new(.075f,.10f,.15f), 27);
            for (int i = 0; i < 4; i++)
            {
                float x = LaneX(i);
                b.Fill(x-45,100-GoodWindow*ScrollSpeed,90,GoodWindow*ScrollSpeed*2,new(.75f,.58f,.28f,.32f));
                b.Box(new(x,199), new(86,337), new(.24f,.27f,.34f), new(.092f,.114f,.175f));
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
    }
}
