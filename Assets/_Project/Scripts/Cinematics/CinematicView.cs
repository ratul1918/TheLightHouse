using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public enum HandMoment { None, Rest, Answer, Flinch, Photograph, Reach, Ignite }

    [DefaultExecutionOrder(110)]
    public sealed class CinematicView : MonoBehaviour
    {
        [SerializeField, Min(.2f)] float holdSeconds = 1.2f;
        [SerializeField, Min(.1f)] float firstLightSeconds = 4.6f;
        [SerializeField, Range(0f,.25f)] float lensClearance = .17f;
        [SerializeField, Range(0f, 8f)] float glanceDegrees = 4f;
        public static CinematicView Current { get; private set; }
        internal Camera Eye { get; private set; }
        internal bool Skipped { get; private set; }
        internal bool Busy => owner;
        internal bool OwnedBy(Behaviour source) => owner == source;
        internal bool FirstLight => owner == this;
        internal float Closure { get; private set; }
        internal bool Reduced => GameSettingsManager.Instance &&
            (GameSettingsManager.Instance.CurrentOptions.reducedCameraShake ||
             GameSettingsManager.Instance.CurrentOptions.motionSicknessReduction);
        internal HandMoment Hands { get; private set; }
        internal float Weight { get; private set; }
        internal float Gesture { get; private set; }
        internal bool Memory { get; set; }

        Behaviour owner;
        FirstPersonController player;
        HudRoot hud;
        EyelidCurtain lids;
        Vector3 localEye;
        Quaternion localLook;
        float originalFov, held, reactionTime, duration;
        Transform focus;
        string reaction;
        bool restore, showHud;
        LampController lamp;
        Generator generator;
        CraneAnimation father;

        void Awake()
        {
            player = GetComponent<FirstPersonController>();
            Eye = GetComponentInChildren<Camera>();
            if (!Eye) { enabled = false; return; }
            Current = this;
            lids = EyelidCurtain.Create(transform);
            hud = FindAnyObjectByType<HudRoot>();
            lamp = FindAnyObjectByType<LampController>();
            generator = FindAnyObjectByType<Generator>();
            father = FindAnyObjectByType<CraneAnimation>(FindObjectsInactive.Include);
        }

        void OnEnable()
        {
            Current = this;
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.PlayerDeath += Cancel;
            GameEvents.PlayerRespawned += Cancel;
        }

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.PlayerDeath -= Cancel;
            GameEvents.PlayerRespawned -= Cancel;
            Cancel();
            if (Current == this) Current = null;
        }

        internal void Begin(Behaviour source, bool restoreView = true, bool hideHud = true)
        {
            Cancel();
            owner = source;
            restore = restoreView;
            showHud = hideHud;
            localEye = Eye.transform.localPosition;
            localLook = Eye.transform.localRotation;
            originalFov = Eye.fieldOfView;
            if (hud && hideHud) hud.SetEpiloguePresentation(true);
        }

        internal void Home()
        {
            Eye.transform.SetLocalPositionAndRotation(localEye,localLook);
            Eye.fieldOfView = originalFov;
        }

        internal void End(Behaviour source)
        {
            if (owner == source) Cancel();
        }

        void Cancel()
        {
            if (owner == this && player) player.UnlockControls(this);
            if (restore && Eye) Home();
            if (showHud && hud) hud.SetEpiloguePresentation(false);
            owner = null;
            Memory = restore = showHud = Skipped = false;
            held = Closure = Weight = Gesture = duration = 0;
            Hands = HandMoment.None;
            reaction = null;
            if (lids) lids.Set(0,0);
        }

        internal void Pose(HandMoment pose, float weight, float gesture = 0)
        {
            Hands = pose;
            Weight = Mathf.Clamp01(weight);
            Gesture = gesture;
        }

        internal void Close(float amount)
        {
            Closure = Mathf.Clamp01(amount);
            if (lids && Closure >= 1) lids.Set(1,0);
        }

        internal static float Ease(float t)
        {
            t=Mathf.Clamp01(t);
            return t*t*t*(t*(t*6-15)+10);
        }
        // Full closure persists until the caller explicitly reopens, including asynchronous waits.
        internal System.Collections.IEnumerator MoveLids(Behaviour source, bool close, float seconds)
        {
            float from = Closure;
            float to = close ? 1 : 0;
            for (float t=0;t<seconds && OwnedBy(source);t+=Time.deltaTime)
            {
                Close(Mathf.Lerp(from,to,t/seconds));
                yield return null;
            }
            if (OwnedBy(source)) Close(to);
            yield return null;
        }

        internal static float Pulse(float t,float center,float close,float stay,float open)
        {
            return Mathf.InverseLerp(center-close,center,t) *
                (1 - Mathf.InverseLerp(center+stay,center+stay+open,t));
        }

        void Beat(StoryBeatTriggeredEvent beat)
        {
            if (Busy) return;
            switch (beat.Id)
            {
                case "A1-B06":
                    Begin(this);
                    player.LockControls(this,lockLook:true,timed:true);
                    React(beat.Id,lamp ? lamp.transform : null,firstLightSeconds);
                    break;
                case "A2-B03": React(beat.Id,father ? father.transform : null,5.6f); break;
                case "A3-B02": React(beat.Id,generator ? generator.transform : null,3.6f); break;
                case "A5-B03": React(beat.Id,father ? father.transform : null,4.5f); break;
            }
        }

        internal void React(string id, Transform target, float seconds)
        {
            if (Busy && !FirstLight) return;
            Close(0);
            reaction = id;
            focus = target;
            duration = seconds;
            reactionTime = 0;
            GameEvents.RaiseAudioCue(new("movement.hold",Eye.transform.position,.35f));
        }

        void LateUpdate()
        {
            if (!Eye) return;
            if (Time.timeScale <= 0)
            {
                held = 0;
                lids.Set(Closure,0);
                return;
            }
            if (!ReferenceEquals(owner,null) && (!owner || !owner.isActiveAndEnabled)) Cancel();
            if (!owner && reaction == null) return;
            if (owner && !Skipped)
            {
                bool down = Keyboard.current?.spaceKey.isPressed == true ||
                    Gamepad.current?.buttonSouth.isPressed == true;
                held = down ? held + Time.unscaledDeltaTime : 0;
                Skipped = held >= holdSeconds;
            }
            if (reaction != null) Reaction();
            lids.Set(Closure,Skipped ? 0 : held/holdSeconds);
        }

        void Reaction()
        {
            reactionTime += Time.deltaTime;
            float p = reactionTime/duration;
            if (p>=1 || Skipped || !player || player.IsHidden ||
                (!FirstLight && (!player.isActiveAndEnabled || player.InteractionBlocked)))
            {
                Cancel();
                return;
            }
            float weight = Mathf.SmoothStep(0,1,Mathf.Clamp01(Mathf.Min(p*5,(1-p)*3)));
            bool ignition = FirstLight;
            var eye = Eye.transform;
            if (ignition)
            {
                Home();
                if (!Reduced && !Physics.SphereCast(eye.position,.055f,-eye.forward,out _,lensClearance,
                    CollisionLayers.PlayerClearanceMask,QueryTriggerInteraction.Ignore))
                    eye.position -= eye.forward * (lensClearance * weight);
            }
            if (!Reduced && focus && focus.gameObject.activeInHierarchy)
            {
                Vector3 point = focus.position + Vector3.up * (ignition ? .85f : reaction=="A3-B02" ? .5f : 1.42f);
                Vector3 delta = point-eye.position;
                float distance = delta.magnitude;
                // An early ignition can commit after the radio, far from the lens.
                if (ignition && distance>3.2f) delta = eye.forward + Vector3.up*.08f;
                if (distance > .05f && (ignition || Vector3.Dot(eye.forward,delta.normalized) > .56f &&
                    !Physics.Raycast(eye.position,delta,distance-.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)))
                {
                    eye.rotation = Quaternion.RotateTowards(eye.rotation,Quaternion.LookRotation(delta),
                        weight * (ignition ? 14f : glanceDegrees));
                }
            }
            if (!Reduced && !ignition)
                eye.localRotation *= Quaternion.Euler(weight*Mathf.Sin(p*6.28f)*.52f,0,0);
            if (!Reduced && GameSettingsManager.Instance?.CurrentOptions.reducedFlashing != true)
            {
                if (reaction=="A3-B04") Close(.92f*Pulse(reactionTime,.35f,.081f,.018f,.19f));
                if (reaction=="A2-B03") Close(.52f*Pulse(reactionTime,.85f,.068f,.008f,.135f));
                if (ignition) Close(Pulse(reactionTime,firstLightSeconds*.72f,.076f,.014f,.145f));
            }
            bool atLamp = ignition && focus && Vector3.Distance(focus.position,eye.position)<3.2f;
            Pose(atLamp ? HandMoment.Ignite : ignition ? HandMoment.None : HandMoment.Flinch,
                weight * (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.31f,.72f,p))),p);
        }
    }
}
