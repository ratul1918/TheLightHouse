using UnityEngine;
namespace TheLightHouse
{
    /// <summary>Act III ends when the crank has been turned through the storm, once the dark has been seen to move.</summary>
    [RequireComponent(typeof(CrankSiege), typeof(StormSiege))]
    public sealed class StormEndCondition : MonoBehaviour
    {
        [SerializeField] StormSettings settings;
        CrankSiege siege;
        StormSiege trouble;
        CrankStation crank;
        float charge;
        bool active, ready, finished;

        CrankSiege Siege => siege ? siege : siege = TryGetComponent<CrankSiege>(out var own) ? own : gameObject.AddComponent<CrankSiege>();
        internal bool Completed => finished;
        internal bool DarknessPassed => ready;
        internal bool Counting => active && settings && charge >= settings.healthyThreshold;
        internal int MinimumCharge => settings ? Mathf.CeilToInt(settings.healthyThreshold * 100) : 0;
        internal int TurnsDone => Siege.TurnsDone;
        internal bool Blocked => Siege.Blocked;
        internal StormSiege Trouble => trouble;
        internal float Progress => Siege.Progress;
        internal int Percent => Mathf.Clamp(Mathf.FloorToInt(Siege.TurnProgress * 100), 0, 99);
        internal string TurnLabel => $"Turn {Mathf.Min(Siege.TurnsDone + 1, Siege.Turns)} of {Siege.Turns}";
        // Older versions of the game read light time out of fifty-two seconds. Keep their number honest in both directions.
        internal float LegacySeconds => settings ? Progress * settings.stormHealthyTime : 0;

        void Awake()
        {
            if (!TryGetComponent(out trouble)) trouble = gameObject.AddComponent<StormSiege>();
            crank = FindAnyObjectByType<CrankStation>();
            Siege.onFinished.AddListener(Finish);
        }
        void OnEnable() { GameEvents.StoryBeatTriggered += Beat; GameEvents.LampChargeChanged += Charge; }
        void OnDisable() { GameEvents.StoryBeatTriggered -= Beat; GameEvents.LampChargeChanged -= Charge; }
        void Charge(float value) => charge = value;
        void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A3-B02") { active = true; trouble.Forget(); }
            if (e.Id == "A3-B04") ready = true;
        }

        internal void Restore(bool darknessCommitted, MissionCheckpoint mission)
        {
            active = true;
            ready = darknessCommitted;
            charge = mission.charge;
            finished = false;
            int turns = mission.hasSiege || !settings ? mission.stormTurns
                : Mathf.FloorToInt(mission.stormSeconds / settings.stormHealthyTime * Siege.Turns);
            // The last turn is always left to the player, whatever an older save says.
            trouble.Loading = true;
            trouble.Recall(turns);
            Siege.Restore(Mathf.Min(turns, Siege.Turns - 1), mission.hasSiege && mission.stormBlocked);
            trouble.Resume(Siege.TurnsDone, Siege.Blocked);
            trouble.Loading = false;
        }

        void Update()
        {
            if (!active || finished) return;
            Siege.Tick(ready && crank && crank.Turning);
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            GameEvents.RaiseStorySignal("storm-end");
            GameEvents.RequestDialogue(new("Daniel", "The storm is easing. Crane's logbook might have answers."));
        }
    }
}
