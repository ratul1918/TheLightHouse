using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [RequireComponent(typeof(NavMeshAgent),typeof(AudioSource))]
    public sealed class CraneFinale : MonoBehaviour
    {
        [SerializeField] FinaleSettings settings;
        [SerializeField] Door[] slamDoors;
        [SerializeField] Transform[] lurePoints;
        [SerializeField] Transform player;
        [SerializeField] AudioClip lullabyHum;
        NavMeshAgent agent;AudioSource source;bool active,reportedIntervention; Transform destination;float nextAction;int point,door;
        internal bool Guarding => active;
        [SerializeField,Min(.1f)] float voiceResponse=3.2f;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            source = GetComponent<AudioSource>();
            if (source)
            {
                source.playOnAwake=false;
                SpatialAudio.Route(source,"Voice","Shanty",true);
            }
            if (!lullabyHum)
            {
                lullabyHum = Resources.Load<AudioClip>("Audio/CRANE_HUM_04")
                          ?? Resources.Load<AudioClip>("Audio/Voice_Crane_CellarShanty");
            }
        }
        void Start()
        {
            if (gameObject.scene.name!="Act5" || active) return;
            // Resolve the encounter roster and prepare the dormant camera behaviour
            // during chapter setup. Follow still owns all live render callbacks.
            var manager=FindAnyObjectByType<DrownedManager>();
            if (manager && manager.gameObject.scene==gameObject.scene)
                crowd=manager.FinaleRoster;
            if (lullabyHum && lullabyHum.loadType != AudioClipLoadType.Streaming &&
                lullabyHum.loadState==AudioDataLoadState.Unloaded) lullabyHum.LoadAudioData();
        }
        void OnEnable(){GameEvents.StoryBeatTriggered+=Beat;GameEvents.LampStateChanged+=Lamp;}
        void OnDisable(){ResumeLure();GameEvents.StoryBeatTriggered-=Beat;GameEvents.LampStateChanged-=Lamp;}
        static readonly Unity.Profiling.ProfilerMarker BeginLure=new("Keeper.BeginLure");
        void Beat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A5-B02")
            {
                using var begin=BeginLure.Auto();
                Activate();
                // At the crank he is seen with Daniel's own eyes: he holds them at the balcony door.
                FinaleSiege.Current?.Stand(this);
            }
            if(e.Id=="A5-B04")EndIntervention();}
        void Activate()
        {
            // Finale payoff for CraneHerding and PostRevealMode: Crane now uses that protective intent openly.
            active=true;
            if (crowd==null || crowd.Length==0) crowd=FindObjectsByType<DrownedFigure>();
            engaged=rounding=false;
            agent.speed=settings?settings.craneSpeed:2.5f;
            agent.acceleration=Mathf.Clamp(agent.acceleration,7f,10f);
            agent.angularSpeed=Mathf.Clamp(agent.angularSpeed,180f,285f);
            agent.autoBraking=true;
            nextAction=Time.time;
            if(lullabyHum){source.clip=lullabyHum;source.loop=false;source.spatialBlend=1;source.pitch=1;source.Play();}
        }
        void Lamp(LampStateChangedEvent e){if(!active||!source)return;source.pitch=e.Current==LampState.Extinguished?.948f:1f;}
        internal void RestoreIntervention(bool reported = true)
        {
            reportedIntervention = reported;
            Activate();
        }

        internal void EndIntervention()
        {
            ResumeLure();
            active = false;
            if (source && source.clip == lullabyHum)
            {
                source.Stop();
                source.loop = false;
                source.pitch = 1f;
            }
            if (agent) agent.enabled = false;
        }

        internal NavMeshAgent Agent => agent;
        internal FinaleSettings Settings => settings;
        /// <summary>Somebody else is moving him for now.</summary>
        internal void Lend() { ResumeLure(); errand = Errand.Lent; destination = null; rounding = false; }
        internal void Warp(Vector3 to, Quaternion facing)
        {
            if (!agent) return;
            agent.enabled = true;
            agent.Warp(to);
            transform.rotation = facing;
        }
        internal void Remember()
        {
            if (reportedIntervention) return;
            reportedIntervention = true;
            GameEvents.RaiseDrownedLureRequested(new(transform.position, settings ? settings.lureRadius : 12));
            GameEvents.RaiseStorySignal("crane-remembers");
        }

        enum Errand { None, Stand, Under, Lent }
        Errand errand;
        float nextCall;

        /// <summary>He stops where the lamp can find him and waits to see where it goes.</summary>
        internal void StandAt(Vector3 at)
        {
            ResumeLure();
            errand = Errand.Stand;
            destination = null;
            rounding = false;
            if (!agent || !agent.isOnNavMesh) return;
            // He was up at the lamp a moment ago. The door is shut between them, and the way down is his own.
            if (transform.position.y > at.y + 3 && NavMesh.SamplePosition(at + new Vector3(3.2f, 0, 2.4f), out var near, 4, agent.areaMask)) agent.Warp(near.position);
            agent.isStopped = false;
            agent.speed = settings ? settings.craneSpeed : 2.5f;
            if (NavMesh.SamplePosition(at, out var spot, 3, agent.areaMask)) agent.SetDestination(spot.position);
        }

        /// <summary>No light on him. He walks to meet them.</summary>
        internal void WalkUnder(DrownedManager shore)
        {
            errand = Errand.Under;
            nextCall = 0;
            if (source) source.volume = .2f;
            if (!agent || !agent.isOnNavMesh) return;
            agent.isStopped = false;
            agent.speed = 1.15f;
            Transform nearest = null;
            float best = float.PositiveInfinity;
            if (crowd != null)
                foreach (var other in crowd)
                {
                    if (!other || !other.isActiveAndEnabled) continue;
                    float away = (other.transform.position - transform.position).sqrMagnitude;
                    if (away >= best) continue;
                    best = away;
                    nearest = other.transform;
                }
            if (nearest && NavMesh.SamplePosition(nearest.position, out var spot, 4, agent.areaMask)) agent.SetDestination(spot.position);
        }

        internal void StandDown() => errand = Errand.None;

        void RunErrand()
        {
            if (errand == Errand.Lent) return;
            bool there = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + .1f;
            if (errand == Errand.Stand)
            {
                if (there) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(-Vector3.ProjectOnPlane(transform.position, Vector3.up)), 160 * Time.deltaTime);
                return;
            }
            if (Time.time < nextCall || !settings) return;
            // Each call brings them a step nearer to him.
            nextCall = Time.time + 1.1f;
            GameEvents.RaiseDrownedLureRequested(new(transform.position, settings.lureRadius * 2));
        }

        DrownedFigure[] crowd;
        internal DrownedFigure Attacker {get;private set;}
        GateInterception block;
        bool engaged, contact, planted, autoTurn;
        float interceptTime, oldStop, oldSpeed, seekAt;
        int solids;
        bool rounding;
        bool Clear(DrownedFigure other)
        {
            var chest=Vector3.up*1.24f;
            return !Physics.Linecast(transform.position+chest,other.transform.position+chest,solids,QueryTriggerInteraction.Ignore);
        }

        void ResumeLure()
        {
            if(!engaged || !Attacker && !planted && interceptTime<0)return;
            Vector3 sideStep=default;
            if(Attacker)
            {
                // Return around the blocked shoulder instead of running through
                // the stationary body. Never leave the agent's walkable polygon.
                if(planted && destination && agent && agent.isOnNavMesh)
                {
                    var forward=Vector3.ProjectOnPlane(destination.position-transform.position,Vector3.up).normalized;
                    var target=Attacker.transform.position-transform.position;
                    var side=Vector3.Cross(Vector3.up,forward);
                    if(Vector3.Dot(side,target)>0)side=-side;
                    if(Vector3.Dot(target,forward)>.08f && Mathf.Abs(Vector3.Dot(target,side))<.67f)
                    {
                        var goal=transform.position+side*1.06f+forward*.18f;
                        if(NavMesh.SamplePosition(goal,out var mark,.4f,agent.areaMask) &&
                           !agent.Raycast(mark.position,out _)){sideStep=mark.position;rounding=true;}
                    }
                }
                Attacker.Adversary=null;
                Attacker.Reaching=false;
            }
            if(block)block.SetGuard(null);
            Attacker=null;
            planted=false;
            interceptTime=-1;
            if(!agent || !agent.isOnNavMesh)return;
            agent.stoppingDistance=oldStop;
            agent.speed=oldSpeed;
            agent.updateRotation=autoTurn;
            agent.isStopped=false;
            if(rounding)rounding=agent.SetDestination(sideStep);
            if(destination && !rounding)agent.SetDestination(destination.position);
        }

        static readonly Unity.Profiling.ProfilerMarker costInterception=new("Keeper.Interception");
        bool Intercept()
        {
            using var sample=costInterception.Auto();
            if(!engaged && destination && Time.time>=seekAt && CourtyardIntervention.Showing)
            {
                seekAt=Time.time+.065f;
                solids=Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Player","Viewmodel","Triggers","Drowned");
                float best=2.45f;
                foreach(var actor in crowd)
                {
                    if(!actor || !actor.CanContest)continue;
                    Vector3 delta=actor.transform.position-transform.position;
                    float gap=delta.magnitude;
                    if(gap>=best || gap<.72f || Mathf.Abs(delta.y)>.38f || !Clear(actor) ||
                       Vector3.Dot(delta.normalized,transform.forward)<-.12f)continue;
                    Vector3 mark=actor.transform.position-delta.normalized*.69f;
                    if(!NavMesh.SamplePosition(mark,out var floor,.3f,agent.areaMask) ||
                       agent.Raycast(floor.position,out _))continue;
                    best=gap;
                    Attacker=actor;
                }
                if(!Attacker)return false;
                engaged=true; contact=planted=false;
                oldStop=agent.stoppingDistance; oldSpeed=agent.speed; autoTurn=agent.updateRotation;
                Attacker.Adversary=transform;
                interceptTime=0;
                agent.stoppingDistance=.025f;
                var from=transform.position-Attacker.transform.position;
                agent.updateRotation=false;
                agent.speed=Mathf.Min(2.7f,oldSpeed);
                agent.SetDestination(Attacker.transform.position+from.normalized*.69f);
            }
            if(!engaged || interceptTime<0)return false;
            if(!Attacker || !Attacker.CanContest || !CourtyardIntervention.Showing || !Clear(Attacker))
            { ResumeLure(); return false; }
            interceptTime+=Time.deltaTime;
            var to=Attacker.transform.position-transform.position;
            to.y=0;
            if(!planted)
            {
                if(interceptTime>1.45f){ResumeLure();return false;}
                // Shorten the last stride while the agent still owns the approach.
                if(to.magnitude>.778f)
                {
                    transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),Time.deltaTime*285f);
                    float facing=Mathf.Clamp01(Vector3.Dot(transform.forward,to.normalized));
                    float run=Mathf.Min(2.7f,oldSpeed);
                    agent.speed=Mathf.Lerp(.22f,1f,facing)*Mathf.Lerp(Mathf.Min(.85f,run),run,Mathf.SmoothStep(0,1,(to.magnitude-.78f)/.65f));
                    Attacker.Reaching=to.sqrMagnitude<1.48f*1.48f;
                    return true;
                }
                planted=true;
                agent.isStopped=true;
                agent.velocity=Vector3.zero;
                agent.updateRotation=false;
                interceptTime=0;
                block=GetComponent<GateInterception>();
                if(!block)block=gameObject.AddComponent<GateInterception>();
                block.SetGuard(Attacker);
            }
            transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(to),240*Time.deltaTime);
            Attacker.Reaching=!contact;
            if(block.Block(interceptTime,contact) && !contact && Vector3.Angle(transform.forward,to)<24)
            {
                contact=true;
                Attacker.Repelled(byKeeper:true);
                if(crowd!=null)
                    foreach(var other in crowd)
                        if(other && other!=Attacker) other.WitnessBlock(Attacker.transform.position,8);
                GameEvents.RaiseAudioCue(new("movement.cloth",Vector3.Lerp(transform.position,Attacker.transform.position,.55f),.61f,.78f));
                GameEvents.RaiseDrownedLureRequested(new(transform.position,settings.lureRadius));
#if UNITY_EDITOR
                Debug.Log($"Keeper blocked {Attacker.name} at {to.magnitude:F3}m");
#endif
            }
            if(interceptTime>=1.06f)ResumeLure();
            return true;
        }

        void Update()
        {
            if (!active || !settings || !agent.isOnNavMesh) return;
            if (player && source)
            {
                float distance = Vector3.Distance(transform.position, player.position);
                float mix = Mathf.InverseLerp(settings.nearHumRange,settings.farHumRange,distance);
                source.volume = Mathf.Lerp(source.volume,Mathf.SmoothStep(.65f,.25f,mix),
                    1-Mathf.Exp(-voiceResponse*Time.deltaTime));
            }

            if (errand != Errand.None) { RunErrand(); return; }
            if (Intercept())return;
            if (rounding && destination)
            {
                if(agent.pathPending || (agent.pathStatus==NavMeshPathStatus.PathComplete &&
                   agent.remainingDistance>Mathf.Max(.14f,agent.stoppingDistance)))return;
                rounding=false;
                agent.SetDestination(destination.position);
                return;
            }
            if (destination && !agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathComplete &&
                agent.remainingDistance <= agent.stoppingDistance)
            {
                GameEvents.RaiseDrownedLureRequested(new(destination.position, settings.lureRadius));
                destination = null;
                if (!reportedIntervention)
                {
                    reportedIntervention = true;
                    GameEvents.RaiseStorySignal("crane-remembers");
                }
            }

            if (Time.time < nextAction) return;
            nextAction = Time.time + settings.slamInterval;
            if (slamDoors != null && slamDoors.Length > 0)
            {
                var target = slamDoors[door++ % slamDoors.Length];
                if (target)
                {
                    target.SlamForce();
                    GameEvents.RaiseDrownedLureRequested(new(target.transform.position, settings.lureRadius));
                }
            }
            if (destination && (agent.pathPending || agent.pathStatus == NavMeshPathStatus.PathComplete)) return;
            if (lurePoints == null || lurePoints.Length == 0) return;
            var pointTarget = lurePoints[point++ % lurePoints.Length];
            if (!pointTarget) return;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (NavMesh.SamplePosition(pointTarget.position, out var hit, agent.height, filter) && agent.SetDestination(hit.position))
            {
                destination = pointTarget;
                agent.isStopped = false;
            }
        }
    }
}
