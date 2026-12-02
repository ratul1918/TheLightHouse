using UnityEngine;

namespace TheLightHouse
{
    public sealed class DawnController : MonoBehaviour
    {
        [SerializeField] FinaleSettings settings;
        float elapsed;
        bool active;

        public bool IsActive => active;
        public float Progress => settings ? Mathf.Clamp01(elapsed / Mathf.Max(.01f, settings.dawnDuration)) : 0f;

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        void OnDisable() => GameEvents.StoryBeatTriggered -= Beat;

        void Beat(StoryBeatTriggeredEvent beat)
        {
            if (beat.Id == "A5-B03") Restore(false);
        }

        internal void Restore(bool thresholdReached)
        {
            active = !thresholdReached && settings;
            elapsed = thresholdReached && settings ? settings.dawnDuration : 0f;
        }

        void Update()
        {
            if (!active) return;
            elapsed += Time.deltaTime;
            if (Progress < 1f) return;
            active = false;
            GameEvents.RaiseDawnThresholdReached(settings.dawnDuration);
        }
    }
}
