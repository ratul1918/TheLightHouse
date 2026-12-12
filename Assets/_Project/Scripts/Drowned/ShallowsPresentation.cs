using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class ShallowsPresentation : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private SkinnedMeshRenderer skin;
        [SerializeField] private Mesh distantMesh;
        [SerializeField] private Transform[] distantBones;
        [SerializeField, Min(.05f)] private float stepDuration = 1.25f;
        [SerializeField, Min(.05f)] private float referenceSpeed = .85f;
        [SerializeField, Min(0f)] private float blendSeconds = .16f;
        [SerializeField, Range(0f, .1f)] private float scaleVariation = .035f;

        private static readonly int Reach = Animator.StringToHash("Base Layer.Door Reach");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Zombie Idle");
        private static readonly int Walk = Animator.StringToHash("Base Layer.Zombie Walk");
        private static readonly int Retreat = Animator.StringToHash("Base Layer.Retreat Walk");
        private static readonly int Submerge = Animator.StringToHash("Base Layer.Submerge");
        private static readonly int GaitRate = Animator.StringToHash("GaitRate");

        private Mesh nearMesh;
        private Transform[] nearBones;
        private bool reachPending;
        private bool ready;
        private bool playing;
        private bool dawn;
        private bool fullDetail = true;
        private float remainingStride;
        private Vector3 visualRest;
        private Vector3 strideOffset;
        private float submergeLength = 1f;
        private int pose;

        internal bool Initialize(string figureId)
        {
            ready = animator && animator.runtimeAnimatorController && animator.avatar &&
                    animator.avatar.isValid && animator.avatar.isHuman && skin && skin.sharedMesh &&
                    animator.HasState(0, Idle) && animator.HasState(0, Walk) &&
                    animator.HasState(0, Retreat) && animator.HasState(0, Submerge);
            if (!ready)
            {
                gameObject.SetActive(false);
                return false;
            }

            nearMesh = skin.sharedMesh;
            nearBones = skin.bones;
            visualRest = transform.localPosition;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                if (clip.name == "Shallows_Submerge") submergeLength = clip.length;
            uint hash = 2166136261;
            foreach (char c in figureId ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619);
            float phase = (hash & 1023u) / 1024f;
            transform.localScale *= 1f + (phase * 2f - 1f) * scaleVariation;
            animator.keepAnimatorStateOnDisable = true;
            var culling = animator.cullingMode;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Play(Idle, 0, phase);
            animator.Update(0f);
            animator.cullingMode = culling;
            pose = Idle;
            animator.speed = 0f;
            return true;
        }

        internal void SetAuthorized(bool authorized)
        {
            if (!ready || dawn || playing == authorized) return;
            playing = authorized;
            animator.speed = playing ? 1f : 0f;
            if (!playing) SettleStride();
            else if (remainingStride <= 0f && pose!=Reach) FinishStep();
        }

        internal void Step(Vector3 displacement, bool retreat, bool atDoor=false)
        {
            if (!ready || dawn) return;
            reachPending=atDoor;
            if(!playing)
            {
                if(!atDoor && pose==Reach) ChangePose(Idle);
                return;
            }
            float distance = Face(displacement);
            if (distance <= Mathf.Epsilon) return;
            Vector3 movement = transform.parent ? transform.parent.InverseTransformVector(displacement) : displacement;
            strideOffset = transform.localPosition - visualRest - movement;
            transform.localPosition = visualRest + strideOffset;
            animator.SetFloat(GaitRate, PlaybackRate(distance / stepDuration));
            remainingStride = stepDuration;
            ChangePose(retreat ? Retreat : Walk);
        }

        internal void BeginDawnRetreat(Vector3 displacement, float duration)
        {
            if (!ready) return;
            SettleStride();
            reachPending=false;
            dawn = true;
            animator.speed = 1f;
            float distance = Face(displacement);
            animator.SetFloat(GaitRate, PlaybackRate(distance / Mathf.Max(.05f, duration)));
            ChangePose(distance > Mathf.Epsilon ? Retreat : Idle);
        }

        internal void BeginSubmerge(float duration)
        {
            if (!ready) return;
            animator.SetFloat(GaitRate, submergeLength / Mathf.Max(.05f, duration));
            ChangePose(Submerge);
        }

        internal void SetFullDetail(bool value)
        {
            if (!ready || value == fullDetail || !distantMesh) return;
            fullDetail = value;
            skin.sharedMesh = value ? nearMesh : distantMesh;
            skin.bones = value ? nearBones : distantBones;
            skin.shadowCastingMode = value ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private void OnDisable()
        {
            if (!ready) return;
            playing = false;
            reachPending=false;
            dawn = false;
            animator.speed = 0f;
            SettleStride();
        }

        private void Update()
        {
            if (!playing || dawn) return;
            if (pose==Reach && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f)
                ChangePose(Idle);
            if (remainingStride <= 0f) return;
            remainingStride -= Time.deltaTime;
            transform.localPosition = visualRest + strideOffset * Mathf.Clamp01(remainingStride / stepDuration);
            if (remainingStride <= 0f) FinishStep();
        }

        private void FinishStep()
        {
            remainingStride=0;
            transform.localPosition=visualRest;
            if (reachPending && animator.HasState(0,Reach))
            {
                reachPending=false;
                ChangePose(Reach);
            }
            else ChangePose(Idle);
        }

        private void SettleStride()
        {
            remainingStride = 0f;
            transform.localPosition = visualRest;
            if (!animator.isActiveAndEnabled) pose=0;
            else if (pose!=Reach) ChangePose(Idle);
        }

        private float Face(Vector3 displacement)
        {
            displacement.y = 0f;
            if (displacement.sqrMagnitude > .0001f)
                transform.rotation = Quaternion.LookRotation(displacement);
            return displacement.magnitude;
        }

        private float PlaybackRate(float speed) => Mathf.Clamp(speed / referenceSpeed, .55f, 1.4f);

        private void ChangePose(int next)
        {
            if (pose == next) return;
            animator.CrossFadeInFixedTime(next, blendSeconds, 0);
            pose = next;
        }
    }
}
