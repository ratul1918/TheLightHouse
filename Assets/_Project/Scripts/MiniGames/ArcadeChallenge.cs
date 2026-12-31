using UnityEngine;

namespace TheLightHouse
{
    internal enum ChallengeOutcome { Playing, Won, Failed }
    internal enum ChallengeAction { Select, Rotate, Remove, Test, Inspect }

    internal abstract class ArcadeChallenge
    {
        internal ChallengeOutcome Outcome { get; private protected set; }
        /// <summary>Sound and light around the device. Null in a preview or a check.</summary>
        internal Workbench Bench { get; set; }
        string feedback;
        internal string Status { get => feedback ?? LiveStatus; private protected set => feedback = value; }
        protected virtual string LiveStatus => null;
        internal virtual int Mistakes => 0;
        internal virtual int Score => 0;
        internal virtual int Contact => Score;
        internal virtual string PrimaryAction => null;
        internal virtual string InspectAction => null;
        internal virtual void Update(float dt, Vector2 direction, Vector2Int step) { }
        internal virtual void Act(ChallengeAction action) { }
        internal virtual void Point(Vector2 point, bool released) { }
        internal virtual void Drag(Vector2 from, Vector2 to) { }
        internal virtual void StopPointer() { }
        internal abstract void Draw(ArcadeBoard board);
        protected void Win() => Outcome = ChallengeOutcome.Won;
        protected void Fail(string reason) { Status = reason; Outcome = ChallengeOutcome.Failed; }
        protected void Cue(string id, float gain, float pitch = 1)
        {
            if (Bench) Bench.Cue(id, gain, pitch);
        }
        protected void Loop(string id, float gain, float pitch = 1)
        {
            if (Bench) Bench.Loop(id, gain, pitch);
        }

        /// <summary>One move of a careful player, so a board can be proved solvable.</summary>
        internal virtual (Vector2 direction, Vector2Int step) Expert(float dt) => default;

        protected static readonly Vector2Int[] Directions =
        {
            Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down
        };
        protected static int PopCount(int bits)
        {
            int count = 0;
            for (; bits != 0; bits &= bits - 1) count++;
            return count;
        }
    }
}
