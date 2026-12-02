using System.Collections;
using TheLightHouse.Voice;
using UnityEngine;
using UnityEngine.Audio;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class VoiceoverDirector : MonoBehaviour
    {
        public static VoiceoverDirector Instance { get; private set; }

        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private float duckingDb = -4f;
        [SerializeField] private float duckAttackSeconds = .15f;
        [SerializeField] private float duckReleaseSeconds = .55f;
        [SerializeField] private AudioSource voiceoverSource2D;

        private Coroutine duckRoutine;

        private void OnEnable()
        {
            if (!Instance) Instance = this;
        }

        private void OnDisable()
        {
            if (Instance != this) return;
            Instance = null;
            if (duckRoutine != null) StopCoroutine(duckRoutine);
            ApplyDuck(0f);
        }

        public AudioSource PlayVoice(DialogueLine line, AudioClip clip, VoiceLine recording)
        {
            var source = line.voiceEmitter;
            if (!source)
            {
                if (!voiceoverSource2D && !TryGetComponent(out voiceoverSource2D))
                    voiceoverSource2D = gameObject.AddComponent<AudioSource>();
                voiceoverSource2D.playOnAwake = false;
                voiceoverSource2D.priority = 16;
                string bus = recording && recording.AudioType is VoiceAudioType.Radio or VoiceAudioType.Tape
                    ? "Radio" : "Voice";
                SpatialAudio.Route(voiceoverSource2D, bus, "Screen");
                source = voiceoverSource2D;
            }

            bool transmitted = recording && recording.AudioType is VoiceAudioType.Radio or VoiceAudioType.Tape ||
                line.speaker is "Marta" or "Marta (recording)" or "Harbor Board Recording";
            var options = GameSettingsManager.ActiveAudioOptions;
            float gain = transmitted ? Mathf.Clamp01(Mathf.Min(options.voiceVolume, options.dialogueVolume)) : 1f;
            source.PlayOneShot(clip, gain);
            FadeDuck(duckingDb, duckAttackSeconds);
            return source;
        }

        public void FinishVoice() => FadeDuck(0f, duckReleaseSeconds);

        private void FadeDuck(float target, float duration)
        {
            if (!isActiveAndEnabled) return;
            if (duckRoutine != null) StopCoroutine(duckRoutine);
            duckRoutine = StartCoroutine(AnimateDuck(target, duration));
        }

        private IEnumerator AnimateDuck(float target, float duration)
        {
            float initial = GameSettingsManager.DuckingDb;
            float time = 0f;
            while (time < duration)
            {
                time += Time.unscaledDeltaTime;
                ApplyDuck(Mathf.Lerp(initial, target, time / duration));
                yield return null;
            }

            ApplyDuck(target);
            duckRoutine = null;
        }

        private void ApplyDuck(float db)
        {
            GameSettingsManager.DuckingDb = db;
            GameSettingsManager.ApplyAudio(GameSettingsManager.ActiveAudioOptions, audioMixer);
        }
    }
}
