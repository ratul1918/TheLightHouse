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
        // Height of the ankle bone above the floor when the sole is flat on it.
        [SerializeField, Min(0f)] private float ankleRest = .016f;
        CraneGround ground;

        [SerializeField, Min(0f)] private float alternateAnkleAllowance = .02f;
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
        Transform indexBase, middleBase, littleBase;
        private Transform head,upper,elbow,hand,attackChest,attackHips,opposite;
        [SerializeField,Range(.2f,1)] float reachStrength=.95f;
        [SerializeField, Range(.6f,1.2f)] float captainWalkSpeed = .8f;
        Transform leftArm, leftElbow, leftWrist, spine;
        StrideGait gait;
        // Each rig is measured once, while its boots are still flat.
        readonly System.Collections.Generic.Dictionary<Animator, StrideGait> gaits = new();
        // The keeper Daniel meets at the end walks like any other old man. Only the hunter drags a hip.
        bool Mild => !alternateRig && (finale || stalker && stalker.PostRevealMode);
        bool clad;
        float armsRaised;
        CoatTails coat;
        internal StrideGait Gait => gait != null && gait.Active && activeSkin && activeSkin.isVisible ? gait : null;
        internal Vector3 Face => head ? head.position + Vector3.up * .07f : transform.position + Vector3.up * 1.6f;
        [SerializeField, Min(.5f)] float reachFrom = 3f;
        bool adjustedCadence;

        // The two blend trees use different run clips. Their input thresholds are
        // controller units, not the metres per second travelled by a planted boot.
        float CaptainBlend(float speed, bool threat)
        {
            if (speed <= captainWalkSpeed) return 1.6f * speed / captainWalkSpeed;
            float run = Mathf.InverseLerp(captainWalkSpeed, 3.5f, speed);
            return Mathf.Lerp(1.6f, 3.5f, run * (1f + (threat ? .64f : .37f) * (1f - run)));
        }

        // Two steps of a heavy old man. He lengthens them to run, and one hip never quite follows.
        StrideGait.Style Step(float blend)
        {
            if (!alternateRig)
            {
                float jog = Mathf.InverseLerp(1.75f, 2.7f, blend), limp = Mild ? 0 : 1, land = clad ? landsClad : .20f;
                return new StrideGait.Style
                {
                    Stride = Mathf.Lerp(1.36f, 1.8f, jog), Pace = Mathf.Lerp(1.3f, 2.5f, jog),
                    LeftAt = land, RightAt = land + .5f - .06f * limp * (1 - jog),
                    LeftDuty = Mathf.Lerp(.62f + .03f * limp, .43f, jog), RightDuty = Mathf.Lerp(.62f - .03f * limp, .43f, jog),
                    LeftLift = Mathf.Lerp(.055f, .13f, jog), RightLift = Mathf.Lerp(.055f, .13f, jog) + .03f * limp,
                    Width = Mathf.Lerp(.095f, .075f, jog), Stand = Mathf.Lerp(humanRise, .15f, jog), Heel = true
                };
            }
            float run = Mathf.InverseLerp(1.8f, 3.4f, blend);
            return new StrideGait.Style
            {
                Stride = Mathf.Lerp(1.66f, 2.15f, run), Pace = Mathf.Lerp(1.9f, 3.4f, run),
                LeftAt = Mathf.Lerp(alternateRig ? .10f : .20f, .25f, run), RightAt = Mathf.Lerp(.58f, .75f, run),
                LeftDuty = Mathf.Lerp(.64f, .38f, run), RightDuty = Mathf.Lerp(.58f, .37f, run),
                LeftLift = Mathf.Lerp(.05f, .17f, run), RightLift = Mathf.Lerp(.09f, .19f, run),
                Width = Mathf.Lerp(.125f, .085f, run), Stand = .05f
            };
        }

        // His clips were made for a shorter man and leave him sitting. The hips may rise this far to straighten the leg he stands on.
        [SerializeField, Range(0, .25f)] float humanRise = .22f;
        [SerializeField, Range(0, 1)] float landsClad = 0f;

        // The opposite arm goes with each leg. The elbow closes as he starts to run.
        void SwingArms(float speed, float blend, float weight)
        {
            float run = Mathf.InverseLerp(1.75f, 2.7f, blend);
            float reach = Mathf.Lerp(.10f, .30f, Mathf.InverseLerp(.3f, 1.4f, speed)) + .16f * run;
            float beat = 2 * Mathf.PI * (Cycle - Step(blend).LeftAt);
            float at = Mathf.Cos(beat - .15f), late = Mathf.Cos(beat - .5f);
            if (spine) spine.rotation = Quaternion.AngleAxis(-4.5f * weight * at, transform.up) *
                Quaternion.AngleAxis(1.6f * weight * Mathf.Sin(beat), transform.forward) * spine.rotation;
            Arm(leftArm, leftElbow, leftWrist, -1, -at, -late);
            Arm(upper, elbow, hand, 1, at, late);

            void Arm(Transform shoulder, Transform joint, Transform wrist, float side, float swing, float follow) =>
                StrideGait.Hang(transform, shoulder, joint, wrist, side, new(.17f, -1, .02f - .10f * run + reach * swing),
                    new(.06f - .16f * run, -1 + .95f * run, .20f + .75f * run + (reach + .06f) * follow), weight);
        }

        // The captain's ankles are where a man's are. The keeper's joint sits under the ball of his boot.
        float AnkleOver(float slack) => coat ? coat.AnkleHeight : ankleRest + slack + (alternateRig ? alternateAnkleAllowance : 0f);

        static bool Tree(int state) => state == Locomotion || state == Threat;

        float Cycle
        {
            get
            {
                var state = animator.GetCurrentAnimatorStateInfo(0);
                if (animator.IsInTransition(0) && Tree(animator.GetNextAnimatorStateInfo(0).fullPathHash)) state = animator.GetNextAnimatorStateInfo(0);
                return Mathf.Repeat(state.normalizedTime, 1);
            }
        }

        float CycleSeconds => Mathf.Max(.2f, (animator.IsInTransition(0) && Tree(animator.GetNextAnimatorStateInfo(0).fullPathHash)
            ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0)).length);

        // The walking clip holds both arms out like a sleepwalker. They hang, and only rise for the last steps to Daniel.
        // He holds Daniel by the collar and looks at him before he lets him fall.
        float gripped;
        readonly System.Collections.Generic.Dictionary<Transform, Vector3> faces = new();
        bool Gripping => CatchSequence.Held == transform;
        void Grip()
        {
            gripped = Mathf.MoveTowards(gripped, Gripping ? 1 : 0, Time.deltaTime * (Gripping ? 5.5f : 2.4f));
            if (gripped <= 0 || !gameplayCamera || !activeSkin || !activeSkin.isVisible) return;
            var eye = gameplayCamera.transform;
            var toward = Vector3.ProjectOnPlane(eye.position - transform.position, Vector3.up);
            if (Gripping && toward.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 420 * Time.deltaTime);
            float weight = Mathf.SmoothStep(0, 1, gripped);
            Hold(leftArm, leftElbow, leftWrist, -1);
            Hold(upper, elbow, hand, 1);

            void Hold(Transform shoulder, Transform joint, Transform wrist, float side)
            {
                if (!shoulder || !joint || !wrist) return;
                float reach = Vector3.Distance(shoulder.position, joint.position) + Vector3.Distance(joint.position, wrist.position);
                var collar = eye.position - Vector3.up * .19f + transform.right * (side * .17f) - toward.normalized * .06f;
                var goal = shoulder.position + Vector3.ClampMagnitude(collar - shoulder.position, reach * .96f);
                var before = wrist.position - joint.position; var turn = wrist.rotation;
                CraneFootPlant.SolveLimb(shoulder, joint, wrist, Vector3.Lerp(wrist.position, goal, weight), transform.right * side * .8f - Vector3.up);
                wrist.rotation = Quaternion.FromToRotation(before, wrist.position - joint.position) * turn;
            }
        }

        void CarryArms(float speed, bool hunting)
        {
            float blend = animator.GetFloat(Speed);
            bool near = hunting && gameplayCamera && (gameplayCamera.transform.position - transform.position).sqrMagnitude < reachFrom * reachFrom;
            armsRaised = Mathf.MoveTowards(armsRaised, near ? 1 : 0, Time.deltaTime * (near ? 3.2f : 1.4f));
            bool human = !alternateRig;
            // At the end his hands come up only for one of the dead, and only when it is within reach.
            float weight = Mathf.InverseLerp(.05f, .5f, speed) * (human ? 1 : 1 - Mathf.InverseLerp(2.5f, 3.3f, blend)) *
                (1 - Mathf.SmoothStep(0, 1, armsRaised)) * (1 - (guardian && !guardian.Attacker ? 0 : bracing));
            if (animator.IsInTransition(0) && !Tree(animator.GetCurrentAnimatorStateInfo(0).fullPathHash))
                weight *= Mathf.SmoothStep(0, 1, animator.GetAnimatorTransitionInfo(0).normalizedTime);
            weight *= .94f;
            if (weight <= 0) return;
            if (human) { SwingArms(speed, blend, weight); return; }
            float beat = 2 * Mathf.PI * (Cycle - Step(blend).LeftAt);
            // The trunk rolls over the standing leg and the head stays low between the shoulders.
            if (spine) spine.rotation = Quaternion.AngleAxis(4.5f * weight * Mathf.Sin(beat), transform.forward) *
                Quaternion.AngleAxis(-5 * weight * Mathf.Cos(beat), transform.up) * spine.rotation;
            float swing = .26f * Mathf.Cos(beat - .3f), late = .36f * Mathf.Cos(beat - .85f);
            StrideGait.Hang(transform, leftArm, leftElbow, leftWrist, -1, new(.27f, -1, .04f - .7f * swing), new(.13f, -1, .26f - .7f * late), weight);
            StrideGait.Hang(transform, upper, elbow, hand, 1, new(.27f, -1, .08f + swing), new(.13f, -1, .30f + late), weight);
        }

        // Between two blows his hands stay up and open, he leans over Daniel and his whole back moves with each breath.
        float loom, fury;
        internal float Fury => fury;
        void Loom(float speed)
        {
            bool wants = stalker.Looming;
            loom = Mathf.MoveTowards(loom, wants ? 1 : 0, Time.deltaTime * (wants ? 3.4f : 1.6f));
            if (loom <= 0 || !gameplayCamera) return;
            float weight = Mathf.SmoothStep(0, 1, loom) * (stalker.Attacking ? 1 : 1 - Mathf.InverseLerp(1.4f, 2.4f, speed));
            if (weight <= 0) return;
            float swing = Mathf.Max(stalker.ReachWeight, Mathf.SmoothStep(0, 1, stalker.SwingPhase / .3f));
            float breath = Mathf.Sin(Time.time * 4.6f);
            if (attackChest) attackChest.rotation = Quaternion.AngleAxis(weight * (1 - swing) * (15 + 2.6f * breath), transform.right) * attackChest.rotation;
            Raise(leftArm, leftElbow, leftWrist, -1, stalker.Heavy ? 1 - swing : 1);
            Raise(upper, elbow, hand, 1, 1 - swing);

            void Raise(Transform shoulder, Transform joint, Transform wrist, float side, float share)
            {
                if (!shoulder || !joint || !wrist || share <= 0) return;
                float length = Vector3.Distance(shoulder.position, joint.position) + Vector3.Distance(joint.position, wrist.position);
                var goal = shoulder.position + (transform.forward * .68f + transform.right * (side * .20f) +
                    transform.up * (-.30f + .03f * breath - side * .05f)) * length;
                var before = wrist.position - joint.position; var turn = wrist.rotation;
                CraneFootPlant.SolveLimb(shoulder, joint, wrist, Vector3.Lerp(wrist.position, goal, weight * share), transform.right * side - Vector3.up * .55f);
                wrist.rotation = Quaternion.FromToRotation(before, wrist.position - joint.position) * turn;
            }
        }

        void StrikePose(float amount)
        {
            float wind=stalker.SwingPhase;
            float draw=Mathf.SmoothStep(0,1,wind/.47f)*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.89f,wind)));
            if(!upper || !hand || !elbow || !gameplayCamera || amount<=0 && draw<=0)return;
            float length=Vector3.Distance(upper.position,elbow.position)+Vector3.Distance(elbow.position,hand.position);
            float through=stalker.FollowThrough;
            // Locomotion can leave the animated shoulder line broadside to the
            // agent. Square the stance while loading, before the boot solve.
            if (opposite && attackHips)
            {
                float plant = wind > 0 ? Mathf.SmoothStep(0,1,wind/.64f) : Mathf.Min(1,amount*1.35f);
                Vector3 across = Vector3.ProjectOnPlane(upper.position-opposite.position,Vector3.up);
                float yaw = Mathf.Clamp(Vector3.SignedAngle(across,transform.right,Vector3.up),-105,105);
                attackHips.rotation = Quaternion.AngleAxis(yaw*plant,Vector3.up)*attackHips.rotation;
                // Load the trailing hip before shifting onto the lead boot.
                attackHips.position += transform.forward*(amount*.087f-.041f*draw+.012f*through)
                    +transform.right*(.037f*draw-.022f*amount-.013f*through)-Vector3.up*(.044f*draw+.027f*amount);
            }
            // Coil the right shoulder back, then drive across the planted stance.
            if(attackChest)
                attackChest.rotation=Quaternion.AngleAxis((stalker.Heavy ? .15f : 1)*(21f*draw-13f*amount-7f*through),transform.up)*
                    Quaternion.AngleAxis(stalker.Heavy ? 24f*amount-15f*draw+8f*through : 13f*amount-3f*draw,transform.right)*attackChest.rotation;
            if(upper.parent && upper.parent!=attackChest)
                upper.parent.rotation=Quaternion.AngleAxis(draw*11-amount*7-through*4,transform.up)*upper.parent.rotation;
            // The heavy blow comes down from over his head. The quick ones come round from the shoulder.
            var ready=stalker.Heavy ? upper.position+transform.right*.09f+transform.up*(length*.90f)-transform.forward*.10f
                : upper.position+transform.right*.29f+transform.up*.18f+transform.forward*.28f;
            var goal=Vector3.MoveTowards(upper.position,stalker.StrikeTarget,length*.985f)
                -(transform.right*.13f+transform.up*.085f)*through;
            // Keep the follow-through on the chest side of the near plane.
            var eye=gameplayCamera.transform.position;
            var offset=goal-eye;
            if(offset.sqrMagnitude<.0625f) goal=eye+offset.normalized*.25f;
            var start=Vector3.Lerp(hand.position,ready,draw*.92f);
            var lowerAxis = hand.position-elbow.position;
            var wristRotation = hand.rotation;
            CraneFootPlant.SolveLimb(upper,elbow,hand,Vector3.Lerp(start,goal,Mathf.Lerp(reachStrength,1,amount)*amount),
                transform.right-Vector3.up*(.45f+.24f*draw-.13f*through));
            hand.rotation=Quaternion.FromToRotation(lowerAxis,hand.position-elbow.position)*wristRotation;
            if(stalker.Heavy && leftArm && leftElbow && leftWrist)
            {
                // Both fists go up together and fall together.
                float reach=Vector3.Distance(leftArm.position,leftElbow.position)+Vector3.Distance(leftElbow.position,leftWrist.position);
                var high=leftArm.position-transform.right*.05f+transform.up*(reach*.90f)-transform.forward*.10f;
                var low=leftArm.position+Vector3.ClampMagnitude(goal-transform.right*.16f-leftArm.position,reach*.97f);
                CraneFootPlant.SolveLimb(leftArm,leftElbow,leftWrist,
                    Vector3.Lerp(Vector3.Lerp(leftWrist.position,high,draw*.92f),low,Mathf.Lerp(reachStrength,1,amount)*amount),
                    -transform.right-Vector3.up*(.45f+.24f*draw));
            }
            var strike=(stalker.StrikeTarget-upper.position).normalized;
            hand.rotation=GateInterception.FacePalm(hand,indexBase,middleBase,littleBase,
                strike,transform.up+transform.right*.34f,Mathf.SmoothStep(0,1,amount))*hand.rotation;
        }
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
        [SerializeField, Min(.32f)] float contactClearance = .68f;
        [SerializeField, Min(.1f)] float releaseSpeed = 2.2f;
        Vector3 presentationShift;
        Vector3 lastLocal;
        float separation;

        void RemoveClearance()
        {
            if (activeVisual && presentationShift != Vector3.zero && activeVisual.transform.localPosition == lastLocal)
                activeVisual.transform.localPosition -= presentationShift;
            presentationShift = Vector3.zero;
        }

        void ProtectCamera()
        {
            RemoveClearance();
            if (!head || !activeVisual || !stalker || activeVisual.transform == transform || Remembering) return;
            if (!gameplayCamera) gameplayCamera = CinematicView.Current ? CinematicView.Current.Eye : Camera.main;
            if (!gameplayCamera) return;
            // A collapsing eye passes below the head on the stairs. Protect the whole torso.
            Vector3 eye=gameplayCamera.transform.position;
            var basePoint=transform.position+Vector3.up*.27f;
            var axisBody=head.position-basePoint;
            float along=Mathf.Clamp01(Vector3.Dot(eye-basePoint,axisBody)/Mathf.Max(.001f,axisBody.sqrMagnitude));
            Vector3 away = basePoint+axisBody*along-eye;
            float gap = Mathf.Max(contactClearance, gameplayCamera.nearClipPlane + .36f);
            float required = Mathf.Sqrt(Mathf.Max(0,gap*gap-away.y*away.y));
            away.y = 0;
            float distance = away.magnitude;
            separation = Mathf.Max(required-distance, Mathf.MoveTowards(separation,0,releaseSpeed*Time.deltaTime));
            if (separation <= 0) return;
            Vector3 axis = distance > .06f ? away / distance : -transform.forward;
            var root = activeVisual.transform;
            var original = root.localPosition;
            root.position += axis * separation;
            lastLocal = root.localPosition;
            presentationShift = lastLocal - original;
        }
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
            RemoveClearance();
            separation = 0;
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
            // Read once per rig, before anything has moved the neck.
            if (head && !faces.ContainsKey(head)) faces[head] = Quaternion.Inverse(head.rotation) * animator.transform.forward;
            attackChest=animator ? animator.GetBoneTransform(HumanBodyBones.Chest) : null;
            attackHips=animator ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
            opposite=animator ? animator.GetBoneTransform(HumanBodyBones.LeftUpperArm) : null;
            upper=animator?animator.GetBoneTransform(HumanBodyBones.RightUpperArm):null;
            elbow=animator?animator.GetBoneTransform(HumanBodyBones.RightLowerArm):null;
            hand=animator?animator.GetBoneTransform(HumanBodyBones.RightHand):null;
            indexBase=animator?animator.GetBoneTransform(HumanBodyBones.RightIndexProximal):null;
            middleBase=animator?animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal):null;
            littleBase=animator?animator.GetBoneTransform(HumanBodyBones.RightLittleProximal):null;
            activeSkin = animator ? selected.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            footPlant = animator ? new CraneFootPlant(transform, animator) : null;
            ground = animator ? new CraneGround(transform, animator) : null;
            // A culled rig writes its pose after LateUpdate on the frame it returns to view,
            // which showed one unsettled frame as Daniel turned round.
            if (animator) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            alternateRig = useAlternate;
            adjustedCadence = false;
            leftArm = animator ? animator.GetBoneTransform(HumanBodyBones.LeftUpperArm) : null;
            leftElbow = animator ? animator.GetBoneTransform(HumanBodyBones.LeftLowerArm) : null;
            leftWrist = animator ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;
            spine = animator ? animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            gait = null;
            if (animator && !gaits.TryGetValue(animator, out gait)) gaits[animator] = gait = new StrideGait(transform, animator, !useAlternate);
            gait?.Clear();
            clad = false;
            if (animator && finale && !useAlternate)
            {
                // The ferryman's walk and stance, which are a living man's.
                var shore = Resources.Load<AnimatorOverrideController>("CraneShore");
                if (shore && (shore == animator.runtimeAnimatorController || shore.runtimeAnimatorController == animator.runtimeAnimatorController))
                {
                    animator.runtimeAnimatorController = shore;
                    clad = true;
                }
            }
            armsRaised = loom = fury = 0;
            coat = animator ? animator.GetComponent<CoatTails>() : null;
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
            RemoveClearance();
            separation = 0;
            GameEvents.CraneAnimationRequested -= Animate;
            GameEvents.StoryBeatTriggered -= Story;
            if (adjustedCadence && animator) animator.speed = 1f;
            adjustedCadence = false;
            expression?.Clear();
            lowered = 0;
            footPlant?.Clear();
            gait?.Clear();
            ground?.Clear();
        }

        void Story(StoryBeatTriggeredEvent beat)
        {
            if (beat.Id is "A2-B03" or "A3-B04" or "A4-B05" or "A5-B02" or "A5-B03") recognitionAt = Time.time;
        }

        [SerializeField,Range(0,1)] float eyeContact=.92f;
        internal void FocusEyes(Vector3 target,float attention) => expression?.Look(target,eyeContact*attention);

        float attention;
        float cornerLook;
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
            if(stalker && !stalker.PostRevealMode)
            {
                float listen=stalker.Listening;
                // Anticipate a real bend in the current patrol or search path.
                if(agent && agent.isOnNavMesh && agent.hasPath && !agent.isStopped && !stalker.Attacking)
                {
                    Vector3 lead=Vector3.ProjectOnPlane(agent.steeringTarget-transform.position,Vector3.up);
                    float look=lead.sqrMagnitude>.04f ?
                        Mathf.Clamp(Vector3.SignedAngle(transform.forward,lead,Vector3.up)*.43f,-19,19) : 0;
                    cornerLook=Mathf.MoveTowardsAngle(cornerLook,look,Time.deltaTime*81f);
                }
                else cornerLook=Mathf.MoveTowards(cornerLook,0,Time.deltaTime*90f);
                head.rotation=Quaternion.AngleAxis(cornerLook,Vector3.up)*head.rotation;
                if(listen>0) head.rotation=Quaternion.AngleAxis(8*listen,transform.forward)*head.rotation;
                // The moment he sees Daniel the head comes round before anything else moves.
                float track=stalker.Noticing || Gripping ? 1 : stalker.CurrentState==StalkerAI.StalkerState.Hunt ? .83f : 0;
                attention=Mathf.MoveTowards(attention,track,Time.deltaTime*(stalker.Noticing || Gripping ? 11f : 3.8f));
                blend=Mathf.Max(blend,attention);
            }
            if (blend<=0) return;
            Vector3 toEye = gameplayCamera.transform.position-head.position;
            bool snapped=Gripping || stalker && stalker.Noticing;
            if (Vector3.Dot(toEye.normalized,transform.forward)<(snapped ? -.25f : .3f)) return;
            // Whatever the clip does with the neck, a man who has seen Daniel looks straight at him.
            bool hunting = stalker && !stalker.PostRevealMode && stalker.CurrentState==StalkerAI.StalkerState.Hunt;
            var gaze = (snapped || hunting) && faces.TryGetValue(head,out var axis) ? head.rotation*axis : transform.forward;
            var correction = Quaternion.FromToRotation(gaze,toEye.normalized);
            head.rotation = Quaternion.RotateTowards(Quaternion.identity,correction,(hunting ? 105 : snapped ? 68 : recognitionTurn)*blend)*head.rotation;
        }

        private void Animate(Transform owner, CraneAnimationCue requested)
        {
            if (!valid || owner != transform || ShorePerformance) return;
            if (requested == CraneAnimationCue.Farewell) recognitionAt = Time.time;
            cue = requested;
            pose = 0;
        }

        internal bool ShorePerformance { get; set; }

        private void LateUpdate()
        {
            if (!valid) return;
            ground?.Release();
            if (ShorePerformance)
            {
                expression?.Apply(articulation, blinkInterval, .48f);
                return;
            }
            ProtectCamera();
            expression?.Apply(articulation,blinkInterval,Remembering ? .35f : cue==CraneAnimationCue.Farewell ? .45f : .04f,
                fury = Mathf.MoveTowards(fury, !Remembering && !cue.HasValue && stalker && !stalker.PostRevealMode && (stalker.Looming || Gripping) ? 1 : 0, Time.deltaTime * 4));
            if (Remembering) return;
            var state = stalker && stalker.isActiveAndEnabled ? stalker.CurrentState : StalkerAI.StalkerState.Idle;
            if (cue != CraneAnimationCue.Farewell && state != StalkerAI.StalkerState.Retreat)
                cue = null;

            Vector3 velocity = agent && agent.enabled && agent.isOnNavMesh ? agent.velocity : Vector3.zero;
            Vector3 displacement = transform.position - previousGuardPosition;
            if (agent && agent.enabled && agent.isOnNavMesh && Time.deltaTime>0 && displacement.sqrMagnitude<.36f)
            {
                var travel = Vector3.ClampMagnitude(displacement / Time.deltaTime, agent.speed);
                // A path may demand motion into a closed door. Animate only travel that occurred.
                velocity = travel;
            }
            if(finale && (!agent || !agent.enabled) && !cue.HasValue && Time.deltaTime>0)
            {
                if(displacement.sqrMagnitude<.36f) velocity=displacement/Time.deltaTime;
            }
            previousGuardPosition=transform.position;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;


            if (formAnticipation)
                animator.speed = !cue.HasValue && speed < movementThreshold ? 0f : 1f;

            bool protective = finale || (stalker && stalker.PostRevealMode);
            int nextPose = cue switch
            {
                _ when Gripping => Locomotion,
                CraneAnimationCue.LightHit => LightHit,
                CraneAnimationCue.HeavyHit => HeavyHit,
                CraneAnimationCue.Catch => Catch,
                CraneAnimationCue.Farewell => Farewell,
                _ when !protective && state == StalkerAI.StalkerState.Search && speed < movementThreshold => Search,
                // The calm idle gazes round over its shoulder. He never does that with Daniel in front of him.
                _ when speed < movementThreshold => !protective && state == StalkerAI.StalkerState.Hunt ? Threat : Locomotion,
                _ when !protective && state is StalkerAI.StalkerState.Search or StalkerAI.StalkerState.Hunt => Threat,
                _ => Locomotion
            };

            bool humanStride = !alternateRig && !formAnticipation && (nextPose == Locomotion || nextPose == Threat);
            bool captainStride = alternateRig && !formAnticipation &&
                (nextPose == Locomotion || nextPose == Threat);
            float blend = speed < movementThreshold ? 0 : speed;
            if (captainStride) blend = CaptainBlend(blend, nextPose == Threat);
            if (speed < movementThreshold) animator.SetFloat(Speed, 0f, blendSeconds*.46f, Time.deltaTime);
            else animator.SetFloat(Speed, blend, blendSeconds, Time.deltaTime);
            // The boots cover the ground the body covers. The clip keeps time with them.
            if (captainStride || humanStride)
                animator.speed = speed < movementThreshold ? 1 : Mathf.Clamp(StrideGait.Rate(Step(animator.GetFloat(Speed)), speed) * CycleSeconds, .3f, 4);
            else if (adjustedCadence && !formAnticipation)
                animator.speed = 1f;
            adjustedCadence = captainStride || humanStride;

            if (nextPose != pose)
            {
                // Both trees share the same walk, so carry the step across instead of starting it again.
                if (Tree(pose) && Tree(nextPose)) animator.CrossFadeInFixedTime(nextPose, blendSeconds, 0, Cycle * CycleSeconds);
                else animator.CrossFadeInFixedTime(nextPose, blendSeconds);
                pose = nextPose;
                footPlant?.Clear();
                return;
            }

            if (!gameplayCamera) gameplayCamera = CinematicView.Current ? CinematicView.Current.Eye : Camera.main;
            if (Time.deltaTime>0 && activeSkin && activeSkin.isVisible && animator.speed>0 &&
                (!cue.HasValue || pose==Farewell || Gripping) && (!CinematicView.Current || !CinematicView.Current.Reduced))
            {
                float release=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.8f,7.6f,Time.time-recognitionAt));
                Vector3 path=agent && agent.enabled && agent.isOnNavMesh ? agent.desiredVelocity : Vector3.zero;
                float anticipation=path.sqrMagnitude>.1f ? Mathf.Clamp(Vector3.SignedAngle(transform.forward,path,Vector3.up)/52,-1,1) : 0;
                float acknowledge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,1.6f,Time.time-recognitionAt))*(1-release);
                balance.Move(transform,velocity,balanceStrength,alternateRig,pose==Farewell,release,acknowledge,anticipation);
                if ((captainStride || humanStride) && !(stalker && stalker.ReachWeight > 0)) CarryArms(speed, state == StalkerAI.StalkerState.Hunt && !protective);
                if(stalker && stalker.ReachWeight>0 && gameplayCamera)
                    balance.Shield(transform,gameplayCamera.transform.position,Mathf.SmoothStep(0,1,stalker.ReachWeight),speed);
                if(guardian && gameplayCamera && !cue.HasValue)
                {
                    float goal=guardian.Guarding ? guardWeight : 0;
                    bracing=Mathf.MoveTowards(bracing,goal,Time.deltaTime*2.3f);
                    if(bracing>0) balance.Shield(transform,CourtyardIntervention.Threat(gameplayCamera.transform.position),bracing,speed);
                }
            }
            if(pose==Farewell && activeSkin && activeSkin.isVisible && Time.deltaTime>0)
            {
                float ease=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.5f,Time.time-recognitionAt));
                balance.Kneel(transform,kneelingBalance*ease);
            }
            LookAtDaniel();
            Grip();
            if(gameplayCamera && activeSkin && activeSkin.isVisible)
                FocusEyes(CourtyardIntervention.Threat(gameplayCamera.transform.position),pose==Farewell || pose==Threat ? 1 : .55f);
            // A culled rig keeps its last bone transforms. Reapplying the additive
            // lunge to that pose would accumulate the hip offset every frame.
            if(stalker && !protective && !cue.HasValue && activeSkin && activeSkin.isVisible)
            {
                // Squaring up for a blow swings the hips and chest round. His eyes stay on Daniel while it does.
                var look = head ? head.rotation : Quaternion.identity;
                Loom(speed);
                StrikePose(stalker.ReachWeight);
                if (head) head.rotation = Quaternion.RotateTowards(head.rotation, look, 110);
            }
            if (footPlant == null) return;
            // Settle after every pose layer and before the boots are pinned.
            if (activeSkin && (pose == Locomotion || pose == Threat || pose == Search))
                ground.Settle(AnkleOver(0), Time.deltaTime);
            else ground.Clear();
            float sole = AnkleOver(.012f);
            bool shown = activeSkin && activeSkin.isVisible;
            if (shown && (captainStride || humanStride) && speed >= movementThreshold && !(stalker && stalker.ReachWeight > 0))
            {
                gait.Walk(velocity, Cycle, Step(animator.GetFloat(Speed)), sole, Time.deltaTime);
                footPlant.Clear();
                return;
            }
            if (shown && !alternateRig && Tree(pose) && speed < movementThreshold && !(stalker && stalker.ReachWeight > 0) && !Gripping)
            {
                gait.Stand(.105f, humanRise, sole, Time.deltaTime);
                footPlant.Clear();
                return;
            }
            if (shown && (Tree(pose) || !alternateRig)) gait.Rest(sole, Time.deltaTime);
            else gait.Clear();
            var observer=gameplayCamera ? CourtyardIntervention.PresentationEye(gameplayCamera.transform.position) : transform.position;
            if (shown && gameplayCamera && Tree(pose) && stalker && stalker.ReachWeight>0 && !animator.IsInTransition(0) &&
                (observer - transform.position).sqrMagnitude <= footFitRange * footFitRange)
                footPlant.Fit(velocity, sole, maximumFootCorrection, Time.deltaTime, true);
            else if (shown && Tree(pose)) footPlant.Release(maximumFootCorrection, Time.deltaTime);
            else footPlant.Clear();
        }
    }
}
