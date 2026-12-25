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
        [SerializeField] Vector3 reach=new(-.47f,.16f,-10.07f);
        [SerializeField,Min(.2f)] float pace=1.44f, passageLimit=12, braceSeconds=1.05f;
        [SerializeField,Min(1)] float watchDistance=5.6f;
        [SerializeField,Min(0)] float gateFill=4.65f;
        [SerializeField] Vector3 fillOffset=new(-1.7f,2.6f,1.2f);
        Light spill;
        NavMeshAgent keeper;
        DrownedFigure threat;
        FirstPersonController witness;
        float brace;
        [SerializeField,Min(.1f)] float contactSeparation=1.06f;
        [SerializeField,Min(0)] float recoilRadius=8;
        [SerializeField,Range(0,22)] float shoulderDrive=13;
        Transform upper,forearm,palm,spine,hips;
        [SerializeField,Range(0,.14f)] float weightShift=.09f;
        [SerializeField,Range(0,.1f)] float kneeBend=.064f;
        [SerializeField,Range(0,25)] float deflection=14;
        float transfer;
        Transform opponentChest;
        [SerializeField,Range(.1f,.3f)] float coatDepth=.19f;
        [SerializeField,Range(.03f,.2f)] float palmReach=.125f;
        float handGap;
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
                facing=boot.rotation;
            }
            public void Hold(Vector3 forward,float amount)
            {
                CraneFootPlant.SolveLimb(thigh,shin,boot,Vector3.Lerp(boot.position,contact,amount),forward);
                boot.rotation=Quaternion.Slerp(boot.rotation,facing,amount);
            }
        }
        Animator body;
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
            foreach(var figure in FindObjectsByType<DrownedFigure>())
            {
                if(!figure.CanCoverGate)continue;
                float distance=(figure.transform.position-approach).sqrMagnitude;
                if(distance<best){best=distance;threat=figure;}
            }
            if(!threat || !threat.StartCover(approach))
            {
                threat=null;
                foreach(var other in FindObjectsByType<DrownedFigure>())
                    if(other.StartCover(approach)){threat=other;break;}
                if(!threat){Debug.LogWarning("Gate cover path unavailable");yield break;}
            }
            AwaitingExit=true;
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
                spill.color=new Color(.84f,.89f,1);
                spill.range=5.5f;
                spill.intensity=0;
                spill.shadows=LightShadows.None;
            }
            var forms=GetComponent<CraneForms>();
            if(forms)forms.RequestBoss(true,true);
            var binding=GetComponent<CraneAnimation>();
            float until=Time.time+passageLimit;
            keeper.isStopped=false;
            keeper.SetDestination(guard);
            threat.StartCover(reach);
            while(Time.time<until && threat && witness)
            {
                if(spill)spill.intensity=Mathf.MoveTowards(spill.intensity,gateFill,Time.deltaTime*gateFill);
                bool close=threat.TraceCover(pace,false);
                Look();
                if((keeper.transform.position-guard).sqrMagnitude<.25f)
                {
                    FaceThreat();
                    if(close && ((threat.transform.position-transform.position).sqrMagnitude<=contactSeparation*contactSeparation ||
                        (!keeper.pathPending && keeper.remainingDistance<=keeper.stoppingDistance+.035f)))break;
                }
                yield return null;
            }
            if(!threat || !witness){Release();yield break;}
            if(binding && binding.PresentedVisual)body=binding.PresentedVisual.GetComponentInChildren<Animator>();
            if(body && body.isHuman)
            {
                upper=body.GetBoneTransform(HumanBodyBones.RightUpperArm);
                forearm=body.GetBoneTransform(HumanBodyBones.RightLowerArm);
                palm=body.GetBoneTransform(HumanBodyBones.RightHand);
                spine=body.GetBoneTransform(HumanBodyBones.Chest);
                hips=body.GetBoneTransform(HumanBodyBones.Hips);
                boots[0].Capture(body,true);
                boots[1].Capture(body,false);
            }
            float separation=Vector3.Distance(threat.transform.position,transform.position);
            if(separation<1.65f)
            {
                keeper.isStopped=true;
                bool hit=false;
                var opposingRig=threat.GetComponentInChildren<Animator>();
                opponentChest=opposingRig && opposingRig.isHuman ? opposingRig.GetBoneTransform(HumanBodyBones.Chest) : null;
                handGap=float.PositiveInfinity;
                for(float t=0;t<1;t+=Time.deltaTime/braceSeconds)
                {
                    Look();FaceThreat();
                    brace=Mathf.SmoothStep(0,1,(t-.07f)/.34f)*(1-Mathf.SmoothStep(0,1,(t-.53f)/.47f));
                    transfer=Mathf.SmoothStep(0,1,(t-.4f)/.27f);
                    threat.TraceCover(0,!hit);
                    if(!hit && t>=.36f && t<=.63f && (handGap<=palmReach || (!palm && t>=.46f)))
                    {
                        hit=true;
#if UNITY_EDITOR
                        Debug.Log($"Gate deflection at {t:F2}, wrist to coat {handGap:F3} m");
#endif
                        threat.Repelled();
                        foreach(var other in FindObjectsByType<DrownedFigure>())
                            if(other!=threat && other.CanCoverGate && (other.transform.position-guard).sqrMagnitude<recoilRadius*recoilRadius)
                                other.Repelled();
                        GameEvents.RaiseAudioCue(new("crane.drag",transform.position,.82f));
                    }
                    yield return null;
                }
            }
            brace=0;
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

        void Look()
        {
            // On Continue the keeper can still be behind the witness. Hold on the approaching figure until he crosses the threshold.
            var offset=transform.position-guard;
            var keeperMark=guard+Vector3.ClampMagnitude(offset,1.25f);
            Vector3 to=Vector3.Lerp(keeperMark,threat.transform.position,.32f)-witness.transform.position;
            to.y=0;
            if(to.sqrMagnitude>.01f)witness.transform.rotation=Quaternion.RotateTowards(witness.transform.rotation,Quaternion.LookRotation(to),Time.deltaTime*115);
            witness.RestorePitch(Mathf.MoveTowards(witness.ViewPitch,6,Time.deltaTime*68));
        }
        void FaceThreat()
        {
            Vector3 to=threat.transform.position-transform.position;to.y=0;
            if(to.sqrMagnitude>.01f)transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),Time.deltaTime*210);
        }
        void LateUpdate()
        {
            if(!body || !body.isHuman || brace<=0 || !threat || Time.deltaTime<=0)return;
            if(!upper || !forearm || !palm)return;
            // Drive the shoulder into the block and deflect across the chest without lengthening either bone.
            if(hips)
            {
                hips.position+=brace*(transform.forward*weightShift*(1-transfer*.65f)-Vector3.up*kneeBend);
                foreach(var boot in boots)boot.Hold(transform.forward,brace);
            }
            if(spine)spine.rotation=Quaternion.AngleAxis(deflection*brace*(transfer-.6f),Vector3.up)*
                Quaternion.AngleAxis(shoulderDrive*brace,transform.right)*spine.rotation;
            Vector3 chestPoint=opponentChest ? opponentChest.position : threat.transform.position+Vector3.up*1.32f;
            Vector3 contact=chestPoint+(upper.position-chestPoint).normalized*coatDepth+
                transform.right*(transfer*weightShift);
            Vector3 to=contact-upper.position;
            float a=(forearm.position-upper.position).magnitude;
            float b=(palm.position-forearm.position).magnitude;
            if(a<.01f || b<.01f || to.sqrMagnitude<.001f)return;
            float d=Mathf.Clamp(to.magnitude,Mathf.Abs(a-b)+.005f,a+b-.01f);
            float x=(a*a+d*d-b*b)/(2*d);
            Vector3 pole=Vector3.ProjectOnPlane(transform.right-transform.up,to).normalized;
            Vector3 bend=to.normalized*x+pole*Mathf.Sqrt(Mathf.Max(0,a*a-x*x));
            upper.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(forearm.position-upper.position,bend),brace)*upper.rotation;
            forearm.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(palm.position-forearm.position,contact-forearm.position),brace)*forearm.rotation;
            handGap=Vector3.Distance(palm.position,contact);
        }
        void Release()
        {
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
