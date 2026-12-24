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
                SpatialAudio.Route(source,"Voice","Shanty",true);
            }
            if (!lullabyHum)
            {
                lullabyHum = Resources.Load<AudioClip>("Audio/CRANE_HUM_04")
                          ?? Resources.Load<AudioClip>("Audio/Voice_Crane_CellarShanty");
#if UNITY_EDITOR
                if (!lullabyHum)
                    lullabyHum = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Voice/ThomasCrane/CRANE_HUM_04.wav");
#endif
            }
        }
        void OnEnable(){GameEvents.StoryBeatTriggered+=Beat;GameEvents.LampStateChanged+=Lamp;}
        void OnDisable(){GameEvents.StoryBeatTriggered-=Beat;GameEvents.LampStateChanged-=Lamp;}
        void Beat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A5-B02")
            {
                Activate();
                // Keep the existing eye-level intervention during the occupied dynamo view.
                gameObject.AddComponent<CourtyardIntervention>().Follow(transform);
            }
            if(e.Id=="A5-B04")EndIntervention();}
        void Activate()
        {
            // Finale payoff for CraneHerding and PostRevealMode: Crane now uses that protective intent openly.
            active=true;agent.speed=settings?settings.craneSpeed:4f;nextAction=Time.time;
            if(lullabyHum){source.clip=lullabyHum;source.loop=true;source.spatialBlend=1;source.Play();}
        }
        void Lamp(LampStateChangedEvent e){if(!active||!source)return;source.pitch=e.Current==LampState.Extinguished?.65f:1f;}
        internal void RestoreIntervention(bool reported = true)
        {
            reportedIntervention = reported;
            Activate();
        }

        internal void EndIntervention()
        {
            active = false;
            if (source && source.clip == lullabyHum)
            {
                source.Stop();
                source.loop = false;
                source.pitch = 1f;
            }
            if (agent) agent.enabled = false;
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
