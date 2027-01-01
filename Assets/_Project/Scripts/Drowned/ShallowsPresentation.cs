using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed partial class ShallowsPresentation : MonoBehaviour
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
        [SerializeField, Range(0,15)] float dragAngle=8f;
        StrideGait gait;
        Transform leftArm,rightArm,leftElbow,rightElbow,leftBoot,rightBoot;
        Vector3 motion;
        float resistance,load;
        bool passage;
        internal string Voice => "." + build;
        private Mesh nearMesh;
        private Transform[] nearBones;
        private bool reachPending;
        private bool ready;
        private bool playing;
        private bool dawn;
        private bool fullDetail = true;
        float gazeYaw, waterDrag, balanceLean;
        [SerializeField,Range(0,.045f)] float supportShift=.023f;
        [SerializeField,Range(0,.15f)] float rollVariation=.085f;
        float strideScale=1;
        Transform pelvis;
        int build;
        MaterialPropertyBlock damp;
        Color cloth;
        readonly SphericalHarmonicsL2[] sky=new SphericalHarmonicsL2[1];
        int lastWet=-1;
        float wetness;
        void WetFinish(float depth)
        {
            int wet=Mathf.RoundToInt(Mathf.Clamp01(depth)*8);
            if(wet==lastWet)return;
            lastWet=wet;
            float baseGloss=build==1 ? .048f : build==2 ? -.052f : .008f;
            damp.SetFloat("_Smoothness",Mathf.Clamp(soakedSmoothness+baseGloss+.014f*wet+.04f*(phase-.5f),.25f,.54f));
            skin.SetPropertyBlock(damp);
        }
        void SetCoat(bool returning)
        {
            // Tint only reflected light. Back off the night finish once dawn breaks.
            var shade = returning ? Color.Lerp(cloth,Color.white,.76f) : cloth;
            // Soft, sky-facing fill on the exposed shore. Use the scene probe as
            // the baseline, keep the normal map, light attenuation and real shadows.
            if(returning) skin.lightProbeUsage=LightProbeUsage.BlendProbes;
            else
            {
                sky[0]=RenderSettings.ambientProbe;
                sky[0].AddDirectionalLight(new Vector3(-.36f,.84f,.48f).normalized,
                    new Color(.77f,.79f,.88f),.53f);
                sky[0].AddAmbientLight(new Color(.079f,.081f,.089f));
                skin.lightProbeUsage=LightProbeUsage.CustomProvided;
                damp.CopySHCoefficientArraysFrom(sky);
            }
            damp.SetColor("_BaseColor", shade);
            skin.SetPropertyBlock(damp);
        }
        [SerializeField,Range(0,.18f)] float limp=.105f;
        [SerializeField,Range(0,12)] float haulAngle=6;
        internal float StrideFactor
        {
            get
            {
                if (human) return 1;
                // Alternate load on a bad leg. Playback still follows actual displacement.
                float cycle = elapsed * cadence * (build==2 ? 3.9f : 5.1f) + phase * 6.28f;
                float wave = Mathf.Sin(cycle);
                // Short catch-up on the fisherman's good leg. Keep mean travel close
                // to the old rates and leave planted feet driven by measured travel.
                float catchUp = Mathf.Max(0, -wave) * Mathf.Max(0, Mathf.Sin(cycle*.47f));
                return build switch
                {
                    0 => 1 + limp * (.67f*wave - .19f*Mathf.Sin(2*cycle)),
                    1 => 1 + limp * (1.6f*catchUp - 1.45f*Mathf.Max(0,wave)),
                    _ => 1 - limp * (.53f + .19f*wave)
                };
            }
        }
        private float remainingStride, strideDuration=1f;
        private Vector3 visualRest;
        private Vector3 strideOffset;
        private float submergeLength = 1f;
        private int pose;

        internal bool FollowGround { get; set; }
        [SerializeField, Min(.2f)] float groundRate=1.9f;
        float ground;
        bool grounded;
        // The slide between two stations is straight. The beach and slab under it are not.
        void Conform()
        {
            var at=transform.position;
            float rest=transform.parent ? transform.parent.TransformVector(visualRest).y : 0;
            if (!DrownedFigure.Floor(new Vector3(at.x,grounded ? ground : at.y-rest,at.z),out float y,.55f)) return;
            ground=grounded ? Mathf.MoveTowards(ground,y,groundRate*Time.deltaTime) : y;
            grounded=true;
            at.y=ground+rest;
            transform.position=at;
        }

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
                build=number%5;
                string id=build switch {0=>"Deckhand",1=>"Fisherman",2=>"Merchant",3=>"Passenger",_=>"Undead"};
                // DrownedRuin sculpts these from the fitted bodies. Every figure keeps the whole face: the thinned
                // body tore at its texture seams, and fourteen of them are no load for a desktop card.
                var near=Resources.Load<Mesh>(id+"Ruin");
                var far=near;
                var material=Resources.Load<Material>(id+"Ruin");
                if(near && far && material && near.bindposeCount==skin.bones.Length && far.bindposeCount==near.bindposeCount)
                {
                    skin.sharedMesh=near;
                    distantBones=skin.bones;
                    distantMesh=far;
                    skin.sharedMaterial=material;
                }
            }
            BindStance(figureId);
            // Culled rigs write their pose after LateUpdate when they return to view, erasing the stance for a frame.
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            nearMesh = skin.sharedMesh;
            BindWalk();
            leftArm=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftElbow=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightElbow=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            leftBoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightBoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            nearBones = skin.bones;
            if(nearMesh.bindposeCount==distantMesh?.bindposeCount && ReferenceEquals(nearMesh,distantMesh)) distantBones=nearBones;
            visualRest = transform.localPosition;
            facing=transform.rotation;
            chest=animator.GetBoneTransform(HumanBodyBones.Chest);
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
            {
                if(clip.name=="Shallows_Submerge") submergeLength=clip.length;
                if(clip.name=="Horror Walk" || human && clip.name==mans.name) walkLength=clip.length;
                if(clip.name=="Horror Idle" || human && clip.name==rest.name) idleLength=clip.length;
            }
            uint hash = 2166136261;
            foreach (char c in figureId ?? string.Empty)
                hash = unchecked((hash ^ c) * 16777619);
            phase=(hash & 1023u)/1024f;
            cadence=1+cadenceSpread*(((hash>>10)&255u)/127.5f-1);
            elapsed=phase*4;
            damp=new MaterialPropertyBlock();
            skin.GetPropertyBlock(damp);
            lastWet=-1;
            wetness=.72f;
            WetFinish(wetness);
            cloth = build switch
            {
                1 => new Color(1.32f,1.41f,1.22f),
                2 => new Color(1.24f,1.20f,1.13f),
                3 => new Color(1.16f,1.19f,1.17f),
                _ => new Color(1.25f,1.32f,1.36f)
            };
            cloth = Color.Lerp(Color.white,cloth,.72f+.28f*phase);
            damp.SetVector(Brine,new Vector4(phase,phase<.46f ? .04f : .89f,Mathf.Lerp(14,32,cadence>1 ? phase : 1-phase),eyeShine));
            head=animator.GetBoneTransform(HumanBodyBones.Head);
            // The merchant's head was sculpted turned on its bone.
            if(head) faceAxis=Quaternion.Inverse(head.rotation)*(Quaternion.AngleAxis(build==2 ? 8 : 0,transform.up)*transform.forward);
            SetCoat(false);
            shoulder=animator.GetBoneTransform(phase>.5f ? HumanBodyBones.LeftShoulder : HumanBodyBones.RightShoulder);
            leadingShoulder=phase>.5f ? 1 : -1;
            // Every body was baked at the rig's 1.9 m.
            strideScale=(1f+(phase*2f-1f)*scaleVariation)*(build==2 ? .955f : build==3 ? .895f : 1f);
            transform.localScale*=strideScale;
            pelvis=animator.GetBoneTransform(HumanBodyBones.Hips);
            animator.keepAnimatorStateOnDisable = true;
            var culling = animator.cullingMode;
            animator.applyRootMotion=false; // TidalPassage or WadingRoute owns the root.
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
            settling=0;
            transform.localPosition=visualRest;
            remainingStride=0;
            gait.Clear();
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
            if(!playing || settling>0) return;
            if(SettleWalk()) return;
            playing=false;
            animator.speed=0;
        }

        internal void MovePassage(Vector3 heading,Vector3 velocity,float depth,bool sinking,bool atDoor)
        {
            if(!playing)
            {
                playing=true;
                animator.speed=pose==Idle ? cadence : 1;
            }
            settling=0;
            motion=velocity;
            slope=Mathf.Lerp(slope,velocity.normalized.y,1-Mathf.Exp(-6*Time.deltaTime));
            resistance=depth;
            wetness=Mathf.MoveTowards(wetness,Mathf.Clamp01(depth*1.6f),Time.deltaTime*(depth>wetness ? 1.75f : .036f));
            WetFinish(wetness);
            Face(heading);
            if(sinking)
            {
                if(pose!=Submerge) BeginSubmerge(2.1f);
                return;
            }
            if(atDoor)
            {
                pounding=true;
                if(human && velocity.sqrMagnitude>.02f)
                {
                    animator.SetFloat(GaitRate,ClipRate(velocity.magnitude,1));
                    ChangePose(Walk);
                    return;
                }
                ChangePose(Idle);
                return;
            }
            pounding=false;
            float speed=velocity.magnitude;
            // Drive the stepping clip while pivoting on the spot at a reversal.
            float pivot=turning && !human ? Mathf.InverseLerp(10,78,Quaternion.Angle(transform.rotation,facing)) : 0;
            float strideSpeed=Mathf.Max(speed,pivot*(.44f+.14f*phase));
            // Deep water shortens every stride, and the clip follows the ground the boots cover.
            animator.SetFloat(GaitRate,ClipRate(strideSpeed,1-(.11f+.045f*phase)*depth));
            ChangePose(strideSpeed<(human ? .03f : .08f) ? Idle : dawn ? Retreat : Walk);
        }

        internal void SetAuthorized(bool authorized)
        {
            if (!ready || dawn || playing == authorized) return;
            playing = authorized;
            animator.speed = playing ? (pose==Idle ? cadence : 1) : 0;
            if (playing && remainingStride <= 0f && pose!=Reach) FinishStep();
        }

        internal void Step(Vector3 displacement, bool retreat, bool atDoor=false)
        {
            if (!ready || dawn) return;
            pounding=false;
            reachPending=atDoor;
            // A pulse can reverse a logical step with the lamp on. Keep the visible
            // body at its last footprint until the authorization gate opens again.
            ReleaseGrasp();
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
            reachPending=pounding=grasping=false;
            dawn = true;
            SetCoat(true);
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
            settling=turnSpeed=0;
            reachPending=false;
            if (dawn) SetCoat(false);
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
                transform.rotation=Quaternion.RotateTowards(transform.rotation,facing,TurnRate(turnRate*(.81f+.38f*phase)*(1-.16f*resistance))*Time.deltaTime);
                turning=Quaternion.Angle(transform.rotation,facing)>.05f;
            }
            else turnSpeed=0;
            if (settling>0 && (settling-=Time.deltaTime)<=0)
            {
                playing=false;
                animator.speed=0;
                return;
            }
            if (dawn) { recoil+=Time.deltaTime; return; }
            if (pose==Reach && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).fullPathHash==Reach &&
                animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=1f)
                ChangePose(Idle);
            if (remainingStride <= 0f || grasping) return;
            ReleaseGrasp();
            var last=transform.position;
            if(turning && Quaternion.Angle(transform.rotation,facing)>55) return;
            remainingStride -= Time.deltaTime;
            float remaining=Mathf.Clamp01(remainingStride/strideDuration);
            float travel=Mathf.Lerp(remaining,Mathf.SmoothStep(0,1,remaining),settleStrength);
            transform.localPosition = visualRest + strideOffset * travel;
            if (FollowGround && remainingStride>0) Conform();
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

        bool caughtByKeeper;
        internal void Repelled(bool byKeeper=false)
        {
            if (dawn || !byKeeper && Time.time-litAt<recoilDuration) return;
            caughtByKeeper=byKeeper;
            litAt=Time.time;
        }

        float startledAt=float.NegativeInfinity;
        Vector3 clash;
        Quaternion neutralHead, followingHead;
        bool following;
        internal void WitnessBlock(Vector3 target)
        {
            clash=target;
            startledAt=Time.time+.065f+.27f*phase;
        }
        void LookToBlock()
        {
            if(following && head && Quaternion.Angle(head.localRotation,followingHead)<.01f) head.localRotation=neutralHead;
            following=false;
            float t=Time.time-startledAt;
            if(t<0 || t>2.4f || !ready || dawn || !head || !chest || !skin.isVisible ||
                (CinematicView.Current && CinematicView.Current.Reduced))return;
            float look=Mathf.SmoothStep(0,1,t/(.16f+.17f*phase))*(1-Mathf.SmoothStep(0,1,(t-.74f-phase*.58f)/1.07f));
            float recoil=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/(.46f+.31f*phase)));
            float yaw=Mathf.Clamp(Vector3.SignedAngle(transform.forward,Vector3.ProjectOnPlane(clash-head.position,Vector3.up),Vector3.up),-62,62);
            if(!recoiling)
            {
                unlitChest=chest.localRotation;
                chest.rotation=Quaternion.AngleAxis(yaw*.27f*look,Vector3.up)*
                    Quaternion.AngleAxis(-recoil*(5+5*phase),transform.right)*chest.rotation;
                lastLitPose=chest.localRotation;
                recoiling=true;
            }
            neutralHead=head.localRotation;
            head.rotation=Quaternion.AngleAxis(yaw*.68f*look,Vector3.up)*Quaternion.AngleAxis(7*recoil,transform.right)*head.rotation;
            followingHead=head.localRotation;
            following=true;
        }

        void ReleaseRecoil()
        {
            if (recoiling && chest && Quaternion.Angle(chest.localRotation,lastLitPose)<.01f)
                chest.localRotation=unlitChest;
            recoiling=false;
        }

        private void LateUpdate()
        {
            ReleaseStance();
            Present();
            HoldStance();
        }

        void Present()
        {
            ReleaseRecoil();
            LookToBlock();
            if (!recoiling && ready && !dawn && chest && skin.isVisible && Time.time-litAt<recoilDuration &&
                !(CinematicView.Current && CinematicView.Current.Reduced))
            {
                // Observed figures are paused. Apply the flinch relative to their frozen chest once.
                unlitChest=chest.localRotation;
                float t=(Time.time-litAt)/recoilDuration;
                float peak=(build==0?.135f:build==2?.24f:.18f)+.07f*phase;
                float response=Mathf.SmoothStep(0,1,t/peak)*(1-Mathf.SmoothStep(0,1,(t-peak)/(1-peak)));
                // Catch the falling weight a beat after the initial shoulder recoil.
                response*=1f+.14f*phase;
                if (caughtByKeeper)
                {
                    // Let the shoulders absorb the catch before the slower shove.
                    float push = Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.23f,.95f,t));
                    float catchStep=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.43f,1,t));
                    response = .92f*response+.59f*push-.17f*catchStep;
                    // Deflect away from the planted palm, then roll the raised
                    // shoulder back down as the attacker recovers its footing.
                    chest.rotation=Quaternion.AngleAxis((6.5f+2*phase)*push-3*catchStep,transform.forward)*chest.rotation;
                }
                response-=.16f*Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.58f,1,t));
                chest.rotation=Quaternion.AngleAxis(leadingShoulder*recoilDegrees*response,Vector3.up)*
                    Quaternion.AngleAxis(-recoilDegrees*1.87f*response,transform.right)*
                    Quaternion.AngleAxis(leadingShoulder*5*response,transform.forward)*chest.rotation;
                lastLitPose=chest.localRotation;
                recoiling=true;
            }
            // The observation gate stops translation and the Animator. Use the
            // same reversible local rotation as recoil, never accumulate offsets.
            if (ready && !playing && !dawn && !recoiling && chest && skin.isVisible &&
                pose!=Submerge && !(CinematicView.Current && CinematicView.Current.Reduced))
            {
                unlitChest=chest.localRotation;
                float heldBreath=Mathf.Sin(Time.time*(1.4f+.43f*phase)+6.28f*phase);
                float shift=Mathf.Sin(Time.time*(.74f+.3f*phase)+phase*11);
                chest.localRotation=unlitChest*Quaternion.Euler(1.3f*heldBreath,2.5f*shift,leadingShoulder*(.74f*heldBreath+1.6f*shift));
                lastLitPose=chest.localRotation;
                recoiling=true;
            }
            if (human && !playing && !dawn && Time.deltaTime>0) Plant();
            if (!ready || (!playing && !dawn) || !chest || !skin.isVisible ||
                pose==Submerge || Time.deltaTime<=0 || (CinematicView.Current && CinematicView.Current.Reduced))
            {
                if (human && ready && (playing || dawn) && pose!=Submerge && Time.deltaTime>0) Plant();
                return;
            }
            bool walking=pose==Walk || pose==Retreat;
            // The recorded walk already leans, rolls and swings its arms. Only a standing body needs the rest.
            float added=human ? 1-Mathf.SmoothStep(0,1,walkBlend) : 1;
            // An interrupted step freezes this pose. At dawn they release the listening tilt.
            if(head)
            {
                float cycle=Mathf.Repeat(elapsed+phase*9,4.8f+phase*3);
                float listen=Mathf.SmoothStep(0,1,cycle/.17f)*(1-Mathf.SmoothStep(0,1,(cycle-.52f)/.88f));
                float release=dawn ? 1-Mathf.SmoothStep(0,1,recoil) : 1;
                release*=.2f+.8f*added;
                float tilt=leadingShoulder*release*(neckList*(.43f+phase*.57f)-listen*listeningAngle);
                head.rotation=Quaternion.AngleAxis(tilt,transform.forward)*
                    Quaternion.AngleAxis(-listen*release*listeningAngle,transform.right)*head.rotation;
            }
            // Drive coat and arm opposition from the animated feet, including the distant mesh.
            float separation=walking && leftBoot && rightBoot
                ? Mathf.Clamp(Vector3.Dot(leftBoot.position-rightBoot.position,transform.forward)*2.7f,-1,1) : 0;
            float gaitRoll=build==1 ? -7+3.8f*separation : build==2 ? 4*Mathf.Max(0,-separation) : 1.5f*separation;
            if (turning) gaitRoll-=Mathf.Clamp(Vector3.SignedAngle(transform.forward,facing*Vector3.forward,Vector3.up)*.055f,-4,4);
            float lean=build==0 ? 9+1.7f*separation : build==2 ? 4+2.5f*Mathf.Abs(separation) : 0;
            // Ease the torso into a stride and let the load settle after braking.
            float pace=walking?Mathf.Clamp01(motion.magnitude/referenceSpeed):0;
            balanceLean=Mathf.Lerp(balanceLean,pace,1-Mathf.Exp(-Time.deltaTime*(build==2?3.6f:7f)));
            lean=lean*(.34f+.66f*balanceLean)+(pace-balanceLean)*5;
            gaitRoll+=leadingShoulder*(.65f+1.4f*(1-pace))*Mathf.Sin(elapsed*(1.51f+phase));
            if(dawn)
            {
                // Resist the next step as the water rises. Distant and near rigs
                // share the same silhouette and the planted feet keep their solve.
                lean += balanceLean*(Mathf.Clamp(slope,-.35f,.35f)*9f + resistance*(3f+phase*3f));
                float chestLoad=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.51f,.94f,resistance));
                gaitRoll += separation*resistance*2.3f;
                gaitRoll *= 1-.52f*chestLoad;
                lean-=chestLoad*(3f+phase*1.7f);
                if(head)
                {
                    float glance=Mathf.Sin(elapsed*(.62f+.21f*phase)+phase*6.283f);
                    head.rotation=Quaternion.AngleAxis(glance*5.5f*balanceLean,Vector3.up)*
                        Quaternion.AngleAxis(-6f*chestLoad,transform.right)*head.rotation;
                }
            }
            // Let the trailing boot release the loaded shoulder before the next plant.
            float effortSide=separation*leadingShoulder;
            float burden=build==0 ? 1.9f*Mathf.Abs(separation) :
                build==1 ? 2.4f*Mathf.Max(0,effortSide) : .7f*separation;
            lean+=burden*balanceLean*(1-.56f*resistance);
            float counterTurn=separation*balanceLean*((build==2?5.1f:3.1f)+phase*2f)*(1-.38f*resistance);
            counterTurn*=added; gaitRoll*=added; lean*=added;
            chest.rotation=Quaternion.AngleAxis(counterTurn,transform.up)*Quaternion.AngleAxis(gaitRoll,transform.forward)*Quaternion.AngleAxis(lean,transform.right)*chest.rotation;
            // Preserve the asymmetrical coat silhouette across the four-slot IK boundary.
            if(!fullDetail)
            {
                if(pose!=Reach)
                {
                    float sway=-separation*.75f;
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
            drag*=added;
            chest.rotation=Quaternion.AngleAxis(drag*.56f,transform.right)*chest.rotation;
            if(pose!=Reach)
            {
                float swing=separation*.75f*(1-.57f*waterDrag);
                Relax(leftArm,leftElbow,phase,load*.25f-swing);
                Relax(rightArm,rightElbow,1-phase,-load*.25f+swing);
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
            list*=added;
            chest.rotation=Quaternion.AngleAxis(list,transform.forward)*chest.rotation;
            if(walking && waterDrag>.01f && leftBoot && rightBoot)
            {
                // Raise only the free knee, tapering off before either foot plants.
                var knee=(support>0 ? rightBoot : leftBoot).parent;
                if(knee && knee.parent && knee.parent!=transform && knee.parent.IsChildOf(transform))
                    knee.parent.rotation=Quaternion.AngleAxis(-wadeLift*waterDrag*Mathf.Abs(support)*speed,transform.right)*knee.parent.rotation;
            }
            if(walking && pelvis && fullDetail && !human)
            {
                float shift=supportShift*load*(1+rollVariation*leadingShoulder)*(1-.25f*waterDrag);
                pelvis.position-=transform.right*shift+Vector3.up*(Mathf.Abs(shift)*.42f);
            }
            if(human) Plant();
            else if(walking && resistance<.9f) gait.Walk(motion,Cycle,Gait,.082f*strideScale,Time.deltaTime);
            else gait.Rest(.082f*strideScale,Time.deltaTime);
            if(shoulder) shoulder.position+=transform.up*(.01f*effort-.014f*phase+.007f*heave+.006f*load);
            if(head)
            {
                float look=0;
                if(view && !dawn)
                {
                    var delta=Vector3.ProjectOnPlane(CourtyardIntervention.Decoy(view.Eye.transform.position)-head.position,Vector3.up);
                    look=Mathf.Clamp(Vector3.SignedAngle(transform.forward,delta,Vector3.up),-40,40)*(.39f+.14f*phase);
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
            float clip=human ? 1-Mathf.SmoothStep(0,1,walkBlend) : 1;
            if(clip<=0) return;
            float stroke=Mathf.Sin(elapsed*((build==1?1.42f:build==2?1.58f:1.83f)+bias*.36f)+bias*5.1f);
            bool left=arm==leftArm;
            float guard=build switch {1 when left=>.45f,2 when !left=>.31f,_=>0};
            float spread=(build==0?.29f:build==1?.20f:.155f)+.23f*resistance;
            Vector3 down=Vector3.down+transform.forward*(.17f+guard+.35f*transfer+.13f*stroke+.18f*waterDrag)
                +transform.right*((left?-1:1)*spread+.04f*stroke);
            var fall=Quaternion.FromToRotation(elbow.position-arm.position,down);
            float hang=Mathf.Clamp01(armWeight+.2f*bias+.08f*transfer)*(1-.19f*resistance);
            arm.rotation=Quaternion.Slerp(Quaternion.identity,fall,hang*clip)*arm.rotation;
        }

        private void FinishStep()
        {
            remainingStride=0;
            grounded=false;
            transform.localPosition=visualRest;
            pounding=reachPending;
            reachPending=false;
            ChangePose(Idle);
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

        private float PlaybackRate(float speed) => ClipRate(speed,1);

        private void ChangePose(int next)
        {
            if (pose == next) return;
            float offset=next==Idle ? phase*idleLength :
                next==Walk || next==Retreat ? (human ? FirstStep : phase)*walkLength : 0;
            animator.CrossFadeInFixedTime(next,human ? .34f : blendSeconds,0,offset);
            animator.speed=playing || dawn ? (next==Idle && !dawn ? cadence : 1) : 0;
            pose = next;
        }
    }
}
