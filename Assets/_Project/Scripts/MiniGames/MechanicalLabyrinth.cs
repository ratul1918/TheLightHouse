using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class MechanicalLabyrinth : ArcadeChallenge
    {
        static readonly Vector2 Center = new(480,200);
        static readonly Vector2[] Wells =
        {
            new(-120,50), new(-120,-55), new(-40,-55), new(-40,60), new(49,60),
            new(49,-52), new(119,-52), new(119,42), new(-40,-115), new(49,117), new(119,-112)
        };
        static readonly (int A, int B)[] Grooves =
        {
            (0,1), (1,2), (2,3), (3,4), (4,5), (5,6), (6,7), (2,8), (4,9), (6,10)
        };
        const float RotationRate = 135, Threshold = .84f, RollingSpeed = 190;
        internal FuelStorageLock Cabinet { get; set; }
        float lift;
        float angle, distance, clock, settledUntil;
        internal override string PrimaryAction => Cabinet ? "Pull shackle" : null;
        internal override void Act(ChallengeAction action)
        {
            if (Cabinet && action == ChallengeAction.Test) lift = 1;
        }

        void DrawLock(ArcadeBoard board)
        {
            board.Frame(Copper, Ink, 28);
            float top = 263 + 65 * lift;
            board.Ring(new(480,top),56,16,Bone);
            board.Fill(400,top-70,160,70,Ink);
            for (int i=-1;i<=1;i+=2) board.Fill(472+i*56,top-100,16,101,Bone);
            board.Box(new(480,147),new(308,132),Brass,Copper);
            for (int i=0;i<4;i++)
            {
                int x = 369+i*74;
                board.Box(new(x,147),new(52,98),Brass,Ink);
                for (int k=-2;k<=2;k++) board.Fill(x-21,145+k*17,42,4,k==0?Green:Copper);
            }
            board.Arrow(new(705,192),Vector2.up,38,Brass);
        }
        int chamber, next = -1, catches, lives = 3;
        protected override string LiveStatus => Cabinet ? $"Wheels aligned   ·   Lift {lift:P0}" : $"{Score}/3 catches   ·   {lives} balls   ·   tilt {Mathf.RoundToInt(Mathf.DeltaAngle(0,angle))}°";
        internal override int Contact => Mathf.FloorToInt(angle/18f);
        internal override int Mistakes => 3 - lives;
        internal override int Score => Cabinet ? Mathf.FloorToInt(lift*3) : PopCount(catches);

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            if (Cabinet)
            {
                if (!Cabinet.MatchesCombination) { Fail("The wheels shifted. Check the service tag."); return; }
                lift = Mathf.Clamp01(lift + direction.y * dt * RotationRate / 90f);
                if (lift >= 1) Win();
                return;
            }
            clock += dt;
            angle = Mathf.Repeat(angle - direction.x * dt * RotationRate, 360);
            var gravity = Polar(-90 - angle, 1);
            if (next >= 0)
            {
                var slide = Wells[next] - Wells[chamber];
                float weight = Vector2.Dot(gravity, slide.normalized);
                distance = Mathf.Max(0, distance + weight * dt * RollingSpeed);
                if (distance >= slide.magnitude)
                {
                    chamber = next;
                    if (chamber == 1) catches |= 1;
                    if (chamber == 3) catches |= 2;
                    if (chamber == 6) catches |= 4;
                    if (chamber == 7 && Score == 3) Win();
                    if (chamber == 8 || chamber == 10)
                    {
                        if (--lives == 0) { Fail("The ball fell into the last drain."); return; }
                        chamber = 0;
                    }
                    distance = 0;
                    next = -1;
                    settledUntil = clock + .34f;
                }
                else if (distance <= 0 && weight < 0) next = -1;
            }
            if (next < 0 && clock >= settledUntil)
            {
                float best = Threshold;
                foreach (var (a,b) in Grooves)
                {
                    int candidate = a == chamber ? b : b == chamber ? a : -1;
                    if (candidate < 0) continue;
                    float weight = Vector2.Dot(gravity, (Wells[candidate] - Wells[chamber]).normalized);
                    if (weight <= best) continue;
                    best = weight;
                    next = candidate;
                }
            }
        }

        internal override void Drag(Vector2 prior, Vector2 current)
        {
            if (Cabinet) { lift = Mathf.Clamp01(lift + (current.y-prior.y)/100f); return; }
            Vector2 a = prior - Center, b = current - Center;
            if (a.sqrMagnitude < 36 || b.sqrMagnitude < 36) return;
            angle = Mathf.Repeat(angle + Vector2.SignedAngle(a,b), 360);
        }

        Vector2 World(Vector2 p)
        {
            float a = angle * Mathf.Deg2Rad;
            return Center + new Vector2(p.x*Mathf.Cos(a)-p.y*Mathf.Sin(a),p.x*Mathf.Sin(a)+p.y*Mathf.Cos(a));
        }

        internal override void Draw(ArcadeBoard board)
        {
            if (Cabinet) { DrawLock(board); return; }
            board.Frame(new(.18f,.10f,.068f),new(.17f,.118f,.078f), 42);
            board.Disc(Center, 182, Ink, 56);
            board.Disc(Center, 173, Copper, 56);
            board.Glow(Center + Vector2.up * 33, 144, Brass);
            board.Ring(Center, 151, 3, Ink, 64);
            board.Ring(Center, 178, 5, Brass, 56);
            board.Ring(Center, 157, 1, Brass, 56);
            for (int i = 0; i < 36; i++)
                board.Line(Center + Polar(i * 10 + angle, 164),Center + Polar(i * 10 + angle, 172),i % 9 == 0 ? 4 : 1, Bone);
            foreach (var (a,b) in Grooves)
            {
                Vector2 p = World(Wells[a]), q = World(Wells[b]);
                board.Line(p,q,23,Brass);
                board.Line(p,q,16,Ink);
            }
            for (int i = 0; i < Wells.Length; i++)
            {
                Vector2 p = World(Wells[i]);
                Color rim = i switch
                {
                    1 => (catches & 1) != 0 ? Green : Brass,
                    3 => (catches & 2) != 0 ? Green : Brass,
                    6 => (catches & 4) != 0 ? Green : Brass,
                    7 => Score == 3 ? Green : Bone,
                    8 or 10 => Red,
                    _ => Copper
                };
                board.Disc(p,13,rim,16);
                board.Disc(p,9,Ink,16);
                if (i is 8 or 10)
                {
                    board.Line(p+new Vector2(-6,-6),p+new Vector2(6,6),2,Red);
                    board.Line(p+new Vector2(-6,6),p+new Vector2(6,-6),2,Red);
                }
            }
            Vector2 ball = World(next < 0 ? Wells[chamber] : Vector2.MoveTowards(Wells[chamber],Wells[next],distance));
            board.Glow(ball,27,Bone);
            board.Disc(ball + Vector2.down * 3,10,Ink,16);
            board.Disc(ball,8, Bone,16);
            board.Disc(ball + new Vector2(-2,2), 3, Color.white,12);
            board.Arrow(new(715,214),Vector2.down,25,Brass);
            for (int i = 0; i < 3; i++) board.Disc(new(229,250-i*49),12,(catches & (1<<i)) != 0 ? Green : Copper,16);
        }
    }
}
