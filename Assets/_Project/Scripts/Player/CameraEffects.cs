using UnityEngine;

namespace TheLightHouse
{
    public sealed class CameraEffects : MonoBehaviour
    {
        [SerializeField,Range(0,1)] float strideBob=.72f;
        float dip;
        float shake;
        [Header("Struck by an attacker")]
        [SerializeField,Range(0,14)] float hitDegrees=7.5f;
        [SerializeField,Min(1)] float hitStiffness=150f;
        [SerializeField,Range(.1f,1.2f)] float hitDamping=.48f;
        Vector3 recoil,recoilSpeed;

        // Throw the view away from the blow, then let the neck recover on a spring.
        // Rotation only, so the eye never leaves its collision-checked position.
        internal void Hit(Vector3 localSource,float strength)
        {
            var options = GameSettingsManager.Instance?.CurrentOptions;
            if (options != null && (options.reducedCameraShake || options.motionSicknessReduction)) return;
            localSource.y=0;
            var from=localSource.sqrMagnitude>.0001f ? localSource.normalized : Vector3.forward;
            // The peak of a damped spring is velocity over frequency, less its damping loss.
            float kick=hitDegrees*Mathf.Clamp(strength,.35f,1.35f)*Mathf.Sqrt(hitStiffness)*1.7f;
            recoilSpeed+=new Vector3(-from.z*.8f,-from.x*.45f,from.x)*kick;
        }

        void Recover(float deltaTime)
        {
            // Short fixed substeps keep the spring stable through a slow frame.
            float left=Mathf.Min(deltaTime,.1f);
            float drag=2*hitDamping*Mathf.Sqrt(hitStiffness);
            while (left>0)
            {
                float dt=Mathf.Min(left,1/120f);
                left-=dt;
                recoilSpeed-=(recoil*hitStiffness+recoilSpeed*drag)*dt;
                recoil+=recoilSpeed*dt;
            }
            if (recoil.sqrMagnitude<.0001f && recoilSpeed.sqrMagnitude<.01f) recoil=recoilSpeed=Vector3.zero;
        }
        public void Land(float speed, PlayerMovementSettings settings)
        {
            var options = GameSettingsManager.Instance?.CurrentOptions;
            if (options != null && (options.reducedCameraShake || options.motionSicknessReduction)) return;
            dip = settings.landingDip * Mathf.Clamp01(speed / settings.hardLandingSpeed);
            if (speed >= settings.hardLandingSpeed) shake = settings.hardLandingShake;
        }
        public void Tick(Transform view, float pitch, float capsuleHeight, float bob, bool sprinting,
            float stamina, float lean, PlayerMovementSettings settings, float deltaTime)
        {
            float t = Mathf.InverseLerp(settings.crouchingHeight, settings.standingHeight, capsuleHeight);
            float height = Mathf.Lerp(settings.crouchingCameraHeight, settings.standingCameraHeight, t);
            float breath = stamina < settings.lowStaminaThreshold && !settings.disableBobAndFov
                ? Mathf.Sin(Time.time * settings.breathingFrequency) * settings.breathingAmplitude : 0f;
            Vector3 jitter = settings.disableBobAndFov ? Vector3.zero : Random.insideUnitSphere * shake;
            Vector3 target = new Vector3(lean * settings.leanDistance, height + bob*strideBob + breath - (settings.disableBobAndFov ? 0f : dip), 0f) + jitter;
            float blend = 1f - Mathf.Exp(-settings.cameraSmoothing * deltaTime);
            view.localPosition = Vector3.Lerp(view.localPosition, target, blend);
            if (recoil!=Vector3.zero || recoilSpeed!=Vector3.zero) Recover(deltaTime);
            view.localRotation = Quaternion.Euler(pitch, 0f, -lean * settings.leanAngle) * Quaternion.Euler(recoil);
            var camera = view.GetComponent<Camera>();
            if (camera)
            {
                // Return from sprint to the player's lens, including after a settings change.
                float restingFov = GameSettingsManager.Instance?.CurrentOptions?.fov ?? settings.baseFov;
                if (!(restingFov > 0f && restingFov < 180f)) restingFov = settings.baseFov;
                float boost = sprinting && !settings.disableBobAndFov ? settings.sprintFovIncrease : 0f;
                camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, restingFov + boost, blend);
            }
            dip = Mathf.Lerp(dip, 0f, blend);
            shake = Mathf.Lerp(shake, 0f, blend);
        }
    }
}
