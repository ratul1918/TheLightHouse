using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    public enum CraneAnimationCue { LightHit, HeavyHit, Catch, Farewell }

    [DisallowMultipleComponent]
    public sealed class CraneAnimation : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private GameObject fallback;
        [SerializeField, Min(0f)] private float movementThreshold = .15f;
        [SerializeField, Min(0f)] private float blendSeconds = .12f;
        [SerializeField, Min(0f)] private float footFitRange = 9f;
        [SerializeField, Min(0f)] private float footContactHeight = .08f;
        [SerializeField, Min(0f)] private float alternateAnkleAllowance = .05f;
        [SerializeField, Min(0f)] private float maximumFootCorrection = .22f;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Threat = Animator.StringToHash("Base Layer.Threat");
        private static readonly int Search = Animator.StringToHash("Base Layer.Search");
        private static readonly int LightHit = Animator.StringToHash("Base Layer.Light Hit");
        private static readonly int HeavyHit = Animator.StringToHash("Base Layer.Heavy Hit");
        private static readonly int Catch = Animator.StringToHash("Base Layer.Catch");
        private static readonly int Farewell = Animator.StringToHash("Base Layer.Farewell");

        [SerializeField, Range(0,25)] float recognitionTurn = 14f;
        [SerializeField, Range(0,1.15f)] float articulation = .90f;
        [SerializeField, Min(.5f)] float blinkInterval = 4.2f;
        [SerializeField, Range(0,1.5f)] float balanceStrength=1;
        [SerializeField, Range(0,1)] float kneelingBalance=.92f;
        ActorBalance balance;
        SpeechExpression expression;
        private Transform head;
        private float recognitionAt = float.NegativeInfinity;
        private Animator animator;
        private NavMeshAgent agent;
        private StalkerAI stalker;
        private bool finale;
        CraneFinale guardian;
        Vector3 previousGuardPosition;
        float bracing;
        [SerializeField,Range(0,1)] float guardWeight=.84f;
        private bool valid;
        private int pose;
        private CraneAnimationCue? cue;
        private GameObject activeVisual;
        private bool formAnticipation;
        [SerializeField, Range(0,15)] float concealmentNod = 8f;
        [SerializeField, Min(.05f)] float releaseNodSeconds = .62f;
        float lowered;
        private CraneFootPlant footPlant;
        private Camera gameplayCamera;
        private SkinnedMeshRenderer activeSkin;
        private bool alternateRig;
        internal GameObject PresentedVisual => activeVisual;
        internal GameObject HumanVisual => IsValidVisual(visual) ? visual : null;
        internal bool Remembering { get; set; }

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            stalker = GetComponent<StalkerAI>();
            finale = TryGetComponent(out guardian);
            previousGuardPosition=transform.position;
            SelectVisual(null);
        }

        internal static bool IsValidVisual(GameObject candidate)
        {
            if (!candidate) return false;
            var rig = candidate.GetComponentInChildren<Animator>(true);
            var skin = candidate.GetComponentInChildren<SkinnedMeshRenderer>(true);
            return rig && rig.runtimeAnimatorController && rig.avatar &&
                rig.avatar.isValid && rig.avatar.isHuman && skin && skin.sharedMesh;
        }

        internal bool SelectVisual(GameObject alternate)
        {
            bool useAlternate = IsValidVisual(alternate);
            GameObject selected = useAlternate ? alternate : visual;
            if (activeVisual == selected && valid) return useAlternate;
            var carry = default(AnimatorStateInfo);
            float speed = 0f;
            if (valid && animator.isInitialized)
            {
                carry = animator.GetCurrentAnimatorStateInfo(0);
                if (animator.IsInTransition(0))
                {
                    var next = animator.GetNextAnimatorStateInfo(0);
                    if (next.fullPathHash == pose) carry = next;
                }
                speed = animator.GetFloat(Speed);
                animator.speed = 1f;
            }
            expression?.Clear();
            if (activeVisual) activeVisual.SetActive(false);
            if (visual && visual != selected) visual.SetActive(false);
            valid = IsValidVisual(selected);
            if (fallback) fallback.SetActive(!valid);
            if (selected) selected.SetActive(valid);
            activeVisual = selected;
            animator = valid ? selected.GetComponentInChildren<Animator>() : null;
            balance=animator ? new ActorBalance(animator) : null;
            expression = animator ? new SpeechExpression(animator,Voice.SpeakerId.ThomasCrane) : null;
            head = animator ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            activeSkin = animator ? selected.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            footPlant = animator ? new CraneFootPlant(transform, animator) : null;
            alternateRig = useAlternate;
            if (animator && carry.fullPathHash != 0 && animator.HasState(0, carry.fullPathHash))
            {
                animator.SetFloat(Speed, speed);
                var culling = animator.cullingMode;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.Play(carry.fullPathHash, 0, carry.loop ? carry.normalizedTime : Mathf.Clamp01(carry.normalizedTime));
                animator.Update(0f);
                animator.cullingMode = culling;
                // Keep a cue accepted earlier this frame pending for LateUpdate.
                if (pose != 0) pose = carry.fullPathHash;
            }
            else pose = 0;
            return useAlternate && valid;
        }

        internal void SetFormAnticipation(bool value)
        {
            formAnticipation = value;
            if (!value && animator) animator.speed = 1f;
        }

        private void OnEnable()
        {
            pose = 0;
            cue = null;
            GameEvents.CraneAnimationRequested += Animate;
            GameEvents.StoryBeatTriggered += Story;
        }

        private void OnDisable()
        {
            GameEvents.CraneAnimationRequested -= Animate;
            GameEvents.StoryBeatTriggered -= Story;
            expression?.Clear();
            lowered = 0;
            footPlant?.Clear();
        }

        void Story(StoryBeatTriggeredEvent beat)
        {
            if (beat.Id is "A2-B03" or "A3-B04" or "A4-B05" or "A5-B02" or "A5-B03") recognitionAt = Time.time;
        }

        [SerializeField,Range(0,1)] float eyeContact=.92f;
        internal void FocusEyes(Vector3 target,float attention) => expression?.Look(target,eyeContact*attention);

        void LookAtDaniel()
        {
            if (!head || !gameplayCamera || !activeSkin || !activeSkin.isVisible || Time.deltaTime<=0) return;
            if (formAnticipation || lowered>0)
            {
                lowered = Mathf.MoveTowards(lowered,formAnticipation ? 1 : 0,
                    Time.deltaTime/(releaseNodSeconds*(formAnticipation ? .5f : 1)));
                head.rotation = Quaternion.AngleAxis(Mathf.SmoothStep(0,concealmentNod,lowered),transform.right)*head.rotation;
            }
            float t = Time.time-recognitionAt;
            float blend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.12f,1f,t)) *
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.2f,3.6f,t)));
            if(cue==CraneAnimationCue.Farewell)
                blend=Mathf.Max(blend,.7f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,7,t))));
            if (blend<=0) return;
            Vector3 toEye = gameplayCamera.transform.position-head.position;
            if (Vector3.Dot(toEye.normalized,transform.forward)<.3f) return;
            var correction = Quaternion.FromToRotation(transform.forward,toEye.normalized);
            head.rotation = Quaternion.RotateTowards(Quaternion.identity,correction,recognitionTurn*blend)*head.rotation;
        }

        private void Animate(Transform owner, CraneAnimationCue requested)
        {
            if (!valid || owner != transform) return;
            if (requested == CraneAnimationCue.Farewell) recognitionAt = Time.time;
            cue = requested;
            pose = 0;
        }

        private void LateUpdate()
        {
            if (!valid) return;
            expression?.Apply(articulation,blinkInterval,Remembering ? .35f : cue==CraneAnimationCue.Farewell ? .45f : .04f);
            if (Remembering) return;
            var state = stalker && stalker.isActiveAndEnabled ? stalker.CurrentState : StalkerAI.StalkerState.Idle;
            if (cue != CraneAnimationCue.Farewell && state != StalkerAI.StalkerState.Retreat)
                cue = null;

            Vector3 velocity = agent && agent.enabled && agent.isOnNavMesh ? agent.velocity : Vector3.zero;
            if(finale && !agent.enabled && !cue.HasValue && Time.deltaTime>0)
            {
                Vector3 move=transform.position-previousGuardPosition;
                if(move.sqrMagnitude<.36f) velocity=move/Time.deltaTime;
            }
            previousGuardPosition=transform.position;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            animator.SetFloat(Speed, speed < movementThreshold ? 0f : speed, blendSeconds, Time.deltaTime);

            if (formAnticipation)
                animator.speed = !cue.HasValue && speed < movementThreshold ? 0f : 1f;

            bool protective = finale || (stalker && stalker.PostRevealMode);
            int nextPose = cue switch
            {
                CraneAnimationCue.LightHit => LightHit,
                CraneAnimationCue.HeavyHit => HeavyHit,
                CraneAnimationCue.Catch => Catch,
                CraneAnimationCue.Farewell => Farewell,
                _ when !protective && state == StalkerAI.StalkerState.Search && speed < movementThreshold => Search,
                _ when !protective && state is StalkerAI.StalkerState.Search or StalkerAI.StalkerState.Hunt => Threat,
                _ => Locomotion
            };

            if (nextPose != pose)
            {
                animator.CrossFadeInFixedTime(nextPose, blendSeconds);
                pose = nextPose;
                footPlant?.Clear();
                return;
            }

            if (!gameplayCamera) gameplayCamera = CinematicView.Current ? CinematicView.Current.Eye : Camera.main;
            if (Time.deltaTime>0 && activeSkin && activeSkin.isVisible && animator.speed>0 &&
                (!cue.HasValue || pose==Farewell) && (!CinematicView.Current || !CinematicView.Current.Reduced))
            {
                float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.8f,7.6f,Time.time-recognitionAt));
                Vector3 path=agent && agent.enabled && agent.isOnNavMesh ? agent.desiredVelocity : Vector3.zero;
                float anticipation=path.sqrMagnitude>.1f ? Mathf.Clamp(Vector3.SignedAngle(transform.forward,path,Vector3.up)/52,-1,1) : 0;
                float acknowledge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,1.6f,Time.time-recognitionAt))*(1-release);
                balance.Move(transform,velocity,balanceStrength,alternateRig,pose==Farewell,release,acknowledge,anticipation);
                if(guardian && gameplayCamera && !cue.HasValue)
                {
                    float goal=guardian.Guarding ? guardWeight : 0;
                    bracing=Mathf.MoveTowards(bracing,goal,Time.deltaTime*2.3f);
                    if(bracing>0) balance.Shield(transform,gameplayCamera.transform.position,bracing,speed);
                }
            }
            if(pose==Farewell && activeSkin && activeSkin.isVisible && Time.deltaTime>0)
            {
                float ease=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.5f,Time.time-recognitionAt));
                balance.Kneel(transform,kneelingBalance*ease);
            }
            LookAtDaniel();
            if(gameplayCamera && activeSkin && activeSkin.isVisible)
                FocusEyes(gameplayCamera.transform.position,pose==Farewell || pose==Threat ? 1 : .55f);
            if (footPlant == null) return;
            if ((pose == Locomotion || pose == Threat) && speed >= movementThreshold && !animator.IsInTransition(0) &&
                activeSkin && activeSkin.isVisible && gameplayCamera &&
                (gameplayCamera.transform.position - transform.position).sqrMagnitude <= footFitRange * footFitRange)
                footPlant.Fit(velocity, footContactHeight + (alternateRig ? alternateAnkleAllowance : 0f),
                    maximumFootCorrection, Time.deltaTime);
            else footPlant.Clear();
        }
    }
}
