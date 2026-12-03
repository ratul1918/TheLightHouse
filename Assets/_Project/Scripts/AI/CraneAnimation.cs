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

        private Animator animator;
        private NavMeshAgent agent;
        private StalkerAI stalker;
        private bool finale;
        private bool valid;
        private int pose;
        private CraneAnimationCue? cue;
        private GameObject activeVisual;
        private bool formAnticipation;
        private CraneFootPlant footPlant;
        private Camera gameplayCamera;
        private SkinnedMeshRenderer activeSkin;
        private bool alternateRig;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            stalker = GetComponent<StalkerAI>();
            finale = TryGetComponent<CraneFinale>(out _);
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
            if (activeVisual) activeVisual.SetActive(false);
            if (visual && visual != selected) visual.SetActive(false);
            valid = IsValidVisual(selected);
            if (fallback) fallback.SetActive(!valid);
            if (selected) selected.SetActive(valid);
            activeVisual = selected;
            animator = valid ? selected.GetComponentInChildren<Animator>() : null;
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
        }

        private void OnDisable()
        {
            GameEvents.CraneAnimationRequested -= Animate;
            footPlant?.Clear();
        }

        private void Animate(Transform owner, CraneAnimationCue requested)
        {
            if (!valid || owner != transform) return;
            cue = requested;
            pose = 0;
        }

        private void LateUpdate()
        {
            if (!valid) return;
            var state = stalker && stalker.isActiveAndEnabled ? stalker.CurrentState : StalkerAI.StalkerState.Idle;
            if (cue != CraneAnimationCue.Farewell && state != StalkerAI.StalkerState.Retreat)
                cue = null;

            Vector3 velocity = agent && agent.enabled && agent.isOnNavMesh ? agent.velocity : Vector3.zero;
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

            if (!gameplayCamera) gameplayCamera = Camera.main;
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
