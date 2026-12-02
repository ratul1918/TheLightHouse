using System.Collections;
using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class Boatman : MonoBehaviour
    {
        [SerializeField] private FirstPersonController player;
        [SerializeField] private SubtitleUI subtitles;
        [SerializeField] private Transform boat;
        [SerializeField] private Vector3 departureOffset = new(-5, 0, -35);
        [SerializeField] private float departureSeconds = 12f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip line1Clip;
        [SerializeField] private AudioClip line2Clip;

        [SerializeField] private DialogueLine[] warnings =
        {
            new("Boatman", "Crane's missed three weeks of calls. Could be the set. Could be worse."),
            new("Boatman", "Light the lamp before dark. And if you hear singing—don't answer it."),
            new("Daniel", "When do you come back?"),
            new("Boatman", "Morning. If the light's on.")
        };

        [SerializeField] private bool finaleMode;
        [SerializeField] private Vector3 passengerPosition = new(0f, .75f, -.6f);
        private bool departed;

        private void Awake()
        {
            if (Time.timeScale <= 0f) Time.timeScale = 1.0f;
            if (!audioSource) audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            SpatialAudio.Route(audioSource,"Voice","World");
            audioSource.playOnAwake = false;

            if (!player) player = FindAnyObjectByType<FirstPersonController>();
            if (!subtitles) subtitles = FindAnyObjectByType<SubtitleUI>() ?? SubtitleUI.Instance;
            if (!boat)
            {
                var boatGo = GameObject.Find("Boat");
                if (boatGo) boat = boatGo.transform;
            }

            if (warnings != null && warnings.Length >= 2)
            {
                if (line1Clip) warnings[0].clip = line1Clip;
                if (line2Clip) warnings[1].clip = line2Clip;
            }
        }

        private void OnDisable()
        {
            // Unconditional recovery if component or object disabled mid-sequence
            ReleasePlayerControls();
            FerryAudio(0f, 0f);
            GameEvents.RaiseBoatmanPresentationChanged(this, BoatmanPose.SeatedIdle);
        }

        private void OnDestroy()
        {
            ReleasePlayerControls();
        }

        internal bool ArrivalRestored { get; set; }

        private IEnumerator Start()
        {
            if (finaleMode) yield break;
            if (ArrivalRestored) { Depart(); yield break; }

            GameEvents.RaiseStorySignal("arrival");
            if (player) player.LockControls(this, timed: true);
            FerryAudio(.23f, .40f);

            // Dialogue runner with auto-advance timeout
            for (int i = 0; i < warnings.Length; i++)
            {
                yield return StartCoroutine(PlayDialogueLine(warnings[i], pointDuringLine: i == 1));
            }

            // Sequence Completion Guarantee:
            // Re-enable player movement and camera controls unconditionally
            ReleasePlayerControls();

            GameEvents.RaiseStorySignal("dock");
            if (boat) GameEvents.RaiseAudioCue(new("ferry.rope", boat.position, .52f));
            Depart();
        }

        public IEnumerator PlayDialogueLine(DialogueLine line, bool pointDuringLine = false)
        {
            if (line == null) yield break;

            Speak(line);
            bool boatmanSpeaking = line.speaker == "Boatman";
            if (boatmanSpeaking)
                GameEvents.RaiseBoatmanPresentationChanged(this, pointDuringLine ? BoatmanPose.Pointing : BoatmanPose.SeatedTalking);
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            while (subtitles && subtitles.IsPending(line))
            {
                yield return null;
                if ((keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
                     keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) ||
                    (mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    subtitles.Skip(line);
                    while (subtitles && subtitles.IsPending(line)) yield return null;
                }
            }
            if (boatmanSpeaking) GameEvents.RaiseBoatmanPresentationChanged(this, BoatmanPose.SeatedIdle);
        }

        internal void Speak(DialogueLine line)
        {
            if (line.speaker == "Boatman") line.voiceEmitter = audioSource;
            GameEvents.RequestDialogue(line);
        }

        private void ReleasePlayerControls()
        {
            if (player) player.UnlockControls(this);
        }

        public void Depart()
        {
            if (departed) return;
            departed = true;
            if (!finaleMode && !ArrivalRestored) GameEvents.RaiseBoatmanPresentationChanged(this, BoatmanPose.Waving);
            StopCoroutine(nameof(MoveBoat));
            StartCoroutine(MoveBoat());
        }

        internal bool CanDepartInFinale => finaleMode && boat && !departed;

        internal IEnumerator DepartInFinale(DialogueLine line)
        {
            if (!CanDepartInFinale) yield break;
            departed = true;
            yield return PlayDialogueLine(line);
            if (player && player.TryGetComponent<CharacterController>(out var capsule))
            {
                capsule.enabled = false;
                player.transform.SetParent(boat, false);
                player.transform.SetLocalPositionAndRotation(passengerPosition, Quaternion.identity);
            }
            if (audioSource && !audioSource.transform.IsChildOf(boat))
                audioSource.transform.SetParent(boat, true);
            yield return MoveBoat();
        }

        private IEnumerator MoveBoat()
        {
            if (!boat) yield break;
            Vector3 start = boat.position;
            Quaternion facingAtDock = boat.rotation;
            Vector3 direction = Vector3.ProjectOnPlane(departureOffset, Vector3.up);
            Quaternion outbound = direction.sqrMagnitude > .01f ? Quaternion.LookRotation(direction) : facingAtDock;
            float elapsed = 0;
            while (elapsed < departureSeconds)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / departureSeconds);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.13f, .52f, progress));
                boat.SetPositionAndRotation(Vector3.Lerp(start, start + departureOffset, progress),
                    Quaternion.Slerp(facingAtDock, outbound, turn));
                FerryAudio(.43f, .51f);
                yield return null;
            }
            FerryAudio(0f, 0f);
        }

        void FerryAudio(float engine, float hull)
        {
            var audio = SpatialAudio.Instance;
            if (!audio || !boat) return;
            audio.Loop("ferry.engine", this, boat.position, engine);
            audio.Loop("ferry.hull", this, boat.position, hull);
        }

    }
}
