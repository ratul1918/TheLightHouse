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
        [SerializeField, Range(0, 4)] float swellDegrees = 1.7f;
        float phase,cadence,elapsed,walkLength,idleLength;
        [SerializeField, Range(0,1)] float soakedSmoothness=.41f;
        [SerializeField, Min(1)] float plantRange=15;
        [SerializeField, Range(0,15)] float dragAngle=8f;
        CraneFootPlant contact;
        Transform leftArm,rightArm,leftElbow,rightElbow,leftBoot,rightBoot;
        Vector3 motion;
        float resistance,load;
        bool passage,reached;
        float nextReach;
        [SerializeField,Min(1)] float breachInterval=3.8f;
        private Mesh nearMesh;
        private Transform[] nearBones;
        private bool reachPending;
        private bool ready;
        private bool playing;
        private bool dawn;
        private bool fullDetail = true;
        float gazeYaw, waterDrag;
        [SerializeField,Range(0,.045f)] float supportShift=.023f;
        [SerializeField,Range(0,.15f)] float rollVariation=.085f;
        float strideScale=1;
        Transform pelvis;
        int build;
        [SerializeField,Range(0,.18f)] float limp=.105f;
        [SerializeField,Range(0,12)] float haulAngle=6;
        internal float StrideFactor
        {
            get
            {
                // Alternate load on a bad leg. Playback still follows actual displacement.
                float wave=Mathf.Sin(elapsed*(build==2 ? 4.4f : 5.1f)+phase*6.28f);
                return build switch
                {
                    0=>1+limp*.48f*wave,
                    1=>1-limp*Mathf.Max(0,wave),
                    _=>1-limp*.7f*Mathf.Abs(wave)
                };
            }
        }
        private float remainingStride, strideDuration=1f;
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

            int sep=figureId?.LastIndexOf('-')??-1;
            if(sep>=0 && int.TryParse(figureId.Substring(sep+1),out int number))
            {
                build=number%3;
                string id=build switch {0=>"Deckhand",1=>"Fisherman",_=>"Merchant"};
                var near=Resources.Load<Mesh>(id);
                var far=Resources.Load<Mesh>(id+"Far");
                var material=Resources.Load<Material>(id);
                if(near && far && material && near.bindposeCount==skin.bones.Length)
                {
                    skin.sharedMesh=near;
                    distantBones=skin.bones;
                    distantMesh=far;
                    skin.sharedMaterial=material;
                }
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
            if(nearMesh.bindposeCount==distantMesh?.bindposeCount && nearMesh.name is "Deckhand" or "Fisherman" or "Merchant") distantBones=nearBones;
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
            damp.SetVector(Brine,new Vector4(phase,phase<.46f ? .04f : .89f,Mathf.Lerp(14,32,cadence>1 ? phase : 1-phase),eyeShine));
            head=animator.GetBoneTransform(HumanBodyBones.Head);
            skin.SetPropertyBlock(damp);
            shoulder=animator.GetBoneTransform(phase>.5f ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
            leadingShoulder=phase>.5f ? 1 : -1;
            strideScale=1f+(phase*2f-1f)*scaleVariation;
            transform.localScale*=strideScale;
            pelvis=animator.GetBoneTransform(HumanBodyBones.Hips);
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

        [SerializeField,Range(0,45)] float dawnRecoil=17;
        [SerializeField,Range(0,35)] float wadeLift=14;
        float recoil, slope;
        internal float Alignment(Vector3 heading)
        {
            heading.y=0;
            if(!ready || heading.sqrMagnitude<.00001f) return 1;
            return Mathf.InverseLerp(.45f,.96f,Vector3.Dot(transform.forward,heading.normalized));
        }

        int supportSide;
        internal bool Footfall(out Vector3 point)
        {
            point=transform.position;
            if(!playing || !skin.isVisible || !leftBoot || !rightBoot ||
               (pose!=Walk && pose!=Retreat) || animator.IsInTransition(0)) return false;
            float lift=rightBoot.position.y-leftBoot.position.y;
            if(Mathf.Abs(lift)<.025f) return false;
            int side=lift>0 ? 1 : -1;
            if(side==supportSide) return false;
            supportSide=side;
            point=(side>0 ? leftBoot : rightBoot).position;
            return true;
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
            slope=Mathf.Lerp(slope,velocity.normalized.y,1-Mathf.Exp(-6*Time.deltaTime));
            resistance=depth;
            Face(heading);
            if(sinking)
            {
                if(pose!=Submerge) BeginSubmerge(2.1f);
                return;
            }
            if(atDoor)
            {
                if((!reached || (Time.time>=nextReach && pose!=Reach)) && animator.HasState(0,Reach))
                {
                    ChangePose(Reach);
                    nextReach=Time.time+breachInterval*(.86f+.37f*phase);
                }
                reached=true;
                return;
            }
            reached=false;
            float speed=velocity.magnitude;
            animator.SetFloat(GaitRate,Mathf.Clamp(speed/(referenceSpeed*strideScale),.08f,2.35f));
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
            // A pulse can reverse a logical step with the lamp on. Keep the visible
            // body at its last footprint until the authorization gate opens again.
            Vector3 movement = transform.parent ? transform.parent.InverseTransformVector(displacement) : displacement;
            strideOffset = transform.localPosition - visualRest - movement;
            transform.localPosition = visualRest + strideOffset;
            var travel=transform.parent ? transform.parent.TransformVector(-strideOffset) : -strideOffset;
            float distance=Face(travel);
            if(distance<=Mathf.Epsilon) { FinishStep(); return; }
            strideDuration=Mathf.Max(stepDuration,distance/(referenceSpeed*1.4f));
            animator.SetFloat(GaitRate, PlaybackRate(distance / strideDuration));
            remainingStride = strideDuration;
            ChangePose(retreat ? Retreat : Walk);
        }

        internal void BeginDawnRetreat(Vector3 displacement, float duration)
        {
            if (!ready) return;
            SettleStride();
            reachPending=false;
            dawn = true;
            recoil=0;
            motion=Vector3.zero;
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
            if (!ReferenceEquals(nearBones,distantBones)) skin.bones = value ? nearBones : distantBones;
            skin.quality = value ? SkinQuality.Bone4 : SkinQuality.Bone2;
            skin.shadowCastingMode = value ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private void OnDisable()
        {
            if (!ready) return;
            ReleaseRecoil();
            litAt=float.NegativeInfinity;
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
                transform.rotation=Quaternion.RotateTowards(transform.rotation,facing,turnRate*(.83f+.34f*phase)*Time.deltaTime);
                turning=Quaternion.Angle(transform.rotation,facing)>.05f;
            }
            if (dawn) { recoil+=Time.deltaTime; return; }
            if (pose==Reach && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Reach &&
                animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f)
                ChangePose(Idle);
            if (remainingStride <= 0f) return;
            var last=transform.position;
            if(turning && Quaternion.Angle(transform.rotation,facing)>55) return;
            remainingStride -= Time.deltaTime;
            float remaining=Mathf.Clamp01(remainingStride/strideDuration);
            float travel=Mathf.Lerp(remaining,Mathf.SmoothStep(0,1,remaining),settleStrength);
            transform.localPosition = visualRest + strideOffset * travel;
            motion=(transform.position-last)/Time.deltaTime;
            if (remainingStride <= 0f) FinishStep();
        }

        [SerializeField,Range(0,1)] float eyeShine=.61f;
        [SerializeField,Range(0,26)] float neckList=15;
        [SerializeField,Range(0,25)] float listeningAngle=13;
        static readonly int Brine=Shader.PropertyToID("_Brine");

        [SerializeField, Min(.1f)] float recoilDuration=.62f;
        [SerializeField, Range(0,20)] float recoilDegrees=8;
        float litAt=float.NegativeInfinity;
        Quaternion unlitChest, lastLitPose;
        bool recoiling;

        internal void Repelled()
        {
            if (!dawn && Time.time-litAt>=recoilDuration) litAt=Time.time;
        }

        void ReleaseRecoil()
        {
            if (recoiling && chest && Quaternion.Angle(chest.localRotation,lastLitPose)<.01f)
                chest.localRotation=unlitChest;
            recoiling=false;
        }

        private void LateUpdate()
        {
            ReleaseRecoil();
            if (ready && !dawn && chest && skin.isVisible && Time.time-litAt<recoilDuration &&
                !(CinematicView.Current && CinematicView.Current.Reduced))
            {
                // Observed figures are paused. Apply the flinch relative to their frozen chest once.
                unlitChest=chest.localRotation;
                float t=(Time.time-litAt)/recoilDuration;
                float peak=.16f+.10f*phase;
                float response=Mathf.SmoothStep(0,1,t/peak)*(1-Mathf.SmoothStep(0,1,(t-peak)/(1-peak)));
                response-=.14f*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.63f,1,t));
                chest.rotation=Quaternion.AngleAxis(leadingShoulder*recoilDegrees*response,Vector3.up)*
                    Quaternion.AngleAxis(-recoilDegrees*1.45f*response,transform.right)*chest.rotation;
                lastLitPose=chest.localRotation;
                recoiling=true;
            }
            if (!ready || (!playing && !dawn) || !chest || !skin.isVisible ||
                pose==Submerge || Time.deltaTime<=0 || (CinematicView.Current && CinematicView.Current.Reduced)) return;
            bool walking=pose==Walk || pose==Retreat;
            // An interrupted step freezes this pose. At dawn they release the listening tilt.
            if(head)
            {
                float cycle=Mathf.Repeat(elapsed+phase*9,4.8f+phase*3);
                float listen=Mathf.SmoothStep(0,1,cycle/.17f)*(1-Mathf.SmoothStep(0,1,(cycle-.52f)/.88f));
                float release=dawn ? 1-Mathf.SmoothStep(0,1,recoil) : 1;
                float tilt=leadingShoulder*release*(neckList*(.43f+phase*.57f)-listen*listeningAngle);
                head.rotation=Quaternion.AngleAxis(tilt,transform.forward)*
                    Quaternion.AngleAxis(-listen*release*listeningAngle,transform.right)*head.rotation;
            }
            // Preserve the asymmetrical coat silhouette across the four-slot IK boundary.
            if(!fullDetail)
            {
                if(pose!=Reach)
                {
                    float sway=walking ? Mathf.Sin(elapsed*3+phase)*.42f : 0;
                    Relax(leftArm,leftElbow,phase,sway);
                    Relax(rightArm,rightElbow,1-phase,-sway);
                }
                return;
            }
            float speed=walking ? Mathf.Clamp01(motion.magnitude/referenceSpeed) : 0;
            float support=leftBoot && rightBoot ? Mathf.Clamp((rightBoot.position.y-leftBoot.position.y)*7,-1,1) : 0;
            load=Mathf.Lerp(load,support*speed,1-Mathf.Exp(-Time.deltaTime*9));
            float transfer=passage ? Mathf.Abs(load)*settleStrength : Mathf.Sin(Mathf.PI*remainingStride/strideDuration)*settleStrength;
            var view=CinematicView.Current;
            // Shift the coat with its bound shoulder and chest, trailing the support leg.
            waterDrag = Mathf.Lerp(waterDrag,resistance,1-Mathf.Exp(-Time.deltaTime*(4+phase*3)));
            float flinch=dawn ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(recoil/(.72f+phase*.48f))) : 0;
            float drag=(build==1 ? haulAngle : build==2 ? haulAngle*.45f : 0)*(1-.4f*waterDrag)+slope*speed*12 - flinch*dawnRecoil + dragAngle*(waterDrag+.27f*speed)*(1+.17f*(phase-.5f));
            chest.rotation=Quaternion.AngleAxis(drag*.56f,transform.right)*chest.rotation;
            if(pose!=Reach)
            {
                Relax(leftArm,leftElbow,phase,load);
                Relax(rightArm,rightElbow,1-phase,-load);
            }
            float breath=elapsed*(1.18f+.32f*phase)+phase*6.283f;
            float effort=pose==Idle ? .5f+.4f*Mathf.Sin(breath)+.1f*Mathf.Sin(2*breath+phase) : transfer;
            float turn=turning ? Mathf.Clamp(Vector3.SignedAngle(transform.forward,facing*Vector3.forward,Vector3.up)/70,-1,1) : 0;
            float heave = Mathf.Sin(elapsed * (1.08f + .36f*phase) + phase * 6.283f);
            float list = heave*swellDegrees*.32f + load*1.4f+leadingShoulder*(.75f+transfer*1.4f+phase*.8f);
            // Correct excess clip roll around the hips without removing weight transfer.
            if(walking && leftArm && rightArm)
            {
                var shoulders=transform.InverseTransformDirection(rightArm.position-leftArm.position);
                float roll=Mathf.Atan2(shoulders.y,Mathf.Max(.05f,Mathf.Abs(shoulders.x)))*Mathf.Rad2Deg;
                list-=Mathf.Clamp(roll-Mathf.Clamp(roll,-5,5),-16,16)*.8f;
            }
            chest.rotation=Quaternion.AngleAxis(list,transform.forward)*chest.rotation;
            if(walking && waterDrag>.01f && leftBoot && rightBoot)
            {
                // Raise only the free knee, tapering off before either foot plants.
                var knee=(support>0 ? rightBoot : leftBoot).parent;
                if(knee && knee.parent && knee.parent!=transform && knee.parent.IsChildOf(transform))
                    knee.parent.rotation=Quaternion.AngleAxis(-wadeLift*waterDrag*Mathf.Abs(support)*speed,transform.right)*knee.parent.rotation;
            }
            if(walking && pelvis && fullDetail)
            {
                float shift=supportShift*load*(1+rollVariation*leadingShoulder)*(1-.35f*waterDrag);
                pelvis.position-=transform.right*shift+Vector3.up*(Mathf.Abs(shift)*.42f);
            }
            // Solve the support boot against the final wading pose, after the thigh lift.
            if(walking && view && (view.Eye.transform.position-transform.position).sqrMagnitude<plantRange*plantRange &&
                fullDetail && resistance<.76f && !animator.IsInTransition(0))
                contact.Fit(motion,.082f*strideScale,.19f*strideScale,Time.deltaTime);
            else contact.Release(.19f, Time.deltaTime);
            if(shoulder) shoulder.position+=transform.up*(.008f*effort-.012f*phase+.005f*heave);
            if(head)
            {
                float look=0;
                if(view && !dawn)
                {
                    var delta=Vector3.ProjectOnPlane(view.Eye.transform.position-head.position,Vector3.up);
                    look=Mathf.Clamp(Vector3.SignedAngle(transform.forward,delta,Vector3.up),-36,36)*.38f;
                }
                gazeYaw=Mathf.Lerp(gazeYaw,look+attentionDegrees*(turn+phase-.5f),
                    1-Mathf.Exp(-Time.deltaTime*(2.8f+phase*3.7f)));
                head.rotation=Quaternion.AngleAxis(flinch*dawnRecoil*1.35f,transform.right)*
                    Quaternion.AngleAxis(gazeYaw,transform.up)*head.rotation;
            }
        }

        [SerializeField,Range(0,.65f)] float armWeight=.53f;
        void Relax(Transform arm,Transform elbow,float bias,float transfer)
        {
            if(!arm || !elbow) return;
            float stroke=Mathf.Sin(elapsed*(1.7f+bias*.36f)+bias*5.1f);
            bool left=arm==leftArm;
            float guard=build switch {1 when left=>.36f,2 when !left=>.23f,_=>0};
            float spread=build==0?.17f:.1f;
            Vector3 down=Vector3.down+transform.forward*(.17f+guard+.35f*transfer+.13f*stroke+.18f*waterDrag)
                +transform.right*((left?-1:1)*spread+.04f*stroke);
            var fall=Quaternion.FromToRotation(elbow.position-arm.position,down);
            float hang=Mathf.Clamp01(armWeight+.38f*bias+.08f*transfer)*(1-.19f*resistance);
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
