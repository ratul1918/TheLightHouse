using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public sealed class ShorelineEnding : MonoBehaviour
    {
        [SerializeField] private FinaleSettings settings;
        [SerializeField] private LullabyAsset lullaby;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private Transform crane;
        [SerializeField] private Transform waterPose;
        [SerializeField] private Transform beam;
        [SerializeField] private AudioSource craneAudioSource;
        [SerializeField] private AudioClip farewellClip;

        private bool available;
        private bool played;
        [SerializeField, Range(.1f,.8f)] float kneelPortion = .40f;
        internal bool IsPresenting { get; private set; }

        static bool SkipRequested() => Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.startButton.wasPressedThisFrame == true;

        private void Awake()
        {
            if (crane && !craneAudioSource)
            {
                craneAudioSource = crane.GetComponent<AudioSource>() ?? crane.gameObject.AddComponent<AudioSource>();
                craneAudioSource.spatialBlend = 1.0f; // 3D spatial on Crane
                craneAudioSource.minDistance = 2.0f;
                craneAudioSource.maxDistance = 25.0f;
                craneAudioSource.rolloffMode = AudioRolloffMode.Logarithmic;
                craneAudioSource.playOnAwake = false;
            }

            SpatialAudio.Route(craneAudioSource,"Voice","Shanty",true);
            if (!farewellClip) farewellClip = LoadAudio("Voice_Crane_ShorelineFarewell.wav");

            if (lullaby)
            {
                lullaby.finalLine = "Time for us to leave her...";
                if (farewellClip) lullaby.finalLineClip = farewellClip;
            }
        }

        private void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        private void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            IsPresenting = false;
            ReleaseControls();
        }

        private void ReleaseControls()
        {
            if (!player) return;
            player.UnlockControls(this);
            player.SetPeekLimits(0, 0);
        }

        private void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A5-B04") available = true;
        }

        internal void RestoreAvailability() => available = true;

        private void OnTriggerStay(Collider other)
        {
            if (available && !played && other.GetComponent<FirstPersonController>())
            {
                StartCoroutine(Sequence());
            }
        }

        private IEnumerator Sequence()
        {
            played = IsPresenting = true;
            if (player)
            {
                player.LockControls(this, timed: true);
                player.SetPeekLimits(settings ? settings.shorelineLookYaw : 30f, settings ? settings.shorelineLookPitch : 15f);
            }

            var daniel = new DialogueLine("Daniel", "You kept me from the water.");
            var hum = new DialogueLine("Thomas Crane", "(Crane hums, steady now)") { voiceEmitter = craneAudioSource };
            GameEvents.RequestDialogue(daniel);
            GameEvents.RequestDialogue(hum);

            AudioClip clipToPlay = (lullaby && lullaby.finalLineClip) ? lullaby.finalLineClip : farewellClip;
            string speechText = (lullaby && !string.IsNullOrEmpty(lullaby.finalLine)) ? lullaby.finalLine : "Time for us to leave her...";

            var farewellLine = new DialogueLine("Thomas Crane", speechText)
            {
                clip = clipToPlay,
                voiceEmitter = craneAudioSource,
                duration = clipToPlay != null ? clipToPlay.length : 5.0f
            };
            GameEvents.RequestDialogue(farewellLine);

            if (crane) GameEvents.RaiseCraneAnimationRequested(crane, CraneAnimationCue.Farewell);
            Vector3 start = crane ? crane.position : Vector3.zero;
            float duration = settings ? settings.shorelineSequenceDuration : 9f;
            float t = 0;

            bool skipped = false;
            while (t < duration && !(skipped = SkipRequested()))
            {
                t += Time.deltaTime;
                float p = t / duration;
                float sink = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(kneelPortion, 1f, p));
                if (waterPose && crane) crane.position = Vector3.Lerp(start, waterPose.position, sink);
                if (beam) beam.Rotate(Vector3.up, (settings ? settings.finalBeamSweepDegrees : 360f) * Time.deltaTime / duration);
                yield return null;
            }

            while (!skipped && SubtitleUI.Instance && SubtitleUI.Instance.IsPending(farewellLine))
            {
                skipped = SkipRequested();
                yield return null;
            }
            if (skipped && SubtitleUI.Instance)
            {
                SubtitleUI.Instance.Skip(daniel);
                SubtitleUI.Instance.Skip(hum);
                SubtitleUI.Instance.Skip(farewellLine);
            }
            if (waterPose && crane) crane.position = waterPose.position;
            if (crane) crane.gameObject.SetActive(false);
            IsPresenting = false;
            ReleaseControls();
            GameEvents.RaiseStorySignal("last-line");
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
