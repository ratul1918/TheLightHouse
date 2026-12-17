using System.Collections.Generic;
using UnityEngine;
using static TheLightHouse.ArcadeBoard;

namespace TheLightHouse
{
    internal sealed class CircuitRunner : ArcadeChallenge
    {
        const float CellSize = 48, MoveInterval = .115f, HazardInterval = .64f, TimeLimit = 50;
        static readonly string[] Layout =
        {
            "....#........",
            ".##.#.###.##.",
            "S....N#......",
            ".#X#....##.#.",
            ".#.#.##..N...",
            "...N....##.#O",
            ".###.#......."
        };
        static readonly Vector2Int[] Nodes = { new(5, 2), new(9, 4), new(3, 5) };
        static readonly Vector2Int Origin = new(0, 2), Output = new(12, 5);
        static readonly Vector2Int[][] Shorts =
        {
            new Vector2Int[] { new(3, 2), new(4, 2), new(5, 2), new(4, 2) },
            new Vector2Int[] { new(7, 4), new(8, 4), new(9, 4), new(8, 4) },
            new Vector2Int[] { new(10, 6), new(11, 6), new(12, 6), new(11, 6) }
        };

        readonly bool[,,] powered = new bool[Layout.Length, Layout[0].Length, 2];
        Vector2Int position = Origin;
        Vector2 pulse = Coordinate(Origin);
        float time, moveAt, immunityUntil;
        int nodes, lives = 3;
        protected override string LiveStatus => $"{Mathf.CeilToInt(TimeLimit - time)}s   ·   {Score}/3 nodes   ·   {lives} attempts   ·   {(time < immunityUntil ? "Short cleared. Resume at the input." : Score == 3 ? "Output live. Reach the right square." : "Follow the copper traces.")}";
        internal override int Mistakes => 3-lives;
        internal override int Score => PopCount(nodes);

        internal CircuitRunner()
        {
            if (!IsSolvable()) Fail("The circuit layout is disconnected.");
        }

        static Vector2 Coordinate(Vector2Int p) => new(192 + p.x * CellSize, 344 - p.y * CellSize);

        static bool Walkable(Vector2Int cell) =>
            cell.y >= 0 && cell.y < Layout.Length && cell.x >= 0 && cell.x < Layout[0].Length &&
            Layout[cell.y][cell.x] is not ('#' or 'X');

        internal static bool IsSolvable()
        {
            var visited = new HashSet<Vector2Int> { Origin };
            var pending = new Queue<Vector2Int>();
            pending.Enqueue(Origin);
            while (pending.TryDequeue(out var current))
                foreach (var step in Directions)
                {
                    var next = current + step;
                    if (Walkable(next) && visited.Add(next)) pending.Enqueue(next);
                }
            return visited.Contains(Output) && System.Array.TrueForAll(Nodes, visited.Contains);
        }

        internal override void Update(float dt, Vector2 direction, Vector2Int step)
        {
            time += dt;
            if (time >= TimeLimit) { Fail("The circuit lost its supply. Try again."); return; }
            var previous = position;
            if (direction != Vector2.zero && (step != Vector2Int.zero || time >= moveAt))
            {
                Vector2Int movement = step != Vector2Int.zero ? step : MiniGameInput.Cardinal(direction);
                Vector2Int next = position + new Vector2Int(movement.x, -movement.y);
                if (Walkable(next))
                {
                    // Edges are drawn from their left or bottom endpoint.
                    powered[Mathf.Max(position.y, next.y), Mathf.Min(position.x, next.x), movement.x == 0 ? 1 : 0] = true;
                    position = next;
                }
                moveAt = time + MoveInterval;
            }
            int frame = Mathf.FloorToInt(time / HazardInterval);
            int prior = Mathf.FloorToInt((time - dt) / HazardInterval);
            foreach (var track in Shorts)
            {
                Vector2Int hazard = track[frame % track.Length];
                bool crossed = hazard == previous && track[prior % track.Length] == position && frame != prior;
                if (time < immunityUntil || (hazard != position && !crossed)) continue;
                if (--lives == 0) { Fail("Electrical shorts discharged the last life."); return; }
                position = Origin;
                immunityUntil = time + 1.35f;
                break;
            }
            for (int i = 0; i < Nodes.Length; i++)
                if (position == Nodes[i]) nodes |= 1 << i;
            pulse = Vector2.MoveTowards(pulse, Coordinate(position), dt * 760);
            if (position == Output && Score == Nodes.Length) Win();
        }

        internal override void Draw(ArcadeBoard board)
        {
            board.Frame(new(.18f,.12f,.08f), new(.074f,.13f,.13f), 24);
            for (int y = 0; y < Layout.Length; y++)
            for (int x = 0; x < Layout[y].Length; x++)
            {
                var cell = new Vector2Int(x, y);
                var p = Coordinate(cell);
                if (!Walkable(cell))
                {
                    if (Layout[y][x] == 'X')
                    {
                        board.Line(p - Vector2.one * 9, p + Vector2.one * 9, 4, Red);
                        board.Line(p + new Vector2(-9, 9), p + new Vector2(9, -9), 4, Red);
                    }
                    continue;
                }
                for (int i = 0; i < 2; i++)
                    if (Walkable(cell + Directions[i]))
                    {
                        var end = Coordinate(cell + Directions[i]);
                        board.Line(p, end, 12, Ink);
                        if (powered[y,x,i])
                        {
                            board.Line(p, end, 17, new(.1f,1,.61f,.14f));
                            board.Line(p, end, 7, Green);
                            board.Line(p, end, 2, Color.white);
                            continue;
                        }
                        board.Line(p, end, 7, Copper);
                        board.Line(p, end, 2, Brass);
                    }
                board.Disc(p, 5, Copper, 10);
            }
            for (int i=0;i<Nodes.Length;i++)
            {
                var lamp = new Vector2(91,264-64*i);
                board.Ring(lamp,19,3,Copper);
                board.Disc(lamp,13,(nodes & (1<<i)) != 0 ? Green : Ink);
            }
            board.Arrow(new(857,Coordinate(Output).y),Vector2.right,20,Score==3 ? Green : Copper);
            board.Box(Coordinate(Origin), new(25, 25), Brass, Ink);
            board.Box(Coordinate(Output), new(28, 28), Score == 3 ? Green : Brass, Ink);
            for (int i = 0; i < Nodes.Length; i++)
            {
                var p = Coordinate(Nodes[i]);
                board.Glow(p, 39, (nodes & (1 << i)) != 0 ? Green : Brass);
                board.Disc(p, 15, Ink);
                board.Ring(p, 13, 4, (nodes & (1 << i)) != 0 ? Green : Brass, 16);
                board.Disc(p, 5, Bone);
            }
            float beat = time / HazardInterval;
            foreach (var track in Shorts)
            {
                int index = Mathf.FloorToInt(beat) % track.Length;
                board.Ring(Coordinate(track[(index + 1) % track.Length]), 11 + 4 * (beat % 1), 2, new(1,.45f,.3f,.51f), 12);
                var danger = Coordinate(track[index]);
                board.Glow(danger, 32, Red);
                board.Disc(danger, 12, Red, 4);
                board.Disc(danger, 5, Ink, 4);
            }
            board.Glow(pulse, 46, Green);
            if (time < immunityUntil) board.Ring(pulse, 20, 2, Bone);
            board.Disc(pulse, 15 + 3 * Mathf.Sin(time * 10), new(.34f, .93f, .64f, .25f));
            board.Disc(pulse, 8, Green, 16);
            board.Disc(pulse, 3, Bone, 10);
        }
    }
}
