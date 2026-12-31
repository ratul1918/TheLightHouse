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
        /// <summary>1 = bar the door, 2 = relight the lamp.</summary>
        public UnityEvent<int> onInterrupted = new();
        public UnityEvent onFinished = new();

        public int TurnsDone { get; private set; }
        public bool Blocked { get; private set; }
        public float TurnProgress => timer / secondsPerTurn;
        internal int Turns => turns;
        internal float SecondsPerTurn => secondsPerTurn;
        internal float Progress => Mathf.Clamp01((TurnsDone + TurnProgress) / turns);

        float timer;
        bool noisy;

        /// <summary>Called every frame with whether the crank is being turned.</summary>
        public void Tick(bool held)
        {
            bool turning = held && !Blocked && TurnsDone < turns;
            SetNoise(turning);
            if (!turning) return;

            timer += Time.deltaTime;
            if (timer < secondsPerTurn) return;

            timer = 0f;
            TurnsDone++;
            SetNoise(false);

            if (TurnsDone >= turns) onFinished?.Invoke();
            else
            {
                Blocked = true;
                onInterrupted?.Invoke(TurnsDone);
            }
        }

        /// <summary>Called when the door is barred or the lamp is lit again.</summary>
        public void ResolveInterruption() => Blocked = false;

        /// <summary>Called when loading. The part of a turn that was under way is not kept.</summary>
        public void Restore(int savedTurns, bool wasBlocked)
        {
            SetNoise(false);
            timer = 0f;
            TurnsDone = Mathf.Clamp(savedTurns, 0, turns);
            Blocked = wasBlocked && TurnsDone > 0 && TurnsDone < turns;
            if (Blocked) onInterrupted?.Invoke(TurnsDone);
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
