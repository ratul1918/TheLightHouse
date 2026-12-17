using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class AudioMixState : MonoBehaviour
    {
        [SerializeField, Min(.01f)] float transition = .45f;
        [SerializeField, Range(0f, 1f)] float hiddenWorldGain = .55f;
        [SerializeField, Range(0f, 1f)] float readingWorldGain = .68f;
        [SerializeField, Range(0f, 1f)] float submergedWorldGain = .42f;
        [SerializeField] float hiddenCutoff = 1800f;
        [SerializeField] float readingCutoff = 6500f;
        [SerializeField] float submergedCutoff = 750f;
        [SerializeField, Min(0f)] float exposedSeconds = 5f;
        [SerializeField, Min(0f)] float failureSeconds = 4f;

        public static readonly (string Name, float Body, float Crane, float Drowned)[] CampaignSnapshots =
        {
            ("CalmMorning", -3f, -5f, -8f),
            ("DaylightExploration", -2f, -4f, -6f),
            ("Sunset", -1f, -2f, -4f),
            ("NightRain", 0f, -1f, -1f),
            ("Stalking", 1f, 0f, 0f),
            ("SevereStorm", 1.5f, 0f, 2f),
            ("GeneratorFailure", 0f, -1f, -1f),
            ("Pursuit", 1.5f, 0f, 0f),
            ("Investigation", -2f, -2f, -4f),
            ("Sunrise", -3f, -5f, -10f),
            ("Pause", -10f, -12f, -14f),
        };

        readonly Dictionary<string, AudioMixerSnapshot> snapshots = new();
        AudioMixer mixer;
        bool hiding, reading, submerged, stormEnded;
        GameState gameState;
        AtmosphereController weather;
        float exposedUntil, failureUntil;
        readonly Dictionary<string, AudioMixerGroup> groups = new();
        public string Snapshot { get; private set; }
        public float WorldGain { get; private set; } = 1f;
        public float WorldCutoff { get; private set; } = 22000f;

        void Awake()
        {
            mixer = Resources.Load<AudioMixer>("GameAudioMixer");
            if (!mixer) return;
            mixer.updateMode = AudioMixerUpdateMode.UnscaledTime;
            foreach (var group in mixer.FindMatchingGroups(string.Empty)) groups[group.name] = group;
            foreach (string name in new[] { "Normal", "Hiding", "Reading", "Storm", "Finale", "Underwater-muffle" })
                if (mixer.FindSnapshot(name) is { } snapshot) snapshots[name] = snapshot;
            foreach (var preset in CampaignSnapshots)
                if (mixer.FindSnapshot(preset.Name) is { } campaign) snapshots[preset.Name] = campaign;
        }

        void OnEnable()
        {
            GameEvents.PlayerHidden += Hidden;
            GameEvents.ReadingStateChanged += Reading;
            GameEvents.GameStateChanged += State;
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.AudioSubmersionChanged += Submerged;
            GameEvents.StormAudioChanged += Weather;
            GameEvents.PlayerSpotted += Spotted;
            SceneManager.activeSceneChanged += ResetScene;
        }

        void OnDisable()
        {
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.ReadingStateChanged -= Reading;
            GameEvents.GameStateChanged -= State;
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.AudioSubmersionChanged -= Submerged;
            GameEvents.StormAudioChanged -= Weather;
            GameEvents.PlayerSpotted -= Spotted;
            SceneManager.activeSceneChanged -= ResetScene;
        }

        void Hidden(PlayerHiddenEvent value) => hiding = value.IsHidden;
        void Reading(ReadingStateChangedEvent value) => reading = value.IsReading;
        void State(GameStateChangedEvent value) { gameState = value.Current; stormEnded = false; }
        void Beat(StoryBeatTriggeredEvent value)
        {
            if (value.Id == "A3-B09") stormEnded = true;
            if (value.Id == "A3-B02") failureUntil = Time.time + failureSeconds;
        }

        void Weather(Transform owner, float rain, float wind, float ocean, float daylight)
        {
            if (owner && owner.gameObject.scene == SceneManager.GetActiveScene() && owner.TryGetComponent(out AtmosphereController atmosphere))
                weather = atmosphere;
        }

        void Spotted(PlayerSpottedEvent value) => exposedUntil = Time.time + exposedSeconds;

        void ResetScene(Scene previous, Scene next)
        {
            gameState = GameState.Intro;
            weather = null;
            hiding = reading = submerged = stormEnded = false;
            exposedUntil = failureUntil = 0f;
        }

        string CampaignSnapshot() => weather.Phase switch
        {
            CampaignEnvironmentPhase.Arrival or CampaignEnvironmentPhase.Morning => "CalmMorning",
            CampaignEnvironmentPhase.Daylight => "DaylightExploration",
            CampaignEnvironmentPhase.LateAfternoon or CampaignEnvironmentPhase.Sunset => "Sunset",
            CampaignEnvironmentPhase.Twilight => "Stalking",
            CampaignEnvironmentPhase.NightDrizzle => "NightRain",
            CampaignEnvironmentPhase.StormFront or CampaignEnvironmentPhase.MidnightStorm =>
                Time.time < failureUntil ? "GeneratorFailure" : "SevereStorm",
            CampaignEnvironmentPhase.Investigation => "Investigation",
            CampaignEnvironmentPhase.Predawn or CampaignEnvironmentPhase.DawnWatch => "Finale",
            CampaignEnvironmentPhase.Sunrise => "Sunrise",
            _ => "Normal"
        };
        void Submerged(bool value) => submerged = value;
        public bool HasGroup(string bus) => groups.ContainsKey(bus);

        public AudioMixerGroup Group(string bus)
        {
            if (groups.TryGetValue(bus, out var group)) return group;
            return groups.TryGetValue(bus == "UI" ? "SFX" : "Master", out group) ? group : null;
        }

        void Update()
        {
            bool paused = Time.timeScale <= 0f;
            bool recollection = CinematicView.Current && CinematicView.Current.Memory;
            bool quietReading = reading || recollection;
            string next = paused ? "Pause" : submerged ? "Underwater-muffle" : hiding ? "Hiding" : quietReading ? "Reading" :
                Time.time < exposedUntil ? "Pursuit" : weather ? CampaignSnapshot() :
                gameState == GameState.Finale ? "Finale" : gameState == GameState.Storm && !stormEnded ? "Storm" : "Normal";
            if (next != Snapshot)
            {
                Snapshot = next;
                if (snapshots.TryGetValue(next, out var snapshot) && snapshot) snapshot.TransitionTo(transition);
            }
            float gain = paused ? .28f : submerged ? submergedWorldGain : hiding ? hiddenWorldGain : quietReading ? readingWorldGain : 1f;
            float cutoff = paused ? 1500f : submerged ? submergedCutoff : hiding ? hiddenCutoff : quietReading ? readingCutoff : 22000f;
            float blend = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime / transition);
            WorldCutoff = Mathf.Lerp(WorldCutoff, cutoff, blend);
            WorldGain = Mathf.Lerp(WorldGain, gain, blend);
        }
    }
}
