using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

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
        readonly Dictionary<string, AudioMixerSnapshot> snapshots = new();
        AudioMixer mixer;
        bool hiding, reading, submerged, stormEnded;
        GameState gameState;
        readonly Dictionary<string, AudioMixerGroup> groups = new();
        public string Snapshot { get; private set; }
        public float WorldGain { get; private set; } = 1f;
        public float WorldCutoff { get; private set; } = 22000f;

        void Awake()
        {
            mixer = Resources.Load<AudioMixer>("GameAudioMixer");
            if (!mixer) return;
            foreach (var group in mixer.FindMatchingGroups(string.Empty)) groups[group.name] = group;
            foreach (string name in new[] { "Normal", "Hiding", "Reading", "Storm", "Finale", "Underwater-muffle" })
                if (mixer.FindSnapshot(name) is { } snapshot) snapshots[name] = snapshot;
        }

        void OnEnable()
        {
            GameEvents.PlayerHidden += Hidden;
            GameEvents.ReadingStateChanged += Reading;
            GameEvents.GameStateChanged += State;
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.AudioSubmersionChanged += Submerged;
        }

        void OnDisable()
        {
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.ReadingStateChanged -= Reading;
            GameEvents.GameStateChanged -= State;
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.AudioSubmersionChanged -= Submerged;
        }

        void Hidden(PlayerHiddenEvent value) => hiding = value.IsHidden;
        void Reading(ReadingStateChangedEvent value) => reading = value.IsReading;
        void State(GameStateChangedEvent value) { gameState = value.Current; stormEnded = false; }
        void Beat(StoryBeatTriggeredEvent value) { if (value.Id == "A3-B09") stormEnded = true; }
        void Submerged(bool value) => submerged = value;
        public bool HasGroup(string bus) => groups.ContainsKey(bus);

        public AudioMixerGroup Group(string bus)
        {
            if (groups.TryGetValue(bus, out var group)) return group;
            return groups.TryGetValue(bus == "UI" ? "SFX" : "Master", out group) ? group : null;
        }

        void Update()
        {
            string next = submerged ? "Underwater-muffle" : hiding ? "Hiding" : reading ? "Reading" :
                gameState == GameState.Finale ? "Finale" : gameState == GameState.Storm && !stormEnded ? "Storm" : "Normal";
            if (next != Snapshot)
            {
                Snapshot = next;
                if (snapshots.TryGetValue(next, out var snapshot) && snapshot) snapshot.TransitionTo(transition);
            }
            float gain = submerged ? submergedWorldGain : hiding ? hiddenWorldGain : reading ? readingWorldGain : 1f;
            float cutoff = submerged ? submergedCutoff : hiding ? hiddenCutoff : reading ? readingCutoff : 22000f;
            float blend = 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime / transition);
            WorldCutoff = Mathf.Lerp(WorldCutoff, cutoff, blend);
            WorldGain = Mathf.Lerp(WorldGain, gain, blend);
        }
    }
}
