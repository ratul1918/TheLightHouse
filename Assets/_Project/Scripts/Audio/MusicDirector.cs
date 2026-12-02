using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class MusicDirector : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float stingerGain = .26f;
        [SerializeField, Range(0f, 1f)] float tensionGain = .24f;
        [SerializeField, Range(0f, 1f)] float pressureThreshold = .25f;
        [SerializeField, Min(0f)] float stingerCooldown = 9f;
        [SerializeField, Min(0f)] float revelationSeconds = 24f;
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
            if (Muted || Time.unscaledTime < stingerAt || !SpatialAudio.Instance) return;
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
            float unease = mix is "Sunset" or "NightRain" or "Stalking" or "Investigation" ? .1f : 0f;
            float tension = mix switch
            {
                "SevereStorm" or "GeneratorFailure" => .14f,
                "Finale" => Mathf.Lerp(.10f, tensionGain, finaleProgress),
                "NightRain" or "Stalking" => tensionGain * Mathf.InverseLerp(pressureThreshold, 1f, pressure),
                _ => 0f,
            };
            float exposed = mix == "Pursuit" ? .18f : 0f;
            float farewell = mix == "Sunrise" ? .13f : Time.time < revelationUntil ? .085f : 0f;
            audio.Loop("music.unease", this, Vector3.zero, quiet || safeRoom ? 0f : unease);
            audio.Loop("music.tension", this, Vector3.zero, quiet || safeRoom ? 0f : tension);
            audio.Loop("music.exposed", this, Vector3.zero, quiet || safeRoom ? 0f : exposed);
            audio.Loop("music.farewell", this, Vector3.zero, quiet ? 0f : farewell);
        }
    }
}
