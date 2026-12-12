using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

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
        [SerializeField, Min(0f)] private float openingPanSeconds = .72f;
        private bool skip;
        private Transform arrivalCamera;
        private Quaternion dockCameraRotation;
        internal bool IsPresenting { get; private set; }

        void Update()
        {
            if (IsPresenting && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                Gamepad.current?.startButton.wasPressedThisFrame == true)) skip = true;
        }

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
            IsPresenting = false;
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
            if (!ArrivalRestored && !TryGetComponent<ArrivalEcho>(out _)) gameObject.AddComponent<ArrivalEcho>();
            if (ArrivalRestored) { Depart(); yield break; }

            IsPresenting = true;
            skip = false;
            GameEvents.RaiseStorySignal("arrival");
            var options = GameSettingsManager.Instance?.CurrentOptions;
            var face = GetComponent<BoatmanPresentation>()?.Face;
            bool frameBoatman = player && face && options?.reducedCameraShake != true &&
                options?.motionSicknessReduction != true;
            if (frameBoatman) arrivalCamera = player.GetComponentInChildren<Camera>()?.transform;
            if (player) player.LockControls(this, lockLook: arrivalCamera, timed: true);
            FerryAudio(.23f, .40f);
            if (arrivalCamera)
            {
                dockCameraRotation = arrivalCamera.localRotation;
                var point = Quaternion.LookRotation(face.position - arrivalCamera.position);
                var local = arrivalCamera.parent ? Quaternion.Inverse(arrivalCamera.parent.rotation) * point : point;
                yield return PanArrivalCamera(local);
            }

            // Dialogue runner with auto-advance timeout
            for (int i = 0; i < warnings.Length && !skip; i++)
            {
                yield return StartCoroutine(PlayDialogueLine(warnings[i], pointDuringLine: i == 1));
            }

            if (arrivalCamera && !skip) yield return PanArrivalCamera(dockCameraRotation);
            IsPresenting = false;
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
                if (skip || (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame ||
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

        private IEnumerator PanArrivalCamera(Quaternion target)
        {
            var start = arrivalCamera.localRotation;
            for (float elapsed = 0; arrivalCamera && !skip && elapsed < openingPanSeconds; elapsed += Time.deltaTime)
            {
                arrivalCamera.localRotation = Quaternion.Slerp(start, target, Mathf.SmoothStep(0, 1, elapsed / openingPanSeconds));
                yield return null;
            }
            if (arrivalCamera && !skip) arrivalCamera.localRotation = target;
        }

        private void ReleasePlayerControls()
        {
            if (arrivalCamera)
            {
                arrivalCamera.localRotation = dockCameraRotation;
                arrivalCamera = null;
            }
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
            IsPresenting = true;
            skip = false;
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
            IsPresenting = false;
        }

        private IEnumerator MoveBoat()
        {
            if (!boat) yield break;
            Vector3 start = boat.position;
            Quaternion facingAtDock = boat.rotation;
            Vector3 direction = Vector3.ProjectOnPlane(departureOffset, Vector3.up);
            Quaternion outbound = direction.sqrMagnitude > .01f ? Quaternion.LookRotation(direction) : facingAtDock;
            float elapsed = 0;
            while (elapsed < departureSeconds && !(finaleMode && skip))
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / departureSeconds);
                float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.13f, .52f, progress));
                float travel = progress * progress * (3f - 2f * progress);
                boat.SetPositionAndRotation(Vector3.Lerp(start, start + departureOffset, travel),
                    Quaternion.Slerp(facingAtDock, outbound, turn));
                FerryAudio(Mathf.Lerp(.23f,.43f,travel), Mathf.Lerp(.31f,.51f,travel));
                yield return null;
            }
            boat.SetPositionAndRotation(start + departureOffset, outbound);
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
