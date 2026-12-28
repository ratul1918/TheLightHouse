using UnityEngine;

namespace TheLightHouse
{
    public enum BoatmanPose { SeatedIdle, SeatedTalking, Pointing, Waving }

    [DisallowMultipleComponent]
    public sealed class BoatmanPresentation : MonoBehaviour
    {
        [SerializeField] private GameObject production;
        [SerializeField] private GameObject fallback;
        [SerializeField, Min(0)] private float warningNodSeconds = 4.32f;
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
            if (!ready) { animator = null; return; }
            balance=new ActorBalance(animator);
            expression = new SpeechExpression(animator,Voice.SpeakerId.Boatman);
            grip = production.transform.parent.Find("Stowed ash oar/Leathered grip");
            arm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            forearm = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        }

        internal Transform Face => animator ? animator.GetBoneTransform(HumanBodyBones.Head) : null;

        [SerializeField, Range(0,1.15f)] float articulation = 1f;
        [SerializeField, Min(.5f)] float blinkInterval = 3.6f;
        [SerializeField, Range(0,1)] float braceStrength = .93f;
        Transform head, arm, forearm, hand, grip;
        [SerializeField, Range(0,1.5f)] float balanceStrength=1;
        ActorBalance balance;
        SpeechExpression expression;
        bool pointing;
        float brace, nodTime;
        internal float Aperture => expression?.Aperture ?? 0;
        [SerializeField,Range(0,1)] float eyeContact=.9f;
        [SerializeField,Range(0,1)] float islandCheck=.65f;
        float attention, warning, glance, silence, accent;
        Quaternion headTurn = Quaternion.identity;
        [SerializeField, Min(.01f)] float headFollow = .16f;
        void LateUpdate()
        {
            if (!animator || !owner || !CinematicView.Current || Time.timeScale == 0) return;
            if (!owner.IsPresenting)
            {
                if (attention>0) { expression.Clear(); attention = 0; }
                return;
            }
            expression.Apply(articulation,blinkInterval,.06f+warning*.46f);
            if (!head) head=Face;
            if (!head) return;
            float blend = 1 - Mathf.Exp(-(owner.IsTalking ? 5.2f : 3.3f)*Time.deltaTime);
            bool quiet=CinematicView.Current.Reduced;
            silence=owner.IsTalking ? 0 : silence+Time.deltaTime;
            float timing=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1.4f,silence));
            // Lead the pointing arm with a look to the headland, then return to Daniel.
            float lookAway = pointing ? 1f : islandCheck * timing * (owner.Returning ? .61f : 1f);
            glance = Mathf.Lerp(glance,quiet ? 0 : lookAway,blend);
            attention = Mathf.Lerp(attention,owner.IsTalking ? 1 : Mathf.Lerp(.72f,owner.Returning ? .51f : .27f,timing),blend);
            warning = Mathf.Lerp(warning,owner.Warning ? 1 : 0,blend);
            float breath=Mathf.Sin(Time.time*1.54f+.21f*Mathf.Sin(Time.time*.64f))+.19f*Mathf.Sin(Time.time*3.08f-.74f);
            if (animator.isActiveAndEnabled && !CinematicView.Current.Reduced)
                balance.Seated(animator.transform,balanceStrength,warning,breath,expression.Aperture,glance);
            Vector3 gaze = CinematicView.Current.Eye.transform.position - head.position;
            if (gaze.sqrMagnitude < .05f) return;
            var tower = (Vector3.up*10 - head.position).normalized;
            gaze = Vector3.Slerp(gaze.normalized,tower,.46f*(1-attention));
            gaze = Vector3.Slerp(gaze,tower,glance*.64f);
            var turn = Quaternion.FromToRotation(animator.transform.forward,gaze.normalized);
            var directed = Quaternion.RotateTowards(Quaternion.identity,turn,12f+23f*attention);
            headTurn = Quaternion.Slerp(headTurn,directed,1-Mathf.Exp(-Time.deltaTime/headFollow));
            head.rotation = headTurn * head.rotation;
            float nod = Mathf.Sin(Mathf.PI*Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-nodTime)/.83f)));
            head.rotation = Quaternion.AngleAxis((quiet ? 0 : accent*nod)+warning*(1.7f+breath),animator.transform.right)*head.rotation;
            // Use one target for eyes and head. Previously his eyes kept tracking Daniel
            // throughout the turn toward the tower.
            expression.Look(head.position + gaze*2f, eyeContact*Mathf.Max(attention,glance));
            brace = Mathf.Lerp(brace,pointing ? 0 : braceStrength,blend);
            if (grip && arm && forearm && hand && brace>.01f)
            {
                Vector3 palm = grip.position + production.transform.parent.TransformVector(new(.035f,.071f,.01f));
                var adjustment = Vector3.ClampMagnitude(palm-hand.position,.18f);
                CraneFootPlant.SolveLimb(arm,forearm,hand,hand.position+adjustment*brace);
            }
        }

        private void OnEnable() => GameEvents.BoatmanPresentationChanged += PoseChanged;
        private void OnDisable()
        {
            GameEvents.BoatmanPresentationChanged -= PoseChanged;
            expression?.Clear();
        }

        private void PoseChanged(Boatman actor, BoatmanPose pose)
        {
            if (actor != owner || !animator) return;
            pointing = pose == BoatmanPose.Pointing;
            if (pose is BoatmanPose.Pointing or BoatmanPose.SeatedTalking)
            {
                accent=owner.Warning ? 4.8f : pointing ? 1.4f : 2.6f;
                nodTime=Time.time+(owner.Warning ? warningNodSeconds : .19f);
            }
            int state = pose switch
            {
                BoatmanPose.SeatedTalking => Talking,
                BoatmanPose.Pointing => Pointing,
                BoatmanPose.Waving => Waving,
                _ => Idle
            };
            if (!animator.HasState(0, state)) return;
            var playing = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
            if (playing.fullPathHash != state || (!playing.loop && playing.normalizedTime >= 1f))
                animator.CrossFadeInFixedTime(state, blendSeconds);
        }
    }
}
