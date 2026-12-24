using UnityEngine;

namespace TheLightHouse
{
    public sealed class DawnController : MonoBehaviour
    {
        [SerializeField] FinaleSettings settings;
        float elapsed;
        bool active;
        FinaleDirector watch;
        void Awake() => watch = FindAnyObjectByType<FinaleDirector>();

        internal float Seconds => elapsed;
        public bool IsActive => active;
        public float Progress => settings ? Mathf.Clamp01(elapsed / Mathf.Max(.01f, settings.dawnDuration)) : 0f;

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        void OnDisable() => GameEvents.StoryBeatTriggered -= Beat;

        void Beat(StoryBeatTriggeredEvent beat)
        {
            if (beat.Id == "A5-B03") Restore(false);
        }

        internal void Restore(bool thresholdReached, float savedSeconds = 0)
        {
            active = !thresholdReached && settings;
            elapsed = thresholdReached && settings ? settings.dawnDuration : savedSeconds;
        }

        void Update()
        {
            if (!active || (watch && !watch.DawnCanAdvance)) return;
            elapsed += Time.deltaTime;
            if (Progress < 1f) return;
            active = false;
            GameEvents.RaiseDawnThresholdReached(settings.dawnDuration);
        }
    }
}
