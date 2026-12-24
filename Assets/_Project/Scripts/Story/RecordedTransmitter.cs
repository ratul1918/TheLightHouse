using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RecordedTransmitter : MonoBehaviour, IInteractable, IPhysicalControls
    {
        internal const string MartaRecordingVoiceId = "A4_MARTA_REVEAL_001";
        [SerializeField] private Voice.VoiceLine martaVoiceLine;
        [SerializeField] private AudioClip loopingGreeting;
        [SerializeField, Min(0f)] private float subtitleDistance = 5f;
        [SerializeField] private float repeatInterval = 6f;
        [SerializeField] private float radioNoise = 7f;
        [SerializeField, Min(0f)] private float speakerOffset = .16f;

        [SerializeField] HiddenCellarRoom access;
        [SerializeField] Renderer playbackIndicator;
        private bool revealed;
        private bool reconstruction, wasPlaying, wasPowered;
        internal bool CanReconstruct => Accessible && !revealed && loopingGreeting;
        internal AudioClip ReconstructionClip => CanReconstruct ? loopingGreeting : null;
        internal string ReconstructionText => greeting?.text;
        internal bool ReconstructionPending => SubtitleUI.Instance && SubtitleUI.Instance.IsPending(greeting);

        internal void BeginReconstruction()
        {
            reconstruction = true;
            wasPlaying = playing;
            wasPowered = powered;
            powered = true;
            playing = false;
            if (SubtitleUI.Instance) SubtitleUI.Instance.Skip(greeting);
            UpdatePlayback();
        }

        internal void ToggleReconstructionPower()
        {
            if (!reconstruction) return;
            powered = !powered;
            GameEvents.RaiseAudioCue(new("device.tape.button", transform.position, .52f));
            UpdatePlayback();
        }

        internal bool PlayReconstruction(out float duration)
        {
            duration = 0;
            if (!reconstruction || !CanReconstruct) return false;
            powered = playing = true;
            UpdatePlayback();
            GameEvents.RaiseAudioCue(new("device.tape.button", transform.position, .46f, 1.03f));
            GameEvents.RequestDialogue(greeting);
            duration = loopingGreeting.length;
            return true;
        }

        internal void EndReconstructionPlayback(bool confirm)
        {
            if (!reconstruction || !IsPlaying) return;
            GameEvents.RaiseAudioCue(new("device.tape.button", transform.position, .54f, .91f));
            if (confirm) StopTape();
            else
            {
                playing = false;
                if (SubtitleUI.Instance) SubtitleUI.Instance.Skip(greeting);
                UpdatePlayback();
            }
        }

        internal void ExitReconstruction()
        {
            if (!reconstruction) return;
            EndReconstructionPlayback(false);
            reconstruction = false;
            if (!revealed)
            {
                playing = wasPlaying;
                powered = wasPowered;
                UpdatePlayback();
            }
        }
        private bool powered = true;
        private bool playing = true;
        private MaterialPropertyBlock indicator;
        public bool HasDiscovered => revealed;
        internal bool IsPowered => powered;
        internal float PlaybackFraction => IsPlaying && loopingGreeting && DeviceAccessible
            ? Mathf.Clamp01((Time.time - nextRepeat + repeatInterval) / loopingGreeting.length) : 0f;
        bool DeviceAccessible => Accessible && nextRepeat > 0f;
        internal void StopDemoPlayback() { playing = false; UpdatePlayback(); }
        public bool IsPlaying => powered && playing && Accessible;
        bool Unspliced => investigation && !revealed && !reconstruction;
        StoryDirector investigation;
        bool Accessible => (!access || access.IsRevealed) && (!investigation || investigation.HasCompleted("A4-B02"));
        private float nextRepeat;
        private DialogueLine greeting;
        [SerializeField] private Transform demoListener;
        private Transform player;

        public Voice.VoiceLine MartaVoiceLine => martaVoiceLine;
        public string Prompt => Describe(2);
        public bool RequiresHold => false;

        private void Awake()
        {
            if (gameObject.scene.name == "Act4") investigation = FindAnyObjectByType<StoryDirector>();
            var bank = transform.Find("Recorder switch bank");
            FaceControlsTowardEntrance(bank);
            var source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            if (bank)
            {
                var speaker = new GameObject("Tape speaker").transform;
                speaker.SetParent(bank, false);
                speaker.position = bank.position + bank.forward * speakerOffset;
                source = speaker.gameObject.AddComponent<AudioSource>();
                source.priority = 18;
            }
            var library = Voice.VoiceDatabase.LoadRuntime();
            if (!martaVoiceLine && library) martaVoiceLine = library.GetLine(MartaRecordingVoiceId);
            if (martaVoiceLine && martaVoiceLine.Clip) loopingGreeting = martaVoiceLine.Clip;
            if (martaVoiceLine && martaVoiceLine.LineId == "A1_MARTA_001")
            {
                var tape = Resources.Load<AudioClip>("Audio/A1_MARTA_001_Tape");
                if (tape) loopingGreeting = tape;
            }
            greeting = new DialogueLine("Marta (recording)", martaVoiceLine ? martaVoiceLine.Text : "Daniel Hale. You made good time.")
            {
                clip = loopingGreeting,
                voiceEmitter = source
            };
            if (loopingGreeting) repeatInterval = Mathf.Max(repeatInterval, loopingGreeting.length + .5f);
            source.loop = false;
            source.playOnAwake = false;
            SpatialAudio.Route(source, "Radio", "World");
        }

        void FaceControlsTowardEntrance(Transform bank)
        {
            if (!access || !bank) return;

            Vector3 facing = Vector3.ProjectOnPlane(bank.forward, Vector3.up).normalized;
            Vector3 entrance = access.transform.position - transform.position;
            if (Vector3.Dot(facing, entrance) >= 0f) return;

            Vector3 offset = bank.position - transform.position;
            bank.SetPositionAndRotation(bank.position - 2f * Vector3.Project(offset, facing),
                Quaternion.AngleAxis(180f, Vector3.up) * bank.rotation);
        }

        internal void RestoreStopped()
        {
            revealed = true;
            playing = false;
            UpdatePlayback();
        }

        public bool CanOperate(int control) => Accessible && (control switch
        {
            0 => true,
            1 => powered && !playing,
            2 => IsPlaying,
            _ => false
        });

        public string Describe(int control) => !Accessible ? null : control switch
        {
            0 when Unspliced => "Inspect damaged archive reel",
            0 => powered ? "Power off recorder" : "Power on recorder",
            _ when Unspliced => "Repair damaged archive reel",
            1 => !powered ? "Playback · power is off" : IsPlaying ? "Tape playing" : "Play Marta's recording",
            _ => IsPlaying ? "Stop the recorder" : "The recorder is stopped"
        };

        public DanielCue Pose(int control) => control == 0 ? DanielCue.SwitchToggle : DanielCue.ButtonPress;

        public void Operate(int control)
        {
            if (!Accessible || Unspliced) return;
            if (control == 0)
            {
                GameEvents.RaiseAudioCue(new("device.tape.button", transform.position, .52f));
                if (powered && IsPlaying) StopTape();
                powered = !powered;
                UpdatePlayback();
            }
            else if (control == 1 && powered && !playing)
            {
                GameEvents.RaiseAudioCue(new("device.tape.button", transform.position, .46f, 1.03f));
                playing = true;
                nextRepeat = 0;
                UpdatePlayback();
            }
            else if (control == 2 && IsPlaying)
            {
                GameEvents.RaiseAudioCue(new("device.tape.button", transform.position, .54f, .91f));
                StopTape();
            }
        }

        void UpdatePlayback()
        {
            if (SpatialAudio.Instance)
            {
                bool audible = Accessible && IsPlaying;
                SpatialAudio.Instance.Loop("device.reels", this, transform.position, audible ? .35f : 0);
                SpatialAudio.Instance.Loop("device.hiss", this, transform.position, audible ? .175f : 0);
            }
            if (playbackIndicator)
            {
                indicator ??= new MaterialPropertyBlock();
                playbackIndicator.GetPropertyBlock(indicator);
                indicator.SetColor("_BaseColor", IsPlaying ? new Color(.27f, .8f, .3f) : new Color(.16f, .065f, .048f));
                playbackIndicator.SetPropertyBlock(indicator);
            }
        }

        void OnDisable()
        {
            playing = false;
            UpdatePlayback();
            if (SubtitleUI.Instance && greeting != null) SubtitleUI.Instance.Skip(greeting);
        }

        private void Start()
        {
            var controller = FindAnyObjectByType<FirstPersonController>();
            player = controller ? controller.transform : demoListener;
            UpdatePlayback();
        }

        private void Update()
        {
            if (reconstruction || !Accessible || !IsPlaying || Time.time < nextRepeat) return;
            nextRepeat = Time.time + repeatInterval;
            UpdatePlayback();
            if (!Unspliced && player && (player.position - transform.position).sqrMagnitude <= subtitleDistance * subtitleDistance &&
                (!SubtitleUI.Instance || !SubtitleUI.Instance.IsPending(greeting)))
                GameEvents.RequestDialogue(greeting);
            GameEvents.RaiseNoiseEmitted(new(transform.position, radioNoise, gameObject));
        }

        public void Interact() => Operate(2);

        void StopTape()
        {
            playing = false;
            if (SubtitleUI.Instance) SubtitleUI.Instance.Skip(greeting);
            UpdatePlayback();
            if (revealed || Unspliced) return;
            revealed = true;
            GameEvents.RequestDialogue(new("Daniel", "The exact same line. It was recorded."));
            GameEvents.RaiseStorySignal("marta-recording");
        }

        public void StopInteract() { }
    }
}
