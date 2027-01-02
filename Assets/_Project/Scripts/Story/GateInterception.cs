using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    // The keeper and the figure keep their original scene roots throughout.
    [DefaultExecutionOrder(150)]
    internal sealed class GateInterception : MonoBehaviour
    {
        [SerializeField] Vector3 waiting=new(-2.85f,.16f,-10.1f);
        [SerializeField] Vector3 guard=new(.08f,.16f,-9.62f);
        [SerializeField] Vector3 approach=new(-5.6f,.16f,-11.7f);
        [SerializeField] Vector3 reach=new(-.635f,.16f,-9.73f);
        [SerializeField,Min(.2f)] float pace=1.44f, passageLimit=12, braceSeconds=1.05f;
        [SerializeField,Min(1)] float watchDistance=5.6f;
        [SerializeField,Min(0)] float gateFill=4.65f;
        [SerializeField] Vector3 fillOffset=new(-1.7f,2.6f,1.2f);
        Light spill;
        NavMeshAgent keeper;
        bool turningAtGate, priorRotation;
        float turnSpeed;
        DrownedFigure threat;
        FirstPersonController witness;
        float brace;
        [SerializeField,Min(.1f)] float contactSeparation=.845f;
        [SerializeField,Min(0)] float recoilRadius=8;
        [SerializeField,Range(0,22)] float shoulderDrive=13;
        Transform upper,forearm,palm,spine,hips;
        [SerializeField,Range(0,.14f)] float weightShift=.09f;
        [SerializeField,Range(0,.1f)] float kneeBend=.064f;
        [SerializeField,Range(0,25)] float deflection=14;
        float transfer;
        Transform opponentChest, lowerSpine, opponentNeck;
        [SerializeField,Range(.1f,.3f)] float coatDepth=.19f;
        [SerializeField,Range(.03f,.2f)] float palmReach=.078f;
        float handGap;
        Transform index, middle, little;
        Vector3 pad;
        // Resolve the right palm from the finger fan. Keep the elbow free to
        // bend and rotate the hand as a unit without re-posing the fingers.
        internal static Quaternion FacePalm(Transform wrist,Transform indexBase,Transform middleBase,
            Transform littleBase,Vector3 normal,Vector3 along,float weight)
        {
            if(!indexBase || !middleBase || !littleBase) return Quaternion.identity;
            var fingers=middleBase.position-wrist.position;
            var outwards=Vector3.Cross(littleBase.position-indexBase.position,fingers);
            if(outwards.sqrMagnitude<1e-10f || normal.sqrMagnitude<.0001f)return Quaternion.identity;
            var align=Quaternion.LookRotation(normal,along)*Quaternion.Inverse(Quaternion.LookRotation(outwards,fingers));
            return Quaternion.Slerp(Quaternion.identity,align,weight);
        }
        readonly Plant[] boots={new(),new()};

        sealed class Plant
        {
            Transform thigh, shin, boot;
            Vector3 contact;
            Quaternion facing;
            public void Capture(Animator rig,bool left)
            {
                thigh=rig.GetBoneTransform(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
                shin=rig.GetBoneTransform(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
                boot=rig.GetBoneTransform(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                contact=boot.position;
                if (Physics.Raycast(contact+Vector3.up*.16f,Vector3.down,out var floor,.48f,
                    CollisionLayers.PlayerClearanceMask,QueryTriggerInteraction.Ignore) && floor.normal.y>.7f)
                    contact.y+=Mathf.Clamp(floor.point.y+.09f-contact.y,-.075f,.035f);
                facing=boot.rotation;
            }
            public void Hold(Vector3 forward,float amount)
            {
                CraneFootPlant.SolveLimb(thigh,shin,boot,Vector3.Lerp(boot.position,contact,amount),forward);
                boot.rotation=Quaternion.Slerp(boot.rotation,facing,amount);
            }
        }
        Animator body;
        Animator guardedBody, guardedOpponent;
        AnimatorCullingMode bodyMode, opponentMode;

        void RestoreAnimation()
        {
            if(guardedBody)guardedBody.cullingMode=bodyMode;
            if(guardedOpponent)guardedOpponent.cullingMode=opponentMode;
            guardedBody=guardedOpponent=null;
        }
        internal static Transform Step {get;private set;}
        internal static bool AwaitingExit {get;private set;}
        internal static bool Defending {get;private set;}

        internal void Prepare()
        {
            keeper=GetComponent<NavMeshAgent>();
            if(!keeper || !keeper.isOnNavMesh)return;
            keeper.isStopped=false;
            keeper.stoppingDistance=.12f;
            keeper.SetDestination(waiting);
        }

        internal IEnumerator Cover(FirstPersonController player)
        {
            if(!player || !keeper || !keeper.isOnNavMesh)yield break;
            float best=float.MaxValue;
            var witnesses=FindObjectsByType<DrownedFigure>();
            foreach(var figure in witnesses)
            {
                if(!figure.CanCoverGate)continue;
                float distance=(figure.transform.position-approach).sqrMagnitude;
                if(distance<best){best=distance;threat=figure;}
            }
            if(!threat || !threat.StartCover(approach))
            {
                threat=null;
                foreach(var other in witnesses)
                    if(other.StartCover(approach)){threat=other;break;}
                if(!threat){Debug.LogWarning("Gate cover path unavailable");yield break;}
            }
            AwaitingExit=true;
            // The scene begins a step beyond the door, so the mark stands there and not on the door.
            if(!Step)Step=new GameObject("Tower step").transform;
            Step.position=guard;
            GameEvents.RaiseObjectiveChanged("Follow Crane to the tower entrance");
            while(player && keeper && threat)
            {
                threat.TraceCover(pace,false);
                var pos=player.transform.position;
                if(pos.y<1.15f && (pos-guard).sqrMagnitude<watchDistance*watchDistance &&
                    pos.z< -6.75f && !player.InteractionBlocked && player.MovementEnabled &&
                    (!player.Escape || !player.Escape.Active))break;
                yield return null;
            }
            if(!player || !keeper || !threat){Release();yield break;}
            witness=player;
            witness.LockControls(this,true);
            Defending=true;
            if(gateFill>0)
            {
                spill=new GameObject("Tower doorway spill").AddComponent<Light>();
                spill.transform.position=guard+fillOffset;
                spill.color=new Color(.86f,.93f,1);
                spill.range=5.85f;
                spill.intensity=0;
                spill.shadows=LightShadows.None;
            }
            var forms=GetComponent<CraneForms>();
            if(forms)forms.RequestBoss(true,true);
            float until=Time.time+passageLimit;
            keeper.isStopped=false;
            keeper.SetDestination(guard);
            threat.StartCover(reach);
            while(Time.time<until && threat && witness)
            {
                if(spill)spill.intensity=Mathf.MoveTowards(spill.intensity,gateFill,Time.deltaTime*gateFill);
                bool close=threat.TraceCover(pace,false);
                Look();
                if((keeper.transform.position-guard).sqrMagnitude<.46f)
                {
                    FaceThreat();
                    if(close && ((threat.transform.position-transform.position).sqrMagnitude<=contactSeparation*contactSeparation ||
                        (!keeper.pathPending && keeper.remainingDistance<=keeper.stoppingDistance+.035f)))break;
                }
                yield return null;
            }
            if(!threat || !witness){Release();yield break;}
            keeper.isStopped=true;
            keeper.velocity=Vector3.zero;
            // Let the locomotion blend settle before sampling the stance, including on Continue.
            for(float settle=0;settle<.15f && witness && threat;settle+=Time.deltaTime)
            {
                FaceThreat(); Look();
                yield return null;
            }
            if(!threat || !witness){Release();yield break;}
            // Capture both rigs after the blend. Chest-only targeting misses
            // a leaning attacker, especially when it arrives mid-stride.
            SetGuard(threat);
            float separation=Vector3.Distance(threat.transform.position,transform.position);
            if(separation<1.65f)
            {
                bool hit=false;
                for(float t=0;t<1;t+=Time.deltaTime/braceSeconds)
                {
                    if(!threat || !witness){Release();yield break;}
                    Look();FaceThreat();
                    brace=Mathf.SmoothStep(0,1,(t-.07f)/.34f)*(1-Mathf.SmoothStep(0,1,(t-.53f)/.47f));
                    transfer=hit ? Mathf.MoveTowards(transfer,1,Time.deltaTime/(transfer<.32f?.24f:.46f)) : 0;
                    // Keep the attacking arm extended until the measured palm contact.
                    threat.TraceCover(0,!hit);
#if UNITY_EDITOR
                    if (!hit && t>=.38f && t<.38f+Time.deltaTime/braceSeconds)
                        Debug.Log($"Gate reach {handGap:F3} at separation {separation:F3}");
#endif
                    if(!hit && t>=.36f && t<=.63f && opponentChest && handGap<=Mathf.Min(palmReach,.009f))
                    {
                        hit=true;
#if UNITY_EDITOR
                        Debug.Log($"Gate deflection at {t:F2}, pad to coat {handGap:F3} m");
#endif
                        threat.Repelled(byKeeper:true);
                        foreach(var other in witnesses)
                            if(other && other!=threat) other.WitnessBlock(threat.transform.position,recoilRadius);
                        GameEvents.RaiseAudioCue(new("movement.cloth",Vector3.Lerp(transform.position,threat.transform.position,.55f),.68f,.77f));
                    }
                    yield return null;
                }
            }
            brace=0;
            RestoreAnimation();
            threat.StartCover(approach);
            for(float t=0;t<3.6f;t+=Time.deltaTime)
            {
                if(spill)spill.intensity=gateFill*Mathf.SmoothStep(0,1,(3.6f-t)/.8f);
                Look();FaceThreat();
                threat.TraceCover(pace*Mathf.SmoothStep(.28f,1,t/.55f),false);
                yield return null;
            }
#if UNITY_EDITOR
            Debug.Log($"Gate cover separation={separation:F2} retreat={Vector3.Distance(transform.position,threat.transform.position):F2} keeper={transform.position} viewer={player.transform.position}");
#endif
            Release();
        }

        void PlantGuard(CraneAnimation binding)
        {
            if(binding && binding.PresentedVisual)body=binding.PresentedVisual.GetComponentInChildren<Animator>();
            if(body && body.isHuman)
            {
                upper=body.GetBoneTransform(HumanBodyBones.RightUpperArm);
                forearm=body.GetBoneTransform(HumanBodyBones.RightLowerArm);
                palm=body.GetBoneTransform(HumanBodyBones.RightHand);
                index=body.GetBoneTransform(HumanBodyBones.RightIndexProximal);
                middle=body.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                little=body.GetBoneTransform(HumanBodyBones.RightLittleProximal);
                spine=body.GetBoneTransform(HumanBodyBones.Chest);
                hips=body.GetBoneTransform(HumanBodyBones.Hips);
                boots[0].Capture(body,true);
                boots[1].Capture(body,false);
            }
        }

        // Finale uses the same boots, arm solver and measured coat surface as
        // the gate. It never acquires the witness or drives the player camera.
        internal void SetGuard(DrownedFigure attacker)
        {
            RestoreAnimation();
            threat=attacker;
            transfer=brace=0;
            handGap=float.PositiveInfinity;
            if(!threat) return;
            PlantGuard(GetComponent<CraneAnimation>());
            var rig=threat.GetComponentInChildren<Animator>();
            // Keep both skeletons advancing through the short contact window.
            // Otherwise additive shoulder and hip offsets can stack on a culled pose.
            if(body && rig)
            {
                guardedBody=body;
                guardedOpponent=rig;
                bodyMode=body.cullingMode;
                opponentMode=rig.cullingMode;
                body.cullingMode=rig.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            }
            opponentChest=rig && rig.isHuman ? rig.GetBoneTransform(HumanBodyBones.Chest) : null;
            opponentNeck=opponentChest ? rig.GetBoneTransform(HumanBodyBones.Neck) : null;
            lowerSpine=body && body.isHuman ? body.GetBoneTransform(HumanBodyBones.Spine) : null;
        }

        internal bool Block(float seconds,bool struck)
        {
            brace=Mathf.SmoothStep(0,1,(seconds-.09f)/.31f)*(1-Mathf.SmoothStep(0,1,(seconds-.68f)/.37f));
            // A quick drive at palm contact followed by a longer recovery.
            if(struck) transfer=Mathf.MoveTowards(transfer,1,Time.deltaTime/(transfer<.48f?.215f:.405f));
            return seconds>=.38f && seconds<.71f && handGap<=Mathf.Min(palmReach,.009f) && opponentChest;
        }

        void Look()
        {
            // On Continue the keeper can still be behind the witness. Hold on the approaching figure until he crosses the threshold.
            var offset=transform.position-guard;
            var keeperMark=guard+Vector3.ClampMagnitude(offset,1.25f);
            Vector3 to=Vector3.Lerp(keeperMark,threat.transform.position,Mathf.Lerp(.42f,.54f,brace))-witness.transform.position;
            to.y=0;
            if(to.sqrMagnitude>.01f)witness.transform.rotation=Quaternion.RotateTowards(witness.transform.rotation,Quaternion.LookRotation(to),Time.deltaTime*115);
            witness.RestorePitch(Mathf.MoveTowards(witness.ViewPitch,6,Time.deltaTime*68));
        }
        void FaceThreat()
        {
            Vector3 to=threat.transform.position-transform.position;to.y=0;
            if(to.sqrMagnitude<=.01f)return;
            // The agent owns translation. Hand off yaw only for the last planted turn.
            if(!turningAtGate && keeper)
            {
                priorRotation=keeper.updateRotation;
                keeper.updateRotation=false;
                turningAtGate=true;
                turnSpeed=0;
            }
            var desired=Quaternion.LookRotation(to);
            float error=Quaternion.Angle(transform.rotation,desired);
            turnSpeed=Mathf.MoveTowards(turnSpeed,Mathf.Min(230,Mathf.Sqrt(3000*error)),Time.deltaTime*1640);
            transform.rotation=Quaternion.RotateTowards(transform.rotation,desired,Time.deltaTime*turnSpeed);
        }
        void LateUpdate()
        {
            if(!body || !body.isHuman || brace<=0 || !threat || Time.deltaTime<=0)return;
            if(!upper || !forearm || !palm)return;
            // Drive the shoulder into the block and deflect across the chest without lengthening either bone.
            if(hips)
            {
                float pressure=Mathf.SmoothStep(0,1,transfer);
                // Receive the blow on bent knees, then drive off the rear boot.
                float absorb=Mathf.Sin(Mathf.PI*Mathf.Clamp01(transfer/.41f));
                float shove=Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.22f,1f,transfer));
                hips.position+=brace*(transform.forward*(weightShift*(1-pressure*.72f)-.029f*absorb+.048f*shove)
                    +transform.right*(.031f-.068f*pressure)-Vector3.up*kneeBend*(1+.36f*absorb-.22f*shove));
            }
            // Load the back hip before extending. Fade the coil before the
            // final palm solve and let the trailing shoulder catch up afterward.
            float coil=Mathf.Sin(Mathf.PI*Mathf.Clamp01(brace/.88f))*(1-transfer);
            float follow=Mathf.Sin(Mathf.PI*transfer)*brace;
            if(hips)
            {
                hips.rotation=Quaternion.AngleAxis(4*coil-3.5f*follow,Vector3.up)*hips.rotation;
                hips.position-=transform.forward*(.022f*coil);
            }
            if(spine)spine.rotation=Quaternion.AngleAxis(deflection*brace*(.6f-transfer)+7*coil-4*follow,Vector3.up)*
                Quaternion.AngleAxis(shoulderDrive*brace*(1-.32f*transfer),transform.right)*spine.rotation;
            Vector3 chestPoint=opponentChest ? opponentChest.position : threat.transform.position+Vector3.up*1.32f;
            // The attacker's lean varies with its stride at interception. Brace
            // against the nearest part of the upper coat, below the collar.
            // The collar lies inside the broad lower coat. Fit to the cloth
            // here so the shove cannot start at the outside of the old envelope.
            float collarDepth=coatDepth-.018f;
            if (opponentNeck && opponentChest && lowerSpine && hips)
            {
                var collar = opponentNeck.position - chestPoint;
                if (collar.sqrMagnitude > .001f)
                    chestPoint += collar * Mathf.Clamp(Vector3.Dot(upper.position-chestPoint,collar) / collar.sqrMagnitude,0,.62f);
                float extension = Vector3.Distance(upper.position,forearm.position) + Vector3.Distance(forearm.position,palm.position);
                Vector3 reachDirection = chestPoint-upper.position;
                float shortfall = Mathf.Max(0,reachDirection.magnitude-collarDepth-extension+.02f);
                float lean = brace * (1f-transfer);
                // Shift weight while both boots stay anchored. Rotate from the
                // lower spine instead of stretching the arm or faking a hit.
                hips.position += Vector3.ProjectOnPlane(reachDirection.normalized,Vector3.up)
                    * (Mathf.Min(.075f,shortfall*.45f)*lean);
                var axis=Vector3.Cross(upper.position-lowerSpine.position,reachDirection);
                if (axis.sqrMagnitude>.0001f)
                    lowerSpine.rotation=Quaternion.AngleAxis(Mathf.Min(16f,shortfall*92f)*lean,axis.normalized)*lowerSpine.rotation;
            }
            if (hips)
                foreach(var boot in boots)boot.Hold(transform.forward,Mathf.Clamp01(brace*1.65f));
            Vector3 inward=(chestPoint-upper.position).normalized;
            Vector3 surface=chestPoint-inward*collarDepth+transform.right*(transfer*weightShift);
            Vector3 along=Vector3.ProjectOnPlane(Vector3.up+transform.right*.22f,inward).normalized;
            // Aim the heel of the hand into the coat. Let the fingers rise up
            // the lapel, with a small bend remaining at maximum extension.
            float fan=middle ? Vector3.Distance(palm.position,middle.position) : 0;
            Vector3 offset=along*(fan*.62f)+inward*.019f;
            Vector3 contact=surface-offset;
            Vector3 to=contact-upper.position;
            float a=(forearm.position-upper.position).magnitude;
            float b=(palm.position-forearm.position).magnitude;
            if(a<.01f || b<.01f || to.sqrMagnitude<.001f)return;
            float d=Mathf.Clamp(to.magnitude,Mathf.Abs(a-b)+.005f,a+b-.01f);
            float x=(a*a+d*d-b*b)/(2*d);
            Vector3 pole=Vector3.ProjectOnPlane(transform.right-transform.up,to).normalized;
            Vector3 bend=to.normalized*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            Vector3 before=palm.position-forearm.position;
            upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(forearm.position-upper.position,bend),brace)*upper.rotation;
            forearm.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(palm.position-forearm.position,contact-forearm.position),brace)*forearm.rotation;
            palm.rotation=Quaternion.FromToRotation(before,palm.position-forearm.position)*palm.rotation;
            palm.rotation=FacePalm(palm,index,middle,little,inward,along,brace)*palm.rotation;
            pad=palm.position;
            if(middle && little && index)
            {
                Vector3 fanAxis=middle.position-palm.position;
                pad+=fanAxis*.62f + Vector3.Cross(little.position-index.position,fanAxis).normalized*.019f;
            }
            else pad+=inward*.019f;
            handGap=Vector3.Distance(pad,surface);
        }
        void Release()
        {
            RestoreAnimation();
            if(turningAtGate && keeper)keeper.updateRotation=priorRotation;
            turningAtGate=false;
            if(spill)Destroy(spill.gameObject);
            spill=null;
            if(witness)witness.UnlockControls(this);
            witness=null;
            if(threat)threat.EndCover();
            threat=null;
            AwaitingExit=Defending=false;
            brace=0;
        }
        void OnDisable()=>Release();
    }
}
