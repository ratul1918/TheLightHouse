using UnityEngine;

namespace TheLightHouse
{
    public enum BoatmanPose { SeatedIdle, SeatedTalking, Pointing, Waving }

    [DisallowMultipleComponent]
    public sealed class BoatmanPresentation : MonoBehaviour
    {
        [SerializeField] private GameObject production;
        [SerializeField] private GameObject fallback;
        [SerializeField, Min(0)] private float blendSeconds = .18f;

        private static readonly int Idle = Animator.StringToHash("Base Layer.SittingIdle");
        private static readonly int Talking = Animator.StringToHash("Base Layer.SittingTalking");
        private static readonly int Pointing = Animator.StringToHash("Base Layer.Pointing");
        private static readonly int Waving = Animator.StringToHash("Base Layer.Waving");

        private Boatman owner;
        private Animator animator;

        private void Awake()
        {
            owner = GetComponent<Boatman>();
            if (production) animator = production.GetComponentInChildren<Animator>(true);
            var skin = production ? production.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            bool ready = animator && animator.avatar && animator.avatar.isValid && animator.avatar.isHuman &&
                animator.runtimeAnimatorController && animator.runtimeAnimatorController.animationClips.Length > 0 &&
                skin && skin.sharedMesh;
            if (production) production.SetActive(ready);
            if (fallback)
                foreach (var renderer in fallback.GetComponentsInChildren<Renderer>(true))
                    if (!renderer.transform.IsChildOf(transform)) renderer.enabled = !ready;
            if (!ready) animator = null;
        }

        internal Transform Face => animator ? animator.GetBoneTransform(HumanBodyBones.Head) : null;

        private void OnEnable() => GameEvents.BoatmanPresentationChanged += PoseChanged;
        private void OnDisable() => GameEvents.BoatmanPresentationChanged -= PoseChanged;

        private void PoseChanged(Boatman actor, BoatmanPose pose)
        {
            if (actor != owner || !animator) return;
            int state = pose switch
            {
                BoatmanPose.SeatedTalking => Talking,
                BoatmanPose.Pointing => Pointing,
                BoatmanPose.Waving => Waving,
                _ => Idle
            };
            animator.CrossFadeInFixedTime(state, blendSeconds);
        }
    }
}
