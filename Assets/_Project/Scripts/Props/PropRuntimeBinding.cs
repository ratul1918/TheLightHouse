using UnityEngine;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class PropRuntimeBinding : MonoBehaviour
    {
        [SerializeField] GameplayPropVisual visual;
        [SerializeField] RadioSignalTracker radio;
        [SerializeField] CrankStation crank;
        [SerializeField] LampController lamp;
        [SerializeField] GameStateMachine campaign;
        [SerializeField] Light chamberLight;
        [SerializeField] float pulseDuration = .35f;
        [SerializeField, Min(1f)] float instrumentResponse = 17f;
        float indicatedCharge, tuning;
        bool initialized;
        float pulseUntil;
        float chamberIntensity;

        void Awake()
        {
            if (chamberLight) chamberIntensity = chamberLight.intensity;
        }

        void OnEnable() => GameEvents.LampPulse += Pulse;
        void OnDisable()
        {
            GameEvents.LampPulse -= Pulse;
            initialized = false;
            if (chamberLight) chamberLight.intensity = chamberIntensity;
        }

        void Pulse() => pulseUntil = Time.time + pulseDuration;

        void LateUpdate()
        {
            if (!visual) return;
            float response = initialized ? 1f - Mathf.Exp(-instrumentResponse * Time.deltaTime) : 1f;
            initialized = true;
            if (radio)
            {
                tuning = Mathf.Lerp(tuning, radio.Frequency, response);
                visual.SetFrequency(tuning);
                visual.SetRadioPower(radio.IsTuning);
            }
            if (crank)
            {
                indicatedCharge = Mathf.Lerp(indicatedCharge, lamp ? lamp.Charge : 0f, response);
                visual.SetCrank(crank.PresentationAngle, indicatedCharge);
            }
            else if (lamp)
            {
                bool day = campaign && (campaign.Current == GameState.Dawn || campaign.Current == GameState.Ending);
                float power = day ? 0f : lamp.CurrentState switch
                {
                    LampState.CrankPowered or LampState.FuelLit => 1f,
                    LampState.Failing => .18f,
                    _ => 0f,
                };
                float display = power > 0f && Time.time < pulseUntil ? 1f : power;
                visual.SetBeacon(display, Time.deltaTime);
                if (chamberLight) chamberLight.intensity = chamberIntensity * display;
            }
        }
    }
}
