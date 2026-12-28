using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RadioSignalTracker : MonoBehaviour, IInteractable, IDanielInteractionPose
    {
        [SerializeField] Transform player;
        [SerializeField] Transform transmitter;
        [SerializeField] InputActionAsset inputActions;
        [SerializeField] ActFourSettings settings;
        [SerializeField] Slider needle;
        [SerializeField] AudioClip staticLoop;
        [SerializeField, Range(0f,1f)] float targetFrequency=.68f;
        [SerializeField, Range(0f,1f)] float startingFrequency=.2f;
        [SerializeField] float minimumPitch=.75f;
        [SerializeField] float maximumPitch=1.35f;
        [SerializeField, Range(0f,1f)] float maximumVolume=.55f;
        InputAction tuneLeft,tuneRight,scroll;
        AudioSource source;
        FirstPersonController playerController;
        float frequency, nextDial;
        RadioReceiver receiver;
        [SerializeField,Range(0,1)] float residualNoise=.025f;
        [SerializeField,Range(0,1)] float dialGain=.076f;
        [SerializeField,Min(.05f)] float captureWidth=.27f;
        float clarity;
        bool triedPreview;
        [SerializeField, Min(.01f)] float dialInterval = .13f;
        bool active,held,reported;
        public string Prompt=>!isActiveAndEnabled ? null : active?"Stop tuning":"Tune Marta's radio";
        public bool RequiresHold=>false;
        public float Frequency => frequency;
        internal float Strength { get; private set; }
        internal bool SignalLocated => reported;
        internal bool PopupTuning { get; set; }
        internal void StopPanelTuning() { PopupTuning = false; EndTuning(); }
        internal void MoveDial(float direction) => Tune(0f, direction * (settings ? settings.tuningWheelStep : 0f));
        const string RecoveredKey = "signal-escape";
        public bool IsTuning => active;

        StoryDirector investigation;
        internal string RecoveryHint
        {
            get
            {
                if (!investigation) return "Follow the signal into the cellar.";
                if (!investigation.HasCompleted("A4-B01")) return "Read the Marguerite page.";
                if (!investigation.HasCompleted("A4-B02")) return "Read the lighthouse page in the storeroom.";
                return investigation.HasCompleted("A4-B03") ? "The recording is already in your journal." :
                    "Follow the signal into the cellar.";
            }
        }
        void Start()
        {
            if (gameObject.scene.name == "Act4") investigation = FindAnyObjectByType<StoryDirector>();
            var save = FindAnyObjectByType<SaveSystem>();
            if (save && save.ReadPhysicalState(RecoveredKey) == "1")
            {
                reported = true;
                frequency = targetFrequency;
            }
        }

        [SerializeField, Min(.2f)] float lockSeconds = 1.25f;
        internal float LockSeconds => lockSeconds;
        internal float DialError => frequency - targetFrequency;
        internal float CaptureBand => settings ? settings.tuningTolerance : 0;
        internal void Scan(float delta)
        {
            if (!PopupTuning)
            {
                if (!active) Interact();
                StopInteract();
                PopupTuning = true;
                triedPreview = true;
            }
            Tune(0, delta);
        }

        internal bool RecoverSignal()
        {
            if (!isActiveAndEnabled || reported || !settings || !player || !transmitter ||
                (player.position - transform.position).sqrMagnitude > tuningReach * tuningReach) return false;
            if (investigation && (!PopupTuning || Mathf.Abs(DialError) > CaptureBand * .1f)) return false;
            PopupTuning = false;
            if (!active) Interact();
            StopInteract();
            triedPreview=true;
            Tune(0, targetFrequency - frequency);
            StopPanelTuning();
            if (!reported) return false;
            if (!investigation) GetComponent<Radio>()?.ReplayKnownTransmission();
            return true;
        }
        [SerializeField] Transform tuningGrip;
        [SerializeField] float tuningReach = 3.3f;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.RadioTune;
        Transform IDanielInteractionPose.ViewmodelAnchor => tuningGrip;

        void Awake()
        {
            if (gameObject.scene.name == "Act5")
            {
                if (needle) needle.gameObject.SetActive(false);
                enabled = false;
                return;
            }
            source=GetComponent<AudioSource>();frequency=startingFrequency;
            if (player) playerController = player.GetComponentInParent<FirstPersonController>();
            var playerMap=inputActions?.FindActionMap("Player");tuneLeft=playerMap?.FindAction("TuneLeft");tuneRight=playerMap?.FindAction("TuneRight");
            scroll=inputActions?.FindActionMap("UI")?.FindAction("ScrollWheel");
            source.playOnAwake=false;source.loop=true;source.clip=staticLoop;SpatialAudio.Route(source,"Radio","World");
            if(needle)needle.gameObject.SetActive(false);
        }
        void OnEnable(){tuneLeft?.Enable();tuneRight?.Enable();scroll?.Enable();GameEvents.ViewmodelInteractionChanged+=OtherInteraction;}
        void OnDisable(){tuneLeft?.Disable();tuneRight?.Disable();scroll?.Disable();GameEvents.ViewmodelInteractionChanged-=OtherInteraction;EndTuning();}
        void OtherInteraction(Interactor owner, IInteractable target, bool started)
        {
            if (active && started && !ReferenceEquals(target, this)) EndTuning();
        }
        void EndTuning()
        {
            if(receiver) receiver.StopPreview();
            active = held = false;
            if (needle) needle.gameObject.SetActive(false);
            if (source) source.Stop();
            if (SpatialAudio.Instance) SpatialAudio.Instance.Loop("device.static", this, transform.position, 0f);
        }
        void Update()
        {
            if(!active||!player||!transmitter||!settings)return;
            if ((player.position - transform.position).sqrMagnitude > tuningReach * tuningReach ||
                (player.TryGetComponent<PlayerHealthState>(out var health) && health.IsCaught))
            {
                EndTuning();
                return;
            }
            if (PopupTuning || Time.timeScale <= 0f || (playerController && playerController.InteractionBlocked && !PopupTuning)) return;
            float axis=(tuneRight?.ReadValue<float>()??0f)-(tuneLeft?.ReadValue<float>()??0f);
            float wheel=scroll?.ReadValue<Vector2>().y??0f;
            float wheelDelta = Mathf.Abs(wheel) > .01f ? Mathf.Sign(wheel) * settings.tuningWheelStep : 0f;
            Tune(axis, wheelDelta);
        }

        void Tune(float axis, float wheel)
        {
            if (!active || !settings || !player || !transmitter || Time.timeScale <= 0f) return;
            if ((Mathf.Abs(axis) > .01f || Mathf.Abs(wheel) > .001f) && Time.time >= nextDial)
            {
                nextDial = Time.time + dialInterval;
                GameEvents.RaiseAudioCue(new("device.dial", transform.position, dialGain));
            }
            frequency = Mathf.Clamp01(frequency + axis * settings.tuningSpeed * Time.deltaTime + wheel);
            float tuning=Mathf.Clamp01(1f-Mathf.Abs(frequency-targetFrequency)/Mathf.Max(.001f,settings.tuningTolerance));
            float proximity=1f-Mathf.Clamp01(Vector3.Distance(player.position,transmitter.position)/settings.signalRange);
            float strength = Strength = tuning * proximity;
            if(needle)needle.value=strength;
            // The wider audible band helps locate the station. Only the original
            // narrow tolerance and proximity calculation govern the puzzle.
            float audible=1-Mathf.Clamp01(Mathf.Abs(frequency-targetFrequency)/captureWidth);
            float reception=Mathf.SmoothStep(0,1,audible)*Mathf.Lerp(.83f,1,proximity);
            clarity=Mathf.Lerp(clarity,reception,1-Mathf.Exp(-Time.deltaTime*11));
            if(!investigation && !triedPreview && (!SubtitleUI.Instance || !SubtitleUI.Instance.Busy))
            {
                var database=Voice.VoiceDatabase.LoadRuntime();
                var known=database ? database.GetLine("A1_MARTA_001") : null;
                if(known && known.Clip)
                {
                    receiver=RadioReceiver.For(transform,true);
                    receiver.Key(known.Clip,true);
                }
                triedPreview=true;
            }
            if(receiver) receiver.Tune(clarity);
            float pitch = Mathf.Lerp(minimumPitch, maximumPitch, clarity);
            float interference=maximumVolume*Mathf.Lerp(1,residualNoise,clarity);
            interference*=.92f+.08f*Mathf.Sin(Time.time*17.3f);
            if (SpatialAudio.Instance && SpatialAudio.Instance.HasClip("device.static"))
                SpatialAudio.Instance.Loop("device.static", this, transform.position, interference, pitch);
            else { source.volume = interference; source.pitch = pitch; }
            if (!PopupTuning && !reported && tuning > .9f)
            {
                reported = true;
                GameEvents.RaiseStorySignal("signal-tuned");
                FindAnyObjectByType<SaveSystem>()?.WritePhysicalState(RecoveredKey, "1");
                if (!investigation || investigation.HasCompleted("A4-B02") && !investigation.HasCompleted("A4-B03"))
                    GameEvents.RaiseObjectiveChanged("Follow the signal into the cellar");
            }
        }
        public void Interact()
        {
            if(!isActiveAndEnabled || held) return;
            if(active) { EndTuning(); held=true; return; }
            active=held=true;
            triedPreview=false;
            clarity=0;
            if(needle) needle.gameObject.SetActive(true);
            if(staticLoop && (!SpatialAudio.Instance || !SpatialAudio.Instance.HasClip("device.static"))) source.Play();
        }
        public void StopInteract()=>held=false;
    }
}
