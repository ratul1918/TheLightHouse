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
            if (chamberLight) chamberLight.intensity = chamberIntensity;
        }

        void Pulse() => pulseUntil = Time.time + pulseDuration;

        void LateUpdate()
        {
            if (!visual) return;
            if (radio)
            {
                visual.SetFrequency(radio.Frequency);
                visual.SetRadioPower(radio.IsTuning);
            }
            if (crank) visual.SetCrank(crank.PresentationAngle, lamp ? lamp.Charge : 0f);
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
