using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter))]
    public sealed class CrankStation : MonoBehaviour, IInteractable, IDanielInteractionPose, IInteractionRelease, IInteractionProgress
    {
        [SerializeField] private string prompt = "Crank lamp (hold)";
        [SerializeField] private LampController lamp;
        [SerializeField] private NoiseEmitter noiseEmitter;
        [SerializeField, Min(0f)] private float fuelPerSecond = 8f;
        [SerializeField, Min(0f)] private float noiseLoudness = 20f;
        [SerializeField, Min(0.1f)] private float noiseInterval = 1f;

        private float nextNoiseTime;
        private float nextEffortAudioTime;
        private bool isCranking;
        [SerializeField] private StormSettings stormSettings;
        [SerializeField] private PlayerStamina stamina;
        [SerializeField] private Transform handle;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip effortClip;
        [SerializeField, Range(0f, 1f)] float strainThreshold = .2f;
        [SerializeField, Range(0f, 1f)] float gearGain = .65f;
        [SerializeField, Range(0f, 1f)] float chainGain = .4f;
        private float speed;
        private float recoveryUntil;
        [SerializeField] bool rhythmEnabled;
        [SerializeField] bool emergencyOnly;
        [SerializeField, Min(.2f)] float beatSeconds = .85f;
        [SerializeField, Min(.05f)] float timingWindow = .20f;
        [SerializeField, Min(.05f)] float accessibleWindow = .35f;
        [SerializeField, Min(.08f)] float holdDelay = .27f;
        bool pressing;
        float pressStartedAt;
        float lastStroke = float.NegativeInfinity;
        float visualMomentum;
        [SerializeField, Range(.04f,.25f)] float strokeResponse = .11f;
        float strokeVelocity;
        float strokeAnglePending;
        internal bool HealthyLight => lamp && lamp.CurrentState == LampState.CrankPowered;
        internal bool Winded => Time.time < recoveryUntil;
        internal bool RecentStroke => rhythmEnabled && Time.time - lastStroke < .18f;
        float feedbackUntil;
        string rhythmFeedback;
        public float Speed=>speed;
        /// <summary>A steady rhythm counts as turning just as holding does.</summary>
        internal bool Turning => isCranking && speed > .02f || rhythmEnabled && Time.time - lastStroke < beatSeconds * 1.7f;
        internal int MinimumCharge => stormSettings ? Mathf.CeilToInt(100*stormSettings.healthyThreshold) : 0;
        internal float Cadence => beatSeconds;
        internal float GeneratedChargeTotal { get; private set; }
        // Lamp decay can run in the same frame as the stroke, before the next UI tick.
        internal bool ReachedCapacity { get; private set; }
        internal float Charge => lamp ? lamp.Charge : 0f;
        internal string PulseCue => lamp ? lamp.PulseCue() : "";
        internal float StaminaFraction => stamina ? stamina.Normalized : 1f;
        internal bool CanUse => lamp && !Broken && !KeeperChoice.Pending && (!emergencyOnly || lamp.ChargeMode);
        public float PresentationAngle { get; private set; }
        [SerializeField] Transform rightGrip, leftGrip;
        [SerializeField] Vector3 braceOffset = new(-.14f, .07f, .008f);
        GameplayPropVisual crankVisual;
        Transform brace;
        Transform crankPivot;
        internal Transform LeftGrip => brace ? brace : leftGrip;
        internal Transform RightGrip => rightGrip;
        internal Vector3 GripFacing => crankVisual ? crankVisual.CrankFacing(rightGrip) : transform.forward;
        internal Transform CrankPivot => crankPivot;
        internal bool PresentsTo(Vector3 viewpoint) => !crankVisual || Vector3.Dot(viewpoint - rightGrip.position, GripFacing) > 0f;
        private void Update()
        {
            if (!lamp) return;
            visualMomentum = Mathf.MoveTowards(visualMomentum, 0, Time.deltaTime * 3f);
            UpdateCrankAudio(lamp.ChargeMode ? Mathf.Max(speed, visualMomentum) : isCranking ? 1f : 0f, lamp.Charge);
            if(!lamp.ChargeMode||!stormSettings)return;
            if(!isCranking)speed=Mathf.MoveTowards(speed,0,stormSettings.crankDeceleration*Time.deltaTime);
            // Ease the remaining angular travel. Charge and noise still commit on the stroke.
            float strokeAngle = 0;
            if (strokeAnglePending > 0 && Time.deltaTime > 0)
            {
                float remaining = Mathf.SmoothDamp(strokeAnglePending, 0, ref strokeVelocity, strokeResponse);
                if (remaining < .01f) { remaining = 0; strokeVelocity = 0; }
                strokeAngle = strokeAnglePending - remaining;
                strokeAnglePending = remaining;
            }
            float turn = speed * stormSettings.handleDegreesPerSecond * Time.deltaTime + strokeAngle;
            PresentationAngle = Mathf.Repeat(PresentationAngle + turn, 360f);
            if (handle) handle.Rotate(Vector3.forward, turn);
            if (isCranking) AddMeasuredCharge(speed * stormSettings.chargeGain * Time.deltaTime);
            if(speed>0&&Time.time>=nextNoiseTime)
            {
                noiseEmitter.Emit(stormSettings.crankMaxNoise*stormSettings.crankNoiseCurve.Evaluate(speed));
                nextNoiseTime=Time.time+stormSettings.noiseInterval;
                if (speed > 0.25f && stamina && stamina.Normalized <= strainThreshold && Time.time >= nextEffortAudioTime && effortClip)
                {
                    nextEffortAudioTime = Time.time + effortClip.length + 4.8f;
                    GameEvents.RequestDialogue(new DialogueLine("Daniel", "(strained physical exertion grunt)")
                    {
                        clip = effortClip,
                        voiceEmitter = audioSource
                    });
                }
            }
        }

        void UpdateCrankAudio(float velocity, float charge)
        {
            var audio = SpatialAudio.Instance;
            if (!audio) return;
            float pitch = Mathf.Lerp(.61f, 1.29f, Mathf.SmoothStep(0,1,velocity));
            // The gearing comes under load as the dynamo reaches full charge.
            // Modulate only the existing spatial loop, never the simulation.
            if (storm && velocity > 0) pitch *= Mathf.Lerp(1.035f,.94f,charge);
            audio.Loop("device.crank.gear", this, transform.position, velocity * gearGain, pitch);
            audio.Loop("device.crank.chain", this, transform.position,
                velocity * chainGain * Mathf.Lerp(.65f, 1f, charge), pitch * Mathf.Lerp(.94f,.858f,charge));
        }

        public string Prompt => Broken ? Broken.PinHeld ? "Hold to fit the pin" : "The pin has sheared" : emergencyOnly && lamp && !lamp.ChargeMode
            ? "Emergency crank · generator still live" : rhythmEnabled && lamp && lamp.ChargeMode
            ? isCranking && StaminaFraction >= strainThreshold ? null : RhythmPrompt()
            : prompt;

        float TapTolerance()
        {
            var settings = GameSettingsManager.Instance;
            return settings && (settings.CurrentOptions.reducedStorm || settings.CurrentOptions.motionSicknessReduction)
                ? accessibleWindow : timingWindow;
        }

        string RhythmPrompt()
        {
            if (isCranking) return StaminaFraction < strainThreshold ? "Let go to rest" : "Hold to turn";
            return Winded || StaminaFraction < strainThreshold ? "Let go to rest" : "Hold to turn";
        }
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.HandCrank;
        Transform IDanielInteractionPose.ViewmodelAnchor => LeftGrip ? LeftGrip : handle;
        public bool RequiresHold => true;
        InteractionProgress? IInteractionProgress.Progress => Broken ? Broken.FitProgress : lamp && lamp.ChargeMode
            ? new InteractionProgress(lamp.Charge, HudRoot.Full ? $"Beacon charge · {lamp.Charge:P0}" : "") : null;

        private void FitIdleDynamo()
        {
            var housing = transform.Find("Crank Gearbox Housing");
            if (!housing || !housing.TryGetComponent<Renderer>(out var box) || !box.enabled ||
                GetComponentInChildren<GameplayPropVisual>(true)) return;

            // Clone only the visual. The staged station also contains a separate interaction owner and lights.
            var station = Resources.Load<GameObject>("DeviceShowcase/Stations/Dynamo");
            var artwork = station ? station.GetComponentInChildren<GameplayPropVisual>(true) : null;
            if (!artwork || !artwork.Anchor("CrankShaft")) return;
            var position = transform.position;
            position.y = LighthouseLayoutSettings.LanternDeckHeight + .02f;
            var model = Instantiate(artwork, position, transform.rotation * artwork.transform.localRotation);
            model.transform.localScale = Vector3.one;
            model.transform.SetParent(transform, true);
            foreach (var part in GetComponentsInChildren<Renderer>(true))
                if (part.name is "Crank Handle" or "Crank Gearbox Housing" or "Fresnel Spur Gear"
                    or "Iron Crank Crankshaft" or "Turned Wooden Crank Knob")
                    part.enabled = false;
        }

        bool storm;
        MiniGameScreen preparedPanel;
        internal MiniGameScreen TakePreparedPanel()
        {
            var view = preparedPanel;
            preparedPanel = null;
            return view;
        }

        void Start()
        {
            if (gameObject.scene.name is not ("Act3" or "Act5")) return;
            storm = gameObject.scene.name == "Act3";
        }

        void OnDestroy()
        {
            if (preparedPanel) Destroy(preparedPanel.gameObject);
        }

        private void Awake()
        {
            if (!rightGrip && gameObject.scene.name is "Act1" or "Act2")
                FitIdleDynamo();

            if (rightGrip && rightGrip.GetComponentInParent<GameplayPropVisual>() is { } visual)
            {
                crankVisual = visual;
                crankPivot = visual.Anchor("CrankShaft");
                if (crankPivot)
                {
                    Vector3 front = GripFacing;
                    brace = new GameObject("Dynamo casing brace").transform;
                    brace.SetParent(visual.transform, false);
                    brace.position = crankPivot.position + Vector3.Cross(front, Vector3.up).normalized * braceOffset.x
                        + Vector3.up * braceOffset.y + front * braceOffset.z;
                }
            }
            if (!noiseEmitter)
                noiseEmitter = GetComponent<NoiseEmitter>();
            if (!audioSource && !TryGetComponent(out audioSource))
                audioSource = gameObject.AddComponent<AudioSource>();
            SpatialAudio.Route(audioSource, "SFX", "Crank");
            audioSource.playOnAwake = false;
            if (!effortClip)
            {
                var library = Voice.VoiceDatabase.LoadRuntime();
                if (library && library.TryGetLine("REACT_DAN_CRANK_EFFORT", out var effort))
                    effortClip = effort.Clip;
            }
        }

        private void OnDisable()
        {
            strokeVelocity = strokeAnglePending = 0;
            StopInteract();
        }

        /// <summary>The storm has sheared the pin. Until a new one is in, the handle turns nothing.</summary>
        internal static StormSiege Broken { get; set; }
        static CrankStation inHand;
        internal static bool InHand => inHand && inHand.isCranking;
        bool refused;
        float lastAsked;
        /// <summary>Something tears his hands from it. He has to take hold again.</summary>
        internal static void LetGo()
        {
            if (!inHand) return;
            var station = inHand;
            station.StopInteract();
            station.refused = true;
        }

        public void Interact()
        {
            if (Broken) { StopInteract(); Broken.Fit(); return; }
            if (!CanUse)
            {
                StopInteract();
                return;
            }
            // A fresh grip is a fresh press: the key was up for a moment in between.
            if (Time.time - lastAsked > .15f) refused = false;
            lastAsked = Time.time;
            if (refused) return;
            inHand = this;
            if(lamp.ChargeMode&&stormSettings)
            {
                if (rhythmEnabled)
                {
                    if (!pressing)
                    {
                        pressing = true;
                        pressStartedAt = Time.time;
                    }
                    if (Time.time - pressStartedAt < holdDelay) return;
                }
                if(!isCranking)GameEvents.RaiseCrankActiveChanged(true);
                isCranking=true;
                if(stamina&&stamina.Current<=0)recoveryUntil=Time.time+stormSettings.exhaustionRecovery;
                float cap=Time.time<recoveryUntil?stormSettings.exhaustedSpeedCap:1f;
                speed=Mathf.MoveTowards(speed,cap,stormSettings.crankAcceleration*Time.deltaTime);
                if(stamina&&Time.time>=recoveryUntil)stamina.Spend(stormSettings.staminaDrain*Time.deltaTime,stormSettings.exhaustionRecovery);
                if(speed>0f)GameEvents.RaiseStorySignal("first-crank");
                return;
            }

            if (!isCranking)
            {
                isCranking = true;
                nextNoiseTime = Time.time;
                lamp.SetCranking(true);
            }

            lamp.AddFuel(fuelPerSecond * Time.deltaTime);

            if (Time.time >= nextNoiseTime)
            {
                noiseEmitter.Emit(noiseLoudness);
                nextNoiseTime = Time.time + noiseInterval;
            }
        }

        public void ReleaseInteract()
        {
            refused = false;
            if (!rhythmEnabled || !pressing || isCranking || !lamp || !lamp.ChargeMode || !stormSettings) return;
            ApplyStroke(null);
        }

        internal void PlayRhythmStroke(bool perfect)
        {
            if (rhythmEnabled && CanUse && lamp.ChargeMode && stormSettings && Time.time > lastStroke)
                ApplyStroke(perfect);
        }

        void AddMeasuredCharge(float amount)
        {
            float before = lamp.Charge;
            lamp.AddCharge(amount);
            ReachedCapacity = lamp.Charge >= 1f;
            GeneratedChargeTotal += Mathf.Max(0, lamp.Charge - before);
        }

        void ApplyStroke(bool? perfect)
        {
            float interval = Time.time - lastStroke;
            lastStroke = Time.time;
            bool rushed = interval < beatSeconds * .60f;
            bool steady = perfect ?? Mathf.Abs(interval - beatSeconds) <= TapTolerance();
            float efficiency = steady ? 1.17f : rushed ? .20f : .63f;
            if (stamina && (stamina.Current <= .01f || Time.time < recoveryUntil))
            {
                if (Time.time >= recoveryUntil) recoveryUntil = Time.time + stormSettings.exhaustionRecovery;
                efficiency *= .4f;
            }
            else if (stamina)
                stamina.Spend(stormSettings.staminaDrain * beatSeconds * (rushed ? 1.35f : .66f),
                    stormSettings.exhaustionRecovery);
            AddMeasuredCharge(stormSettings.chargeGain * beatSeconds * efficiency);
            strokeAnglePending += stormSettings.handleDegreesPerSecond * beatSeconds * efficiency;
            visualMomentum = Mathf.Clamp01(efficiency);
            if (Time.time >= nextNoiseTime)
            {
                noiseEmitter.Emit(stormSettings.crankMaxNoise * (rushed ? 1.4f : steady ? .75f : .95f));
                nextNoiseTime = Time.time + stormSettings.noiseInterval * (rushed ? .52f : .85f);
            }
            GameEvents.RaiseAudioCue(new("device.ratchet", transform.position, rushed ? .48f : .36f));
            GameEvents.RaiseStorySignal("first-crank");
            rhythmFeedback = steady ? "Steady · keep the rhythm" : rushed ? "Too fast · ease the crank" : "Crank turns · tap steadily";
            feedbackUntil = Time.time + .7f;
        }

        public void StopInteract()
        {
            ReachedCapacity=false;
            pressing = refused = false;
            if (!isCranking)
            {
                return;
            }

            isCranking = false;
            GameEvents.RaiseCrankActiveChanged(false);
            if(lamp&&lamp.ChargeMode)return;
            lamp?.SetCranking(false);
        }
    }
}
