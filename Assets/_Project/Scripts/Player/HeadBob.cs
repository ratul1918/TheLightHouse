using UnityEngine;

namespace TheLightHouse
{
    /// <summary>One gait clock for Daniel. The eye, hands, legs and footstep sounds all read it.</summary>
    public sealed class HeadBob : MonoBehaviour
    {
        // People lengthen their stride more than they quicken it, so cadence grows slower than speed.
        [SerializeField, Range(.2f, 1f)] float cadenceExponent = .35f;
        [SerializeField, Min(1f)] float weightRate = 7f;
        float phase, weight;

        /// <summary>Side to side weight shift, -1 over the left boot and 1 over the right.</summary>
        internal float Stride => Mathf.Sin(phase) * weight;
        internal float Weight => weight;
        internal float Phase => phase;
        /// <summary>Metres covered by one left and right step at the current speed.</summary>
        internal float CycleDistance { get; private set; } = 2.5f;
        public float Offset { get; private set; }

        internal static float Cadence(float speed, PlayerMovementSettings settings, float exponent) =>
            settings.bobFrequency * Mathf.Pow(Mathf.Max(speed, .05f) / Mathf.Max(settings.walkSpeed, .05f), exponent);

        public bool Tick(bool moving, float speed, PlayerMovementSettings settings, float deltaTime)
        {
            float target = moving && !settings.disableBobAndFov
                ? Mathf.Clamp(speed / Mathf.Max(settings.walkSpeed, .05f), .35f, 1.55f) : 0f;
            weight = Mathf.Lerp(weight, target, 1f - Mathf.Exp(-weightRate * deltaTime));
            bool step = false;
            if (moving)
            {
                float previous = phase;
                float rate = Cadence(speed, settings, cadenceExponent);
                CycleDistance = speed * Mathf.PI * 2f / rate;
                phase += deltaTime * rate;
                // Half-cycle crossings drive footsteps even when visual bob is disabled.
                step = Mathf.FloorToInt(phase / Mathf.PI) > Mathf.FloorToInt(previous / Mathf.PI);
                phase = Mathf.Repeat(phase, Mathf.PI * 2f);
            }
            else if (weight < .01f) phase = weight = 0f;
            // Lowest as a boot lands, highest while passing over it.
            Offset = -Mathf.Cos(phase * 2f) * settings.bobAmplitude * weight;
            return step;
        }

        public void ResetPhase() { phase = weight = Offset = 0f; }
    }
}
