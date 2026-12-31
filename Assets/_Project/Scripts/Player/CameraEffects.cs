using UnityEngine;

namespace TheLightHouse
{
    public sealed class CameraEffects : MonoBehaviour
    {
        [Header("Walking")]
        [SerializeField,Range(0,.03f)] float sidestep=.011f;
        [SerializeField,Range(0,1.5f)] float strideRoll=.32f;
        [SerializeField,Range(0,1.5f)] float strideNod=.28f;
        [SerializeField,Range(0,2)] float strafeRoll=.75f;
        [SerializeField,Range(0,2)] float brakeNod=.8f;
        Vector3 carried,placed,momentum,settledSpeed;

        // Sets the gait for this frame. Position and rotation are applied unsmoothed in Tick,
        // because easing a walk cycle that fast removes most of it.
        internal void Walk(HeadBob gait,Vector3 localVelocity,PlayerMovementSettings settings,float deltaTime)
        {
            if (settings.disableBobAndFov || deltaTime<=0) { walkOffset=walkTurn=momentum=Vector3.zero; settledSpeed=localVelocity; return; }
            float load=gait.Weight, side=gait.Stride, land=Mathf.Cos(gait.Phase*2f);
            walkOffset=new Vector3(side*sidestep,gait.Offset,0);
            walkTurn=new Vector3(land*load*strideNod,0,-side*strideRoll);
            // The head trails a change of pace: back on starting, forward on stopping.
            settledSpeed=Vector3.Lerp(settledSpeed,localVelocity,1-Mathf.Exp(-5f*deltaTime));
            var lag=(settledSpeed-localVelocity)/Mathf.Max(settings.walkSpeed,.1f);
            var lean=new Vector3(Mathf.Clamp(lag.z,-1,1)*brakeNod,0,-Mathf.Clamp(localVelocity.x/Mathf.Max(settings.walkSpeed,.1f),-1,1)*strafeRoll);
            momentum=Vector3.Lerp(momentum,lean,1-Mathf.Exp(-9f*deltaTime));
        }
        Vector3 walkOffset,walkTurn;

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

        // His knees give under a blow, then he pushes himself back up.
        [SerializeField,Min(.1f)] float riseRate=2.4f;
        float knees,kneesTo;
        internal void Buckle(float metres)
        {
            var options = GameSettingsManager.Instance?.CurrentOptions;
            if (options != null && (options.reducedCameraShake || options.motionSicknessReduction)) return;
            kneesTo=Mathf.Clamp(Mathf.Max(kneesTo,metres),0,.45f);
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
        public void Tick(Transform view, float pitch, float capsuleHeight, bool sprinting,
            float stamina, float lean, PlayerMovementSettings settings, float deltaTime)
        {
            float t = Mathf.InverseLerp(settings.crouchingHeight, settings.standingHeight, capsuleHeight);
            float height = Mathf.Lerp(settings.crouchingCameraHeight, settings.standingCameraHeight, t);
            float breath = stamina < settings.lowStaminaThreshold && !settings.disableBobAndFov
                ? Mathf.Sin(Time.time * settings.breathingFrequency) * settings.breathingAmplitude : 0f;
            Vector3 jitter = settings.disableBobAndFov ? Vector3.zero : Random.insideUnitSphere * shake;
            Vector3 target = new Vector3(lean * settings.leanDistance, height + breath - (settings.disableBobAndFov ? 0f : dip + knees), 0f) + jitter;
            float blend = 1f - Mathf.Exp(-settings.cameraSmoothing * deltaTime);
            knees = Mathf.Lerp(knees, kneesTo, 1f - Mathf.Exp(-14f * deltaTime));
            kneesTo = Mathf.MoveTowards(kneesTo * Mathf.Exp(-riseRate * deltaTime), 0f, .02f * deltaTime);
            // Remove last frame's stride before easing, unless a cinematic moved the eye since.
            var rest = view.localPosition == placed ? placed - carried : view.localPosition;
            carried = walkOffset;
            placed = Vector3.Lerp(rest, target, blend) + carried;
            view.localPosition = placed;
            if (recoil!=Vector3.zero || recoilSpeed!=Vector3.zero) Recover(deltaTime);
            view.localRotation = Quaternion.Euler(pitch, 0f, -lean * settings.leanAngle) * Quaternion.Euler(walkTurn + momentum + recoil);
            var camera = view.GetComponent<Camera>();
            if (camera)
            {
                // Return from sprint to the player's lens, including after a settings change.
                float restingFov = GameSettingsManager.Instance?.CurrentOptions?.fov ?? settings.baseFov;
                if (!(restingFov > 0f && restingFov < 180f)) restingFov = settings.baseFov;
                float boost = sprinting && !settings.disableBobAndFov ? settings.sprintFovIncrease : 0f;
                camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, restingFov + boost + PadResponse.Flinch, blend);
            }
            dip = Mathf.Lerp(dip, 0f, blend);
            shake = Mathf.Lerp(shake, 0f, blend);
        }
    }
}
