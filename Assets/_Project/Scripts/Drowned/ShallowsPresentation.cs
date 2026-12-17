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

        [SerializeField, Min(1)] float turnRate=145f;
        [SerializeField, Range(0,.75f)] float settleStrength=.42f;
        Quaternion facing;
        bool turning;
        float leadingShoulder;
        [SerializeField,Range(0,.16f)] float cadenceSpread=.09f;
        [SerializeField,Range(0,9)] float attentionDegrees=5.5f;
        Transform chest,head,shoulder;
        float phase,cadence,elapsed,walkLength,idleLength;
        [SerializeField, Range(0,1)] float soakedSmoothness=.58f;
        [SerializeField, Min(1)] float plantRange=15;
        [SerializeField, Range(0,15)] float dragAngle=8f;
        CraneFootPlant contact;
        Transform leftArm,rightArm,leftElbow,rightElbow,leftBoot,rightBoot;
        Vector3 motion;
        float resistance,load;
        bool passage,reached;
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
            contact=new CraneFootPlant(transform,animator);
            leftArm=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftElbow=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightElbow=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftBoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightBoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            nearBones = skin.bones;
            visualRest = transform.localPosition;
            facing=transform.rotation;
            chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if(clip.name=="Shallows_Submerge") submergeLength=clip.length;
                if(clip.name=="Horror Walk") walkLength=clip.length;
                if(clip.name=="Horror Idle") idleLength=clip.length;
            }
            uint hash = 2166136261;
            foreach (char c in figureId ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619);
            phase=(hash & 1023u)/1024f;
            cadence=1+cadenceSpread*(((hash>>10)&255u)/127.5f-1);
            elapsed=phase*4;
            var damp=new MaterialPropertyBlock();
            skin.GetPropertyBlock(damp);
            damp.SetFloat("_Smoothness",soakedSmoothness+.06f*(phase-.5f));
            damp.SetColor("_BaseColor",Color.Lerp(new Color(.72f,.78f,.81f),new Color(.93f,.96f,.98f),phase));
            skin.SetPropertyBlock(damp);
            head=animator.GetBoneTransform(HumanBodyBones.Head);
            shoulder=animator.GetBoneTransform(phase>.5f ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
            leadingShoulder=phase>.5f ? 1 : -1;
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

        internal void BeginPassage()
        {
            passage=true;
            transform.localPosition=visualRest;
            remainingStride=0;
            contact.Clear();
        }

        internal void HoldPassage()
        {
            if(!playing) return;
            playing=false;
            animator.speed=0;
            contact.Clear();
        }

        internal void MovePassage(Vector3 heading,Vector3 velocity,float depth,bool sinking,bool atDoor)
        {
            if(!playing)
            {
                playing=true;
                animator.speed=pose==Idle ? cadence : 1;
            }
            motion=velocity;
            resistance=depth;
            Face(heading);
            if(sinking)
            {
                if(pose!=Submerge) BeginSubmerge(2.1f);
                return;
            }
            if(atDoor)
            {
                if(!reached && animator.HasState(0,Reach)) ChangePose(Reach);
                reached=true;
                return;
            }
            reached=false;
            float speed=velocity.magnitude;
            animator.SetFloat(GaitRate,Mathf.Clamp(speed*cadence/referenceSpeed,.55f,2.08f));
            ChangePose(speed<.08f ? Idle : dawn ? Retreat : Walk);
        }

        internal void SetAuthorized(bool authorized)
        {
            if (!ready || dawn || playing == authorized) return;
            playing = authorized;
            animator.speed = playing ? (pose==Idle ? cadence : 1) : 0;
            if (!playing) contact.Clear();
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
            playing = turning = false;
            reachPending=false;
            dawn = false;
            animator.speed = 0f;
            SettleStride();
        }

        private void Update()
        {
            if (!ready || (!playing && !dawn) || Time.deltaTime<=0) return;
            elapsed+=Time.deltaTime*cadence;
            if (turning)
            {
                transform.rotation=Quaternion.RotateTowards(transform.rotation,facing,turnRate*Time.deltaTime);
                turning=Quaternion.Angle(transform.rotation,facing)>.05f;
            }
            if (dawn) return;
            if (pose==Reach && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f)
                ChangePose(Idle);
            if (remainingStride <= 0f) return;
            var last=transform.position;
            remainingStride -= Time.deltaTime;
            float remaining=Mathf.Clamp01(remainingStride/stepDuration);
            float travel=Mathf.Lerp(remaining,Mathf.SmoothStep(0,1,remaining),settleStrength);
            transform.localPosition = visualRest + strideOffset * travel;
            motion=(transform.position-last)/Time.deltaTime;
            if (remainingStride <= 0f) FinishStep();
        }

        private void LateUpdate()
        {
            if (!ready || (!playing && !dawn) || !fullDetail || !chest || !skin.isVisible ||
                pose==Submerge || Time.deltaTime<=0 || (CinematicView.Current && CinematicView.Current.Reduced)) return;
            bool walking=pose==Walk || pose==Retreat;
            float speed=walking ? Mathf.Clamp01(motion.magnitude/referenceSpeed) : 0;
            float support=leftBoot && rightBoot ? Mathf.Clamp((rightBoot.position.y-leftBoot.position.y)*7,-1,1) : 0;
            load=Mathf.Lerp(load,support*speed,1-Mathf.Exp(-Time.deltaTime*9));
            float transfer=passage ? Mathf.Abs(load)*settleStrength : Mathf.Sin(Mathf.PI*remainingStride/stepDuration)*settleStrength;
            var view=CinematicView.Current;
            if(walking && view && (view.Eye.transform.position-transform.position).sqrMagnitude<plantRange*plantRange &&
                resistance<.36f && !animator.IsInTransition(0))
                contact.Fit(motion,.082f,.19f,Time.deltaTime);
            else contact.Clear();
            // Shift the coat with its bound shoulder and chest, trailing the support leg.
            float drag=dragAngle*(resistance+.27f*speed);
            chest.rotation=Quaternion.AngleAxis(drag*.56f,transform.right)*chest.rotation;
            if(pose!=Reach)
            {
                Relax(leftArm,leftElbow,phase,load);
                Relax(rightArm,rightElbow,1-phase,-load);
            }
            float effort=pose==Idle ? .5f+.5f*Mathf.Sin(elapsed*1.37f) : transfer;
            float turn=turning ? Mathf.Clamp(Vector3.SignedAngle(transform.forward,facing*Vector3.forward,Vector3.up)/70,-1,1) : 0;
            float list=load*2.8f+leadingShoulder*(1.4f+transfer*4.5f+phase*1.8f);
            chest.rotation=Quaternion.AngleAxis(list,transform.forward)*chest.rotation;
            if(shoulder) shoulder.position+=transform.up*(.008f*effort-.012f*phase);
            if(head)
            {
                float look=0;
                if(view && !dawn)
                {
                    var delta=Vector3.ProjectOnPlane(view.Eye.transform.position-head.position,Vector3.up);
                    look=Mathf.Clamp(Vector3.SignedAngle(transform.forward,delta,Vector3.up),-36,36)*.38f;
                }
                head.rotation=Quaternion.AngleAxis(look+attentionDegrees*(turn+phase-.5f),transform.up)*head.rotation;
            }
        }

        void Relax(Transform arm,Transform elbow,float bias,float transfer)
        {
            if(!arm || !elbow) return;
            Vector3 down=Vector3.down+transform.forward*(.24f+.16f*transfer);
            var fall=Quaternion.FromToRotation(elbow.position-arm.position,down);
            float hang=(.12f+.42f*bias)*(1-.57f*resistance);
            arm.rotation=Quaternion.Slerp(Quaternion.identity,fall,hang)*arm.rotation;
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
            {
                facing = Quaternion.LookRotation(displacement);
                turning = true;
            }
            return displacement.magnitude;
        }

        private float PlaybackRate(float speed) => Mathf.Clamp(speed / referenceSpeed, .55f, 1.4f);

        private void ChangePose(int next)
        {
            if (pose == next) return;
            float offset=next==Idle ? phase*idleLength :
                next==Walk || next==Retreat ? phase*walkLength : 0;
            animator.CrossFadeInFixedTime(next,blendSeconds,0,offset);
            animator.speed=playing || dawn ? (next==Idle && !dawn ? cadence : 1) : 0;
            pose = next;
        }
    }
}
