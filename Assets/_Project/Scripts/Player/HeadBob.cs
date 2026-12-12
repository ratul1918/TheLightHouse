using UnityEngine;

namespace TheLightHouse
{
    public sealed class HeadBob : MonoBehaviour
    {
        float phase;
        internal float Stride { get; private set; }
        public float Offset { get; private set; }
        public bool Tick(bool moving, float speed, PlayerMovementSettings settings, float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-settings.cameraSmoothing * deltaTime);
            if (!moving)
            {
                phase = 0f;
                Offset = settings.disableBobAndFov ? 0 : Mathf.Lerp(Offset,0,blend);
                Stride = settings.disableBobAndFov ? 0 : Mathf.Lerp(Stride,0,blend);
                return false;
            }
            float previous = phase;
            phase += deltaTime * settings.bobFrequency * speed / Mathf.Max(settings.walkSpeed, settings.movementThreshold);
            // Half-cycle crossings drive footsteps even when visual bob is disabled.
            bool step = Mathf.FloorToInt(phase / Mathf.PI) > Mathf.FloorToInt(previous / Mathf.PI);
            phase = Mathf.Repeat(phase, Mathf.PI * 2f);
            float weight = Mathf.Clamp01(speed / Mathf.Max(settings.walkSpeed,settings.movementThreshold));
            float rise = -Mathf.Cos(phase * 2f) * settings.bobAmplitude * weight;
            Offset = settings.disableBobAndFov ? 0 : Mathf.Lerp(Offset,rise,blend);
            Stride = settings.disableBobAndFov ? 0 : Mathf.Lerp(Stride,Mathf.Cos(phase)*weight,blend);
            return step;
        }
        public void ResetPhase() { phase = 0f; Offset = Stride = 0f; }
    }
}
