using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    /// <summary>
    /// Tuning by ear. Voices sit under the static and so does something that is not a voice. The dial shows that
    /// a carrier is near. Only the sound, and the shape it draws on the glass, say which kind it is.
    /// </summary>
    internal sealed class SignalEscape : ArcadeChallenge
    {
        const float Reach = .05f, Zone = .012f, HoldSeconds = 1.35f, AnswerSeconds = 1.15f, TimeLimit = 100;
        const string Voice = "A1_MARTA_001";
        static readonly string[] Others = { "DROWNED_WHISPER_01", "CRANE_HUM_01" };
        sealed class Station
        {
            internal float home, phase;
            internal bool voice, found, done;
            internal int mark;
        }

        readonly Station[] stations;
        readonly Dice dice;
        float frequency, speed, held, time, shock, wanted = -1, spoken;
        int integrity = 3, nearest = -1, notch;
        internal RadioSignalTracker ReceiverDial { get; set; }

        internal SignalEscape(int seed)
        {
            dice = new Dice(seed);
            // Seven slots across the band keep the stations apart. Five of them are used.
            var slots = dice.Mix(new[] { 0, 1, 2, 3, 4, 5, 6 });
            stations = new Station[5];
            for (int i = 0; i < stations.Length; i++)
                stations[i] = new Station
                {
                    home = .09f + slots[i] * .136f + dice.Range(-.022f, .022f), phase = dice.Range(0, 6), voice = i < 3, mark = i
                };
            // Start in the dead air of an unused slot.
            frequency = .09f + slots[5] * .136f;
        }

        internal override string PrimaryAction => null;
        internal override int Mistakes => 3 - integrity;
        internal override int Score
        {
            get
            {
                int total = 0;
                foreach (var station in stations)
                    if (station.voice && InPlay(station)) total += (station.found ? 1 : 0) + (station.done ? 1 : 0);
                return total;
            }
        }
        int Traced
        {
            get
            {
                int total = 0;
                foreach (var station in stations) if (station.voice && station.done) total++;
                return total;
            }
        }
        // The cellar receiver has one real carrier and one that is not.
        bool InPlay(Station station) => !ReceiverDial || station.mark is 0 or 3;
        int Needed => ReceiverDial ? 1 : 3;
        internal override int Contact => notch;
        float Lock => nearest < 0 ? 0 : Mathf.Clamp01(held / (stations[nearest].voice ? HoldSeconds : AnswerSeconds));

        protected override string LiveStatus
        {
            get
            {
                string air = time < shock ? "It answered. That was not her." : nearest < 0 ? "Static" :
                    held > .1f ? "Hold still" : "Something is under the static. Listen first.";
                return (ReceiverDial ? "" : $"{Mathf.CeilToInt(TimeLimit - time)}s   ·   {Traced}/3 voices   ·   ") + $"receiver {integrity}/3   ·   {air}";
            }
        }

        float Centre(Station station)
        {
            if (ReceiverDial)
            {
                float carrier = ReceiverDial.Frequency - ReceiverDial.DialError;
                return station.voice ? carrier : Mathf.Repeat(carrier + .22f + station.home * .4f, 1) * .86f + .07f;
            }
            return station.home + .011f * Mathf.Sin(time * .55f + station.phase);
        }

        internal override void Point(Vector2 point, bool released) => wanted = released ? -1 : Mathf.InverseLerp(96, 864, point.x);
        internal override void Drag(Vector2 from, Vector2 to) => Point(to, false);
        internal override void StopPointer() => wanted = -1;

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            if (!ReceiverDial && time >= TimeLimit) { Fail("The battery ran down before the last voice."); return; }
            if (ReceiverDial) frequency = ReceiverDial.Frequency;
            float push = Mathf.Abs(direction.x) > .3f ? Mathf.Sign(direction.x) : 0;
            // A tap nudges. Holding winds the dial up to speed.
            if (step.x != 0) speed = step.x * .035f;
            speed = Mathf.MoveTowards(speed, push * .30f, dt * (push == 0 ? 1.4f : .22f));
            float move = speed * dt;
            if (wanted >= 0) move = Mathf.Clamp(wanted - frequency, -.55f * dt, .55f * dt);
            if (move != 0)
            {
                float before = frequency;
                frequency = Mathf.Clamp01(frequency + move);
                if (ReceiverDial) ReceiverDial.Scan(frequency - before);
                notch = Mathf.FloorToInt(frequency * 48);
            }
            Listen(dt);
        }

        void Listen(float dt)
        {
            int previous = nearest;
            nearest = -1;
            float strength = 0;
            for (int i = 0; i < stations.Length; i++)
            {
                if (stations[i].done || !InPlay(stations[i])) continue;
                float level = 1 - Mathf.Abs(frequency - Centre(stations[i])) / Reach;
                if (level <= strength) continue;
                strength = level;
                nearest = i;
            }
            if (nearest != previous) held = 0;
            float quiet = time < shock ? 0 : Mathf.SmoothStep(0, 1, strength);
            if (!ReceiverDial) Loop("device.static", Mathf.Lerp(.26f, .05f, quiet), Mathf.Lerp(.8f, 1.1f, quiet));
            if (Bench)
            {
                bool voice = nearest >= 0 && stations[nearest].voice;
                Bench.Voice(Voice, voice ? quiet * .75f : 0);
                for (int i = 0; i < Others.Length; i++)
                    Bench.Voice(Others[i], nearest >= 0 && !voice && nearest % 2 == i ? quiet * .8f : 0, .82f);
            }
            if (nearest < 0) return;
            var station = stations[nearest];
            float error = Mathf.Abs(frequency - Centre(station));
            if (station.voice && error < Zone * 1.6f) station.found = true;
            held = error < Zone ? held + dt : Mathf.Max(0, held - dt * 2);
            if (Lock < 1) return;
            held = 0;
            if (station.voice)
            {
                station.done = true;
                Cue("device.fuse.live", .34f, 1.1f);
                if (Traced == Needed) { Quiet(); Win(); }
                return;
            }
            // Whatever it is has noticed the receiver. It moves along the band.
            integrity--;
            shock = time + 1.1f;
            Cue(station.mark % 2 == 0 ? "drowned.warn.1" : "crane.inhale", .5f, .9f);
            if (Bench) Bench.Flicker(1.1f);
            station.phase += 2;
            if (!ReceiverDial)
            {
                station.home = Mathf.Repeat(station.home + .34f + dice.Range(0, .2f), .86f) + .07f;
                foreach (var other in stations)
                    if (other != station && !other.done && Mathf.Abs(other.home - station.home) < .09f)
                        station.home = Mathf.Repeat(other.home + .1f, .86f) + .07f;
            }
            if (integrity == 0) { Quiet(); Fail("Something is on the line with you. The receiver shut itself off."); }
        }

        void Quiet()
        {
            if (Bench) Bench.Hush();
        }

        internal override (Vector2, Vector2Int) Expert(float dt)
        {
            float best = 2;
            foreach (var station in stations)
                if (station.voice && !station.done && InPlay(station) && Mathf.Abs(Centre(station) - frequency) < Mathf.Abs(best - frequency))
                    best = Centre(station);
            wanted = Mathf.Clamp01(best);
            return default;
        }

        internal override void Draw(ArcadeBoard b)
        {
            b.Frame(new(.11f,.17f,.13f), new(.038f,.13f,.107f), 29);
            float level = nearest < 0 || time < shock ? 0 : Mathf.Clamp01(1 - Mathf.Abs(frequency - Centre(stations[nearest])) / Reach);
            bool voice = nearest >= 0 && stations[nearest].voice;
            Scope(b, level, voice);
            Eye(b, new(806,236), level);
            // The band. Nothing on it gives a station away until it has been traced.
            b.Panel(84, 84, 792, 46, new(.12f,.10f,.06f), new(.23f,.19f,.11f));
            for (int i = 0; i <= 96; i++)
                b.Fill(96 + 8 * i - 1, 92, i % 8 == 0 ? 2 : 1, i % 8 == 0 ? 24 : i % 4 == 0 ? 15 : 8, new(.91f,.85f,.68f,.75f));
            foreach (var station in stations)
                if (station.done && !ReceiverDial)
                {
                    float x = 96 + Centre(station) * 768;
                    b.Glow(new(x,107), 26, Green);
                    b.Fill(x - 2, 88, 4, 38, Green);
                }
            float needle = 96 + frequency * 768;
            b.Fill(needle - 5, 78, 10, 58, new(0,0,0,.35f));
            b.Fill(needle - 2, 76, 4, 62, time < shock ? Red : Brass);
            b.Disc(new(needle,72), 8, Brass, 16);
            b.Box(new(480,48), new(772,13), Copper, Ink);
            b.Fill(96, 44, 768 * Lock, 8, nearest >= 0 && Lock > 0 ? Brass : Green);
            for (int i = 0; i < Needed; i++)
            {
                var lamp = new Vector2(66, 312 - 48 * i);
                bool on = i < Traced;
                if (on) b.Glow(lamp, 34, Green);
                b.Ring(lamp, 14, 3, Copper, 20);
                b.Disc(lamp, 10, on ? Green : Ink, 16);
            }
            for (int i = 0; i < 3; i++) b.Fill(700 + 26 * i, 150, 20, 9, i < integrity ? Brass : new(.25f,.1f,.08f));
        }

        // Speech breaks into quick uneven bursts. The other thing swells and sinks like a chest.
        void Scope(ArcadeBoard b, float level, bool voice)
        {
            b.Box(new(384,246), new(560,196), Copper, new(.02f,.07f,.055f));
            for (int x = 1; x < 10; x++) b.Fill(104 + 56 * x, 152, 1, 188, new(.3f,.8f,.55f,.10f));
            for (int y = 1; y < 6; y++) b.Fill(106, 148 + 33 * y, 556, 1, new(.3f,.8f,.55f,.10f));
            Color trace = time < shock ? Red : new(.45f,.96f,.66f);
            Vector2 last = default;
            for (int i = 0; i <= 138; i++)
            {
                float s = i / 138f, clock = time * 1.6f + s * 2.6f;
                float noise = (Mathf.PerlinNoise(i * .9f, time * 24) - .5f) * Mathf.Lerp(120, 16, level);
                float shape = voice
                    ? (Mathf.PerlinNoise(clock * 3.1f, 7) > .43f ? 1 : .08f) * Mathf.Sin(clock * 58) * (34 + 34 * Mathf.PerlinNoise(clock * 6, 1))
                    : Mathf.Pow(Mathf.Abs(Mathf.Sin(clock * 1.05f)), 1.6f) * Mathf.Sin(clock * 27) * 74;
                var p = new Vector2(108 + s * 552, 246 + Mathf.Clamp(noise + shape * level, -90, 90));
                if (i > 0)
                {
                    b.Line(last, p, 5, new(trace.r,trace.g,trace.b,.13f));
                    b.Line(last, p, 1.8f, trace);
                }
                last = p;
            }
        }

        // The old tuning eye. Its shadow closes as a carrier comes in, whoever is sending it.
        void Eye(ArcadeBoard b, Vector2 at, float level)
        {
            b.Disc(at, 82, Copper, 48);
            b.Disc(at, 74, Ink, 48);
            float open = Mathf.Lerp(100, 4, level) + Mathf.Sin(time * 23) * 2;
            Color glow = time < shock ? Red : new(.30f,.92f,.55f);
            for (int i = 0; i < 60; i++)
            {
                float angle = i * 6, off = Mathf.Abs(Mathf.DeltaAngle(angle, 270));
                bool lit = off > open * .5f;
                b.Line(at + Polar(angle, 24), at + Polar(angle, 68), 6.6f, lit ? new(glow.r,glow.g,glow.b,.8f) : new(.04f,.15f,.10f));
            }
            b.Glow(at, 96, new(glow.r,glow.g,glow.b,.25f + .3f * level));
            b.Disc(at, 25, Ink, 28);
            b.Ring(at, 25, 2, Copper, 28);
            b.Disc(at + new Vector2(-26,30), 9, new(1,1,1,.13f), 16);
        }
    }
}
