using UnityEngine;

namespace TheLightHouse
{
    public sealed class LampController : MonoBehaviour
    {
        [Header("Fuel")]
        [SerializeField, Min(0.01f)] private float fuelCapacity = 100f;
        [SerializeField, Min(0f)] private float startingFuel = 25f;
        [SerializeField, Min(0f)] private float drainRatePerSecond = 1f;
        [SerializeField, Range(0f, 1f)] private float failingThresholdNormalized = 0.2f;

        [Header("Light")]
        [SerializeField] private Light lampLight;
        [SerializeField, Min(0f)] private float maximumLightIntensity = 8f;

        [SerializeField, Min(.05f)] private float ignitionRampSeconds = 1.45f;
        private float ignitionPresentationStarted = float.NegativeInfinity;
        private float currentFuel;
        private LampState currentState = LampState.Unlit;
        private bool isCranking;
        [SerializeField] private bool startWarmButUnlit;
        [SerializeField] private bool requireFuelCan;
        [SerializeField] private float minimumIgnitionFuel = 30f;
        private bool ignited;
        [SerializeField] private bool enableNightDrain;
        [SerializeField] private float nightDrainRate = .7f;
        [SerializeField] private float reserveFuelThreshold = 30f;
        [SerializeField, Min(1)] float reserveBurnMultiplier=1.55f;
        [SerializeField, Min(1)] float firstReserveBurnMultiplier=2.35f;
        bool nightWatch;
        private bool nightActive;
        private bool firstWatch;
        private void Awake() => firstWatch=gameObject.scene.name=="Act1";
        private bool requestedReserve;
        [SerializeField] private StormSettings stormSettings;
        [SerializeField] private bool startInChargeMode;
        [SerializeField] private Transform beam;
        private bool storm;
        private bool stormComplete;
        private float charge,pulseTime,nextPulse;
        [SerializeField] private ActFourSettings actFourSettings;
        [SerializeField] private FinaleSettings finaleSettings;
        private float readingDecayFactor = 1f;
        private bool finale;
        private bool restored;
        internal bool Ignited => ignited;
        internal bool FirstWatch => firstWatch;
        internal bool AwaitingIgnition => firstWatch && !ignited && !storm && CircuitReady &&
            currentFuel > 0f && !NeedsIgnitionFuel;
        internal void Restore(float fuel, float savedCharge, bool lit, bool chargeMode, bool reserveRequested)
        {
            restored = true;
            currentFuel = Mathf.Clamp(fuel, 0f, fuelCapacity);
            charge = Mathf.Clamp01(savedCharge);
            ignited = lit;
            storm = chargeMode && stormSettings;
            requestedReserve = reserveRequested;
        }
        public bool ChargeMode=>storm;
        internal string PulseCue()
        {
            if (!storm || !stormSettings || stormComplete) return "";
            float readyIn = nextPulse - Time.time;
            if (readyIn > 0) return $"Pulse recharging · {Mathf.CeilToInt(readyIn)}s · pace your strokes";
            int target = Mathf.CeilToInt(stormSettings.pulseThreshold * 100);
            if (charge < stormSettings.pulseThreshold) return $"Reach {target}% to repel the Drowned";
            int seconds = Mathf.Max(1, Mathf.CeilToInt(stormSettings.pulseHold - pulseTime));
            return $"Maintain {target}% · pulse in {seconds}s";
        }
        public float Charge=>charge;
        private void OnEnable(){GameEvents.StorySignal+=ReserveInspection;GameEvents.GameStateChanged+=HandleState;GameEvents.StoryBeatTriggered+=StormBeat;GameEvents.ReadingStateChanged+=Reading;}
        private void OnDisable(){GameEvents.StorySignal-=ReserveInspection;GameEvents.GameStateChanged-=HandleState;GameEvents.StoryBeatTriggered-=StormBeat;GameEvents.ReadingStateChanged-=Reading;}
        private void Reading(ReadingStateChangedEvent e)=>readingDecayFactor=e.IsReading?e.LampDecayFactor:1f;
        private void HandleState(GameStateChangedEvent e){HandleGameState(e);if(e.Current==GameState.Storm&&stormSettings&&!restored){charge=stormSettings.initialCharge;GameEvents.RaiseLampChargeChanged(charge);}if(e.Current==GameState.Finale&&finaleSettings){storm=true;finale=true;stormComplete=false;if(!restored)charge=finaleSettings.initialCharge;RefreshState(true);GameEvents.RaiseLampChargeChanged(charge);}if(e.Current==GameState.Dawn)finale=false;}
        private void StormBeat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A3-B09"&&storm){stormComplete=true;charge=Mathf.Max(charge,stormSettings.healthyThreshold);RefreshState(true);}
            if(e.Id=="A3-B02"&&stormSettings){storm=true;charge=stormSettings.initialCharge;RefreshState(true);}
        }
        public void AddCharge(float amount){if(!storm)return;charge=Mathf.Clamp01(charge+amount);}
        /// <summary>Takes charge for something other than the beam, and never the last of it.</summary>
        internal void Spend(float amount, float floor)
        {
            if (!storm || charge <= floor) return;
            charge = Mathf.Max(floor, charge - amount);
            RefreshState(false);
            GameEvents.RaiseLampChargeChanged(charge);
        }
        public void SetCharge(float value){if(!storm)return;charge=Mathf.Clamp01(value);RefreshState(true);GameEvents.RaiseLampChargeChanged(charge);}
        private void HandleGameState(GameStateChangedEvent e) => nightActive = e.Current == GameState.Night;
        [SerializeField] FusePanel ignitionCircuit;
        public bool CircuitReady => !ignitionCircuit || ignitionCircuit.Ready;
        internal FusePanel IgnitionCircuit => ignitionCircuit;
        internal bool NeedsIgnitionFuel => requireFuelCan && currentFuel < minimumIgnitionFuel;
        public bool TryIgnite()
        {
            if(storm || !CircuitReady)return false;
            if (NeedsIgnitionFuel || currentFuel <= 0f) return false;
            if (firstWatch && ignited)
            {
                GameEvents.RaiseStorySignal("lamp-service");
                return true;
            }
            if (!ignited)
            {
                ignitionPresentationStarted = Time.time;
                GameEvents.RaiseAudioCue(new("device.ignite", transform.position, .75f));
            }
            ignited=true;
            RefreshState(false);
            if (firstWatch) FindAnyObjectByType<SaveSystem>()?.RecordFirstIgnition(this);
            return true;
        }

        internal float ReserveMark => reserveFuelThreshold;
        internal float WeakBeamMark => fuelCapacity * failingThresholdNormalized;
        public float CurrentFuel => currentFuel;
        public float FuelCapacity => fuelCapacity;
        public LampState CurrentState => currentState;

        private void Start()
        {
            nightWatch = gameObject.scene.name == "Act2";
            if (restored)
            {
                GameEvents.RaiseLampChargeChanged(charge);
                RefreshState(true);
                if (AwaitingIgnition) GameEvents.RaiseStorySignal("lamp-service");
                return;
            }
            if(startInChargeMode&&stormSettings&&!finale){storm=true;charge=stormSettings.initialCharge;GameEvents.RaiseLampChargeChanged(charge);}
            ignited = !startWarmButUnlit;
            float previousFuel = currentFuel;
            currentFuel = Mathf.Clamp(startingFuel, 0f, fuelCapacity);
            PublishFuelChanged(previousFuel);
            RefreshState(true);
        }

        [SerializeField, Range(0f, 1f)] float mechanismGain = .29f;

        private void Update()
        {
            if (SpatialAudio.Instance)
            {
                float power = currentState is LampState.Unlit or LampState.Extinguished ? 0f : storm ? charge : 1f;
                SpatialAudio.Instance.Loop("device.mechanism", this, transform.position,
                    beam ? mechanismGain * power : 0f, Mathf.Lerp(.6f,1.15f,power));
            }
            if(storm)
            {
                if(finale && (CourtyardIntervention.Showing || KeeperChoice.Pending))
                {
                    if(beam)beam.Rotate(Vector3.up,stormSettings.beamDegreesPerSecond*charge*Time.deltaTime);
                    return;
                }
                float finaleFactor=finale&&finaleSettings?finaleSettings.chargeDecayFactor:1f;
                if(!stormComplete)charge=Mathf.Max(0,charge-stormSettings.chargeDecay*readingDecayFactor*finaleFactor*Time.deltaTime);
                RefreshState(false);GameEvents.RaiseLampChargeChanged(charge);
                if(beam)beam.Rotate(Vector3.up,stormSettings.beamDegreesPerSecond*charge*Time.deltaTime);
                pulseTime=charge>=stormSettings.pulseThreshold?pulseTime+Time.deltaTime:0f;
                if(pulseTime>=stormSettings.pulseHold&&Time.time>=nextPulse){pulseTime=0;nextPulse=Time.time+stormSettings.pulseCooldown;GameEvents.RaiseLampPulse();GameEvents.RaiseStorySignal("lamp-pulse");}
                return;
            }
            if (enableNightDrain && nightActive && !requestedReserve && currentFuel<=reserveFuelThreshold)
                RequestReserve();
            if (!ignited || currentFuel<=0 || (firstWatch && !nightActive))
            {
                RefreshState(false);
                return;
            }

            float previousFuel = currentFuel;
            float drain = enableNightDrain && nightActive ? nightDrainRate : drainRatePerSecond;
            if (enableNightDrain && nightActive && requestedReserve && currentFuel>WeakBeamMark)
                // Close the long idle gap after the cellar inspection. Once the beam
                // actually weakens, keep its original burn rate and escape window.
                drain *= nightWatch ? firstReserveBurnMultiplier : reserveBurnMultiplier;
            // Act I keeps its rate, so the first ignition can always be finished.
            if (nightActive && DeadReckoning.Active) drain *= DeadReckoning.FuelUse;
            currentFuel = Mathf.Max(0f, currentFuel - drain * Time.deltaTime);
            if (enableNightDrain && nightActive && !requestedReserve && currentFuel <= reserveFuelThreshold)
                RequestReserve();
            PublishFuelChanged(previousFuel);
            RefreshState(false);
        }

        void ReserveInspection(string signal)
        {
            if (signal == "reserve-inspection" &&
                enableNightDrain && nightActive && !requestedReserve && ignited && !storm)
                RequestReserve();
        }

        void RequestReserve()
        {
            requestedReserve=true;
            GameEvents.RaiseStorySignal("fuel-low");
        }

        public void AddFuel(float amount)
        {
            if(storm)return;
            if (amount <= 0f)
            {
                return;
            }

            float previousFuel = currentFuel;
            currentFuel = Mathf.Clamp(currentFuel + amount, 0f, fuelCapacity);
            PublishFuelChanged(previousFuel);
            RefreshState(false);
        }

        public void SetCranking(bool cranking)
        {
            if (requireFuelCan && !ignited) return;
            if (isCranking == cranking)
            {
                return;
            }

            isCranking = cranking;
            RefreshState(false);
        }

        private void PublishFuelChanged(float previousFuel)
        {
            if (Mathf.Approximately(previousFuel, currentFuel))
            {
                return;
            }

            GameEvents.RaiseFuelChanged(
                new FuelChangedEvent(
                    previousFuel,
                    currentFuel,
                    fuelCapacity,
                    currentFuel - previousFuel));
        }

        private void RefreshState(bool forceEvent)
        {
            LampState nextState = DetermineState();
            LampState previousState = currentState;
            currentState = nextState;

            float intensityNormalized = storm ? charge : fuelCapacity > 0f ? currentFuel / fuelCapacity : 0f;
            bool isLit = currentState != LampState.Unlit && currentState != LampState.Extinguished;

            if (lampLight != null)
            {
                lampLight.enabled = isLit;
                float settled = Mathf.SmoothStep(.14f, 1f, Mathf.InverseLerp(0, ignitionRampSeconds,
                    Time.time - ignitionPresentationStarted));
                lampLight.intensity = maximumLightIntensity * intensityNormalized * settled;
            }

            if (forceEvent || previousState != currentState)
            {
                GameEvents.RaiseLampStateChanged(
                    new LampStateChangedEvent(
                        previousState,
                        currentState,
                        intensityNormalized,
                        isLit));
            }
        }

        private LampState DetermineState()
        {
            if(storm)return charge<=stormSettings.extinguishedThreshold?LampState.Extinguished:
                charge<stormSettings.healthyThreshold?LampState.Failing:LampState.CrankPowered;
            if (!ignited) return LampState.Unlit;
            if (currentFuel <= 0f)
            {
                return LampState.Extinguished;
            }

            if (isCranking)
            {
                return LampState.CrankPowered;
            }

            float normalizedFuel = currentFuel / fuelCapacity;
            return normalizedFuel <= failingThresholdNormalized
                ? LampState.Failing
                : LampState.FuelLit;
        }
    }
}
