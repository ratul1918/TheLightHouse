using UnityEngine;
using UnityEngine.Events;

namespace TheLightHouse
{
    /// <summary>Counts the turns that carry the beacon through the storm and stops the work after each one.</summary>
    [DisallowMultipleComponent]
    public sealed class CrankSiege : MonoBehaviour
    {
        [SerializeField, Min(1)] int turns = 3;
        [SerializeField, Min(.1f)] float secondsPerTurn = 15f;

        public UnityEvent<bool> onNoiseChanged = new();
        /// <summary>1 = bar the door, 2 = the crank pin shears, 3 = a shutter tears loose on the gallery.</summary>
        public UnityEvent<int> onInterrupted = new();
        public UnityEvent onFinished = new();

        public int TurnsDone { get; private set; }
        public bool Blocked { get; private set; }
        public float TurnProgress => timer / Length;
        internal int Turns => turns;
        internal float SecondsPerTurn => secondsPerTurn;
        internal float Progress => Mathf.Clamp01((TurnsDone + TurnProgress) / turns);

        // The middle turn is longer at the crank because most of the work of it is on the stairs, and the last is short.
        [SerializeField, Range(0, .9f)] float shearAt = .2f;
        [SerializeField] float[] share = { .6f, .55f, .35f };
        internal bool Sheared { get; set; }
        float Length => secondsPerTurn * (TurnsDone < share.Length ? share[TurnsDone] : 1);

        float timer;
        bool noisy;

        /// <summary>Called every frame with whether the crank is being turned.</summary>
        public void Tick(bool held)
        {
            bool turning = held && !Blocked && TurnsDone < turns;
            SetNoise(turning);
            if (!turning) return;

            timer += Time.deltaTime;
            if (TurnsDone == 1 && !Sheared && timer >= Length * shearAt)
            {
                Sheared = true;
                SetNoise(false);
                Blocked = true;
                onInterrupted?.Invoke(2);
                return;
            }
            if (timer < Length) return;

            timer = 0f;
            TurnsDone++;
            SetNoise(false);

            if (TurnsDone >= turns) onFinished?.Invoke();
            else
            {
                Blocked = true;
                onInterrupted?.Invoke(TurnsDone == 2 ? 3 : TurnsDone);
            }
        }

        /// <summary>Called when the door is barred, the pin is in or the shutter is lashed.</summary>
        public void ResolveInterruption() => Blocked = false;

        /// <summary>Called when loading. The part of a turn that was under way is not kept.</summary>
        public void Restore(int savedTurns, bool wasBlocked)
        {
            SetNoise(false);
            timer = 0f;
            TurnsDone = Mathf.Clamp(savedTurns, 0, turns);
            Blocked = wasBlocked && TurnsDone > 0 && TurnsDone < turns;
            if (Blocked) onInterrupted?.Invoke(TurnsDone == 2 ? 3 : Sheared ? 2 : TurnsDone);
        }

        void OnDisable() => SetNoise(false);

        void SetNoise(bool value)
        {
            if (noisy == value) return;
            noisy = value;
            onNoiseChanged?.Invoke(value);
        }
    }
}
