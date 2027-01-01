using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    public sealed partial class StalkerAI
    {
        [Header("Encounter")]
        [SerializeField] Vector3 damageByWeight=new(55,55,100);
        [SerializeField] Vector3 anticipation=new(.56f,.76f,1.05f);
        [SerializeField] Vector3 recovery=new(1.35f,1.7f,2.25f);
        [SerializeField,Min(.1f)] float armReach=1.38f, threatDistance=5.8f;
        [SerializeField,Range(10,85)] float strikeCone=44;
        [SerializeField,Min(.02f)] float perceptionInterval=.115f;
        [SerializeField,Min(.1f)] float forgetAfter=3.2f, deviceWarning=2.35f;
        [SerializeField,Min(.1f)] float maxFloorGap=1.42f, doorAttenuation=.45f;
        [SerializeField,Min(0)] int routeSeed=29;
        [SerializeField] Vector2 observationSeconds=new(.35f,1.1f);
        [SerializeField,Min(1)] float turnRate=215;
        [SerializeField, Range(.25f,.75f)] float strikeWidth=.54f;
        enum Strike { Ready, Windup, Release }
        Strike strike;
        Vector3 committedAim;
        internal Vector3 StrikeTarget => committedAim;
        internal bool InspectingDoor(HidingSpot spot) => Inspects(spot) && inspectAt > 0;
        internal bool SawEntry(HidingSpot spot) => Inspects(spot) && witnessed;
        readonly RaycastHit[] sightHits=new RaycastHit[16];
        System.Random route;
        FirstPersonController walker;
        float nextSense,lastSeen=-100,attackTime,waitUntil,deviceAt=-1,inspectAt,stuckSince;
        Vector3 lastProgress;
        int weight,chain;
        [SerializeField, Min(.1f)] float repeatLeadRadius=1.8f, exitRecovery=1.8f, standOff=1.16f;
        float noStrikeUntil, approachStop;
        bool witnessed, counterWindow;
        internal bool Attacking=>strike==Strike.Windup;
        internal float ReachWeight=>strike switch
        {
            Strike.Windup=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(.53f,.97f,attackTime/anticipation[weight])),
            Strike.Release=>1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.065f,recovery[weight]*.71f,attackTime)),
            _=>0
        };
        bool Protected=>!player || player.IsCaught || player.IsRecoveringFromCheckpoint || player.Suspended ||
            postRevealMode || stormComplete || currentState==StalkerState.Retreat;
        [SerializeField,Range(.02f,.16f)] float strikeClearance=.075f;
        bool Clear(Vector3 target,bool contact=false)
        {
            Vector3 eye=transform.position+Vector3.up*1.52f;
            if(contact)
            {
                // Both the centre line and the striking shoulder must clear
                // the jamb, including the final frame of a committed swing.
                var shoulder=transform.position+Vector3.up*1.35f+transform.right*.17f;
                if(!ClearSegment(shoulder,target,true))return false;
            }
            return ClearSegment(eye,target,contact);
        }
        bool ClearSegment(Vector3 eye,Vector3 target,bool contact)
        {
            Vector3 delta=target-eye;
            int mask=CollisionLayers.PlayerClearanceMask|LayerMask.GetMask("Props");
            int count=contact
                ? Physics.SphereCastNonAlloc(eye,strikeClearance,delta.normalized,sightHits,delta.magnitude,mask,QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(eye,delta.normalized,sightHits,delta.magnitude,mask,QueryTriggerInteraction.Ignore);
            if(count==sightHits.Length)return false;
            for(int i=0;i<count;i++)
            {
                var node=sightHits[i].transform;
                if(node && !node.IsChildOf(transform) && (!player || !node.IsChildOf(player.transform)))return false;
            }
            return true;
        }
        bool Visible(bool impact)
        {
            if(Protected || playerHidden || player.IsHidden)return false;
            return CanSeePoint(player.transform.position,impact);
        }
        bool CanSeePoint(Vector3 point,bool impact)
        {
            var delta=point-transform.position;
            float distance=delta.magnitude;
            if(Mathf.Abs(delta.y)>(impact?.83f:maxFloorGap))return false;
            float range=isPlayerTorchOn?torchLightDetectionRange:Mathf.Max(darkSightRange,
                threatDistance*(walker && walker.IsCrouching?.46f:1f));
            if(distance>(impact?armReach:range))return false;
            delta.y=0;
            if(Vector3.Angle(transform.forward,delta)>(impact?strikeCone:visionFovAngle*.5f))return false;
            var chest=point+Vector3.up*(walker && walker.IsCrouching?.78f:1.18f);
            return Clear(chest) && (!impact || Clear(chest,true));
        }
        Vector3 ChestTarget => player.transform.position + Vector3.up * (walker && walker.IsCrouching ? .78f : 1.18f);
        void FaceTarget()
        {
            var delta=player.transform.position-transform.position;
            delta.y=0;
            if(delta.sqrMagnitude>.001f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(delta),turnRate*Time.deltaTime);
        }
        void CancelContact()
        {
            strike=Strike.Ready; attackTime=0; deviceAt=-1;
        }
        float deafUntil;
        /// <summary>He goes back down the tower by himself, out of sight, and hears nothing for a while.</summary>
        internal void SendBelow(Vector3 to, float quiet)
        {
            if (postRevealMode || !isActiveAndEnabled || !agent) return;
            ClearEvidence();
            deafUntil = Time.time + quiet;
            agent.Warp(to);
            ResetPatrol();
        }
        /// <summary>Something below him, or above, brings him to this place to look.</summary>
        internal bool Draw(Vector3 to)
        {
            if (postRevealMode || !isActiveAndEnabled || !CanNavigate || currentState == StalkerState.Hunt || currentState == StalkerState.Retreat) return false;
            deafUntil = 0;
            investigationPath ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(to, out var goal, sampleRadius, agent.areaMask) || !agent.CalculatePath(goal.position, investigationPath) ||
                investigationPath.status != NavMeshPathStatus.PathComplete || !agent.SetPath(investigationPath)) return false;
            agent.isStopped = false;
            searchOrigin = goal.position;
            ChangeState(StalkerState.Investigate);
            return true;
        }
        void ClearEvidence()
        {
            CancelContact();counterWindow=false;lastSeen=-100;checkingSpot=null;witnessed=false;inspectAt=0;
        }
        [Header("He learns the sidestep")]
        [SerializeField,Min(1)] float missMemory=30;
        [SerializeField,Range(0,.2f)] float missLesson=.13f;
        int missed;
        float missedUntil;
        // The first two sidesteps work as they always did. After that he waits a little longer before he commits the arm.
        float Commit => Mathf.Min(.92f,.55f+missLesson*Mathf.Max(0,(Time.time<missedUntil ? missed : 0)-1));
        void Missed()
        {
            missed=Time.time<missedUntil ? missed+1 : 1;
            missedUntil=Time.time+missMemory;
        }
        bool TickContact()
        {
            if(strike==Strike.Ready)return false;
            if(Time.timeScale<=0)return true;
            if(Protected || playerHidden || player.IsHidden || currentState!=StalkerState.Hunt){CancelContact();return false;}
            attackTime+=Time.deltaTime;
            if(strike==Strike.Release)
            {
                if(attackTime>=recovery[weight])
                {
                    CancelContact();
                    if(Visible(false))TrackPlayer();
                    else BeginSearch();
                }
                return true;
            }
            // Commit the swing before the hit. A sidestep must move Daniel out of the arm's path.
            if(attackTime<anticipation[weight]*Commit && Visible(false))
            {
                FaceTarget();
                committedAim=ChestTarget;
            }
            if(attackTime<anticipation[weight])return true;
            // Commit before raising any events. Damage listeners may cancel a device or the entire encounter.
            strike=Strike.Release;attackTime=0;
            GameEvents.RaiseAudioCue(new("crane.swing",transform.position+Vector3.up*1.4f,weight==2 ? 1 : .8f,weight==2 ? .86f : 1));
            if(!Visible(true)){Missed();return true;}
            var pivot=transform.position+Vector3.up*1.35f;
            var swing=committedAim-pivot;
            if(Vector3.Dot(swing,ChestTarget-pivot)<=0){Missed();return true;}
            if(Vector3.Cross(swing.normalized,ChestTarget-pivot).sqrMagnitude > strikeWidth*strikeWidth){Missed();return true;}
            GameEvents.RaiseAudioCue(new("crane.blow",player.transform.position+Vector3.up*1.2f,weight==2 ? 1 : .85f,weight==2 ? .9f : 1.04f));
            player.TakeDamage(damageByWeight[weight],false,transform);
            if(player.IsCaught)
            {
                BeginRetreat(RetreatCause.Catch,0);
                GameEvents.RaiseCraneAnimationRequested(transform,CraneAnimationCue.Catch);
            }
            return true;
        }
        [SerializeField,Min(1)] float shoveEffort=38;
        [SerializeField,Min(.5f)] float shoveRecovery=3.5f;
        [SerializeField,Min(1)] float shoveMemory=34;
        float nextShove, tiredUntil;
        int tired;
        // He learns. Each shove soon after another takes his full strength again on top, so two of them buy time and never a way to live.
        float ShoveCost => shoveEffort*(Time.time<tiredUntil ? 1+tired : 1);
        bool shoveHeld;
        internal bool CanBrace => walker && walker.Stamina && walker.Stamina.Current>=ShoveCost &&
            Time.time>=nextShove && currentState==StalkerState.Hunt && strike!=Strike.Release &&
            !walker.InteractionBlocked && walker.MovementEnabled &&
            (transform.position-walker.transform.position).sqrMagnitude<=armReach*armReach &&
            Mathf.Abs(transform.position.y-walker.transform.position.y)<=.65f &&
            Clear(walker.transform.position+Vector3.up*1.25f);
        internal float SwingPhase => strike==Strike.Windup ? attackTime/anticipation[weight] : 0;
        internal float FollowThrough => strike==Strike.Release ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(attackTime/.32f)) : 0;
        internal bool Heavy => weight==2;
        internal float Listening => currentState==StalkerState.CheckHidingSpot && inspectAt>Time.time
            ? Mathf.Sin(Mathf.PI*Mathf.Clamp01((inspectAt-Time.time)/inspectionSeconds))
            : currentState==StalkerState.Search && listenUntil>Time.time
            ? Mathf.Sin(Mathf.PI*Mathf.Clamp01((listenUntil-Time.time)/listenSeconds)) : 0;

        // He stops dead, turns his head and speaks before he comes. It is the only warning Daniel gets.
        const float NoticeSeconds=.85f, NoticeAgain=9;
        float noticeUntil=float.NegativeInfinity, noticedAt=float.NegativeInfinity;
        internal bool Noticing => currentState==StalkerState.Hunt && Time.time<noticeUntil;
        [Header("First meeting")]
        [SerializeField,Min(0)] float firstNotice=2.3f, firstGrace=8.5f, firstHidden=2.4f;
        bool met;
        float unhurriedUntil;
        // Retry puts him back to walking his rounds, so he owes the player that look again.
        void Forget() { met=false; unhurriedUntil=0; tired=missed=0; tiredUntil=missedUntil=0; }
        void Notice()
        {
            float away=(player.transform.position-transform.position).sqrMagnitude;
            if(met && (Time.time-noticedAt<NoticeAgain*Peril.Silence || away<5.3f))return;
            noticedAt=Time.time;
            noticeUntil=Time.time+(met ? NoticeSeconds : firstNotice);
            if(!met)
            {
                met=true;
                // The first time he only looks, then comes at a walk. Long enough to reach the locker from the yard.
                unhurriedUntil=Time.time+firstGrace*Peril.Grace;
                noStrikeUntil=Mathf.Max(noStrikeUntil,unhurriedUntil);
            }
            Voice("spotted",1);
        }
        void Voice(string cue,float gain)
        {
            if(!SpatialAudio.Instance)return;
            string id=(audioForm && audioForm.IsBoss ? "crane.boss." : "crane.")+cue;
            float length=SpatialAudio.Instance.Vocal(id,null,transform.position+Vector3.up*1.5f,gain,transform);
            nextBreath=Mathf.Max(nextBreath,breathEnds=Time.time+length+.35f);
        }

        void TryShove()
        {
            var button=Controls.Get("Shove");
            bool down=button?.IsPressed()==true;
            bool tapped=!shoveHeld && (down || button?.WasPressedThisFrame()==true);
            shoveHeld=down;
            if (!tapped || !walker || walker.InteractionBlocked || !walker.MovementEnabled || Protected ||
                playerHidden || Time.time<nextShove || currentState!=StalkerState.Hunt ||
                !walker.Stamina || walker.Stamina.Current<ShoveCost) return;
            var delta=transform.position-walker.transform.position;
            if(delta.magnitude>armReach || Mathf.Abs(delta.y)>.65f ||
                Vector3.Dot(walker.transform.forward,delta.normalized)<.65f ||
                !Clear(walker.transform.position+Vector3.up*1.25f))return;
            Voice("hurt",.85f);
            nextShove=Time.time+shoveRecovery;
            walker.Stamina.Spend(ShoveCost,1.25f);
            tired=Time.time<tiredUntil ? tired+1 : 1;
            tiredUntil=Time.time+shoveMemory;
            walker.GetComponentInChildren<DanielViewmodel>()?.BracePush();
            walker.GetComponent<NoiseEmitter>()?.Emit(8);
            GameEvents.RaiseAudioCue(new("footstep.mud.land.02",transform.position+Vector3.up*1.25f,.85f,.8f));
            GameEvents.RaiseAudioCue(new("movement.cloth",transform.position+Vector3.up*1.25f,.9f,.8f));
            walker.GetComponent<CameraEffects>()?.Hit(Vector3.forward,.4f);
            Stagger(false);
            shovedAlong=delta;
            shovedAlong.y=0;
            shovedAlong.Normalize();
            shovedAt=Time.time;
        }

        [Header("Shove response")]
        [SerializeField,Range(0,1.2f)] float shoveDistance=.62f;
        [SerializeField,Min(.05f)] float shoveSeconds=.34f;
        Vector3 shovedAlong;
        float shovedAt=float.NegativeInfinity;

        // The weight goes back onto the heels as the stagger starts. NavMeshAgent.Move
        // slides along the walkable edge, so he cannot leave the stair or enter a wall.
        void TickShove()
        {
            float before=(Time.time-Time.deltaTime-shovedAt)/shoveSeconds;
            if(before>=1 || !Staggered || !CanNavigate || Time.deltaTime<=0)return;
            float Eased(float t){t=1-Mathf.Clamp01(t);return 1-t*t*t;}
            agent.Move(shovedAlong*(shoveDistance*(Eased((Time.time-shovedAt)/shoveSeconds)-Eased(before))));
        }

        void ReachPlayer()
        {
            if(Protected || !Visible(false) || strike!=Strike.Ready){deviceAt=-1;return;}
            // A sight ray can pass the jamb while the swept forearm still clips it.
            // Finish navigating the corner before planting. Never relax the hit test.
            bool closingDoorway = MiniGameScreen.WatchVisible && CanNavigate &&
                Vector3.Distance(transform.position,player.transform.position) > .93f &&
                (agent.pathPending || agent.hasPath && !agent.isStopped && agent.remainingDistance > .80f);
            if (currentState==StalkerState.Hunt &&
                CanNavigate && (closingDoorway || !Clear(ChestTarget,true)))
            {
                deviceAt=-1;
                agent.stoppingDistance=Mathf.Min(standOff,armReach*.52f);
                if (!agent.pathPending && (!agent.hasPath || agent.isStopped))
                    MoveTo(player.transform.position);
                return;
            }
            RestoreHuntDistance();
            StopNavigation();
            agent.velocity=Vector3.zero;
            FaceTarget();
            // Plant facing the victim before winding up. Keep the existing swept
            // clearance, reach, dodge cone and single committed damage frame.
            var approach = Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up);
            if(Time.time<noStrikeUntil || Vector3.Angle(transform.forward,approach)>Mathf.Min(19f,strikeCone))return;
            if(!Visible(true))return;
            if(MiniGameScreen.IsOpen)
            {
                if(!MiniGameScreen.WarnOfCrane(transform.position)){deviceAt=-1;return;}
                if(deviceAt<0)deviceAt=Time.time+deviceWarning;
                if(Time.time<deviceAt)return;
                MiniGameScreen.CancelCampaign(interrupted:true);
            }
            deviceAt=-1;
            weight=!audioForm || !audioForm.IsBoss ? 0 : ++chain%3==0 ? 2 : 1;
            committedAim=ChestTarget;
            attackTime=0;strike=Strike.Windup;
            Voice("inhale",weight==2 ? 1 : .85f);
        }
        void RestoreHuntDistance()
        {
            float normal=Mathf.Min(standOff,armReach*.85f);
            if(currentState!=StalkerState.Hunt || !CanNavigate)return;
            // At a raised sill the nearest walkable destination can be half
            // a metre short of the sighting. Keep approaching that endpoint
            // instead of switching to Search while Daniel is still in view.
            if(agent.hasPath && !agent.pathPending && agent.remainingDistance<armReach*2f)
            {
                float projected=Vector3.Distance(agent.destination,searchOrigin);
                normal=Mathf.Min(normal,Mathf.Max(armReach*.52f,armReach-projected-.07f));
            }
            if(!Mathf.Approximately(agent.stoppingDistance,normal)) agent.stoppingDistance=normal;
        }
        void Hunt()
        {
            if(Protected || playerHidden){BeginSearch();return;}
            if(Time.time-lastSeen>forgetAfter){BeginSearch();return;}
            if(Noticing)
            {
                agent.isStopped=true;
                agent.velocity=Vector3.MoveTowards(agent.velocity,Vector3.zero,18*Time.deltaTime);
                FaceTarget();
                return;
            }
            if(noticeUntil>0)
            {
                noticeUntil=float.NegativeInfinity;
                if(agent.isStopped) MoveTo(player.transform.position);
            }
            if(Vector3.Distance(transform.position,player.transform.position)<=armReach && Visible(false))
            {
                ReachPlayer();return;
            }
            deviceAt=-1;
            RestoreHuntDistance();
            if(!agent.pathPending && (agent.pathStatus!=NavMeshPathStatus.PathComplete || Arrived() || !agent.hasPath))
                BeginSearch();
        }
        void CheckVisualLightDetection()
        {
            if(!actTwo || Protected || Time.time<nextSense || Time.time<resumeClimbAt)return;
            nextSense=Time.time+perceptionInterval;
            if(!Visible(false))return;
            bool fresh=currentState!=StalkerState.Hunt;
            lastSeen=Time.time;
            TrackPlayer();
            if(currentState==StalkerState.Hunt && MiniGameScreen.IsOpen &&
                (player.transform.position-transform.position).sqrMagnitude<threatDistance*threatDistance)
                MiniGameScreen.WarnOfCrane(transform.position);
            if(!fresh || currentState!=StalkerState.Hunt)return;
            GameEvents.RaisePlayerSpotted(new("crane-stalker",searchOrigin));
            Notice();
            if(isPlayerTorchOn)GameEvents.RaiseStorySignal("stalker-spotted-light");
        }
        void TickPatrol()
        {
            if(!CanNavigate || agent.pathPending)return;
            if(agent.hasPath && agent.pathStatus==NavMeshPathStatus.PathComplete && !Arrived())
            {
                if((transform.position-lastProgress).sqrMagnitude>.16f)
                {lastProgress=transform.position;stuckSince=Time.time;}
                if(Time.time-stuckSince<3.5f)return;
                StopNavigation();
            }
            if(waitUntil<=0)waitUntil=Time.time+Mathf.Lerp(observationSeconds.x,observationSeconds.y,(float)route.NextDouble());
            if(Time.time>=waitUntil){waitUntil=0;NextPatrolPoint();}
        }
        internal bool Inspects(HidingSpot spot)=>checkingSpot==spot && currentState==StalkerState.CheckHidingSpot;
        void Inspect(HidingSpot spot)
        {
            if(!spot || !MoveTo(player.CoverEntrance)){ BeginSearch(); return; }
            checkingSpot=spot;inspectAt=0;
            ChangeState(StalkerState.CheckHidingSpot);
        }
        [SerializeField, Min(.1f)] float inspectionDistance=1.12f, inspectionSeconds=1.3f;
        void TickInspection()
        {
            if(!checkingSpot || !checkingSpot.Occupied || postRevealMode || Protected){ResetPatrol();return;}
            if(inspectAt==0)
            {
                if(agent.pathPending)return;
                if(agent.pathStatus!=NavMeshPathStatus.PathComplete){ResetPatrol();return;}
                if(!Arrived() && agent.remainingDistance>Mathf.Min(inspectionDistance,armReach))return;
                StopNavigation();
                agent.velocity=Vector3.zero;
                inspectAt=Time.time+inspectionSeconds;
            }
            Vector3 toward=Vector3.ProjectOnPlane(player.CoverEntrance-transform.position,Vector3.up);
            if(toward.sqrMagnitude>.01f)
                transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(toward),turnRate*Time.deltaTime);
            if(Time.time<inspectAt)return;
            if(Vector3.Distance(transform.position,player.CoverEntrance)<armReach && Clear(player.CoverEntrance+Vector3.up) &&
                (witnessed || !checkingSpot.HoldingBreath))
            {
                noStrikeUntil=Time.time+exitRecovery;
                GameEvents.RaiseHidingExited();
            }
            else if(!witnessed && stormSettings)
            {
                // A held breath or a blocked reach ends this inspection.
                // ResetPatrol may finish the sweep before leaving the room.
                examinedSpot=checkingSpot;
            }
            BeginSearch();
        }
    }
}
