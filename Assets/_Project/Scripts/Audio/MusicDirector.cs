using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class MusicDirector : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float stingerGain = .09f;
        [SerializeField, Range(0f, 1f)] float tensionGain = .115f;
        [SerializeField, Range(0f, 1f)] float pressureThreshold = .25f;
        [SerializeField, Min(0f)] float stingerCooldown = 9f;
        [SerializeField, Min(0f)] float revelationSeconds = 14f;
        [SerializeField] bool muted;

        float pressure, finaleProgress, revelationUntil, stingerAt;

        bool Muted => muted || GameSettingsManager.ActiveAudioOptions.musicVolume <= 0f;

        void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.DrownedPressureChanged += Pressure;
            GameEvents.FinalePhaseChanged += Finale;
            SceneManager.activeSceneChanged += ResetScene;
        }

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.DrownedPressureChanged -= Pressure;
            GameEvents.FinalePhaseChanged -= Finale;
            SceneManager.activeSceneChanged -= ResetScene;
        }

        void ResetScene(Scene oldScene, Scene scene) => pressure = finaleProgress = revelationUntil = stingerAt = 0f;
        void Pressure(float value) => pressure = value;
        void Finale(FinalePhaseChangedEvent value) =>
            finaleProgress = value.Phase == FinalePhase.Hold ? value.Progress : value.Phase == FinalePhase.Escape ? 0f : finaleProgress;

        void Beat(StoryBeatTriggeredEvent value)
        {
            if (value.Id is "A4-B05" or "A5-B04") revelationUntil = Time.time + revelationSeconds;
            if (value.Id is not ("A3-B02" or "A5-B03") || Muted || Time.unscaledTime < stingerAt || !SpatialAudio.Instance) return;
            string cue = "music." + value.Id;
            if (!SpatialAudio.Instance.HasClip(cue)) return;
            GameEvents.RaiseAudioCue(new(cue, Vector3.zero, stingerGain));
            stingerAt = Time.unscaledTime + stingerCooldown;
        }

        void Update()
        {
            var audio = SpatialAudio.Instance;
            if (!audio) return;
            string mix = audio.ActiveSnapshot;
            bool quiet = Muted || !audio.Listener || mix is "Normal" or "Pause" or "Hiding" or "Reading" or "Underwater-muffle";
            bool safeRoom = audio.Rooms.Safe;
            quiet |= SubtitleUI.Instance && SubtitleUI.Instance.Performance;
            float tension = mix is "Finale" or "NightRain" or "Stalking"
                ? tensionGain * Mathf.InverseLerp(pressureThreshold,1,Mathf.Max(pressure,finaleProgress)) : 0;
            float exposed = mix == "Pursuit" ? tensionGain : 0;
            float farewell = Time.time < revelationUntil ? .065f : 0;
            audio.Loop("music.tension", this, Vector3.zero, quiet || safeRoom ? 0f : tension);
            audio.Loop("music.exposed", this, Vector3.zero, quiet || safeRoom ? 0f : exposed);
            audio.Loop("music.farewell", this, Vector3.zero, quiet ? 0f : farewell);
        }
    }
}
