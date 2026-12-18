using System.Collections;
using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class CellarHum : MonoBehaviour
    {
        [SerializeField] private AudioClip shanty;
        [SerializeField] private WetFootprints footprints;
        [SerializeField] private bool enabledForActTwo;
        [SerializeField] private Transform hummingEmitterPoint;

        private AudioSource _audioSource;
        private bool _searching;
        private bool _played;

        private void Awake()
        {
            _audioSource = GetComponent<AudioSource>();
            SpatialAudio.Route(_audioSource,"Voice","Shanty",true);
            _audioSource.playOnAwake = false;

            if (!shanty) shanty = LoadAudio("Voice_Crane_CellarShanty.wav");
        }

        private void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
        }

        private void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
        }

        private void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A2-B01" || e.Id == "A4-B02") _searching = true;
        }

        internal void Restore(bool played)
        {
            _searching = true;
            _played = played;
        }

        [SerializeField, Min(1)] float soundRadius = 10;
        [SerializeField, Range(0,1)] float approachVolume = .48f;
        bool approachHeard;
        void Update()
        {
            if (!enabledForActTwo || !_searching || _played || approachHeard || Time.timeScale == 0) return;
            var view = Camera.main;
            if (!view || (view.transform.position - transform.position).sqrMagnitude > soundRadius * soundRadius) return;
            approachHeard = true;
            GameEvents.RaiseAudioCue(new("footstep.water.walk.01", transform.position, approachVolume, .88f));
        }

        private void OnTriggerStay(Collider other)
        {
            if (!enabledForActTwo || !_searching || _played) return;
            var player = other.GetComponent<FirstPersonController>();
            if (!player) return;

            _played = true;

            // Trigger flashlight flicker when stepping into deep cellar corridor
            var flashlight = player.GetComponentInChildren<FlashlightController>();
            if (flashlight)
            {
                flashlight.TriggerFlicker(1.6f, 6);
            }

            var line = new DialogueLine("Thomas Crane", "(low, wet baritone humming 'Leave Her, Johnny')")
            {
                clip = shanty,
                voiceEmitter = _audioSource,
                duration = shanty != null ? shanty.length : 8f
            };
            GameEvents.RequestDialogue(line);

            GameEvents.RaiseStorySignal("cellar-hum");
            if (footprints) footprints.Reveal();
        }

        private static AudioClip LoadAudio(string filename)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(filename);
            var res = Resources.Load<AudioClip>($"Audio/{name}") ?? Resources.Load<AudioClip>(name);
            if (res != null) return res;
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/{filename}")
                ?? UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/_Project/Audio/Voice/{filename}");
#else
            return null;
#endif
        }
    }
}
