using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [RequireComponent(typeof(NavMeshAgent), typeof(AudioSource))]
    public sealed partial class StalkerAI : MonoBehaviour, IDamageable
    {
        public enum StalkerState
        {
            Idle,
            Investigate,
            Search,
            Patrol,
            Hunt,
            CheckHidingSpot,
            Retreat,
            Climb
        }

        [Header("Hearing")]
        [SerializeField, Min(0f)] private float hearingRange = 30f;
        [SerializeField, Range(.1f, 1f)] float crankVerticalCost = .32f;

        [Header("Investigation")]
        [SerializeField, Min(0f)] private float arrivalDistance = 0.35f;
        [SerializeField, Min(0f)] private float searchDuration = 4f;
        [SerializeField, Min(0f)] private float searchTurnSpeed = 90f;

        [Header("Act 2")]
        [SerializeField] private bool actTwo;
        [SerializeField] private PlayerHealthState player;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private HidingSpot[] hidingSpots;
        [SerializeField] private AnimationCurve hearingCurve = AnimationCurve.Linear(0f, 1f, 1f, .5f);
        [SerializeField] private float closePresenceRadius = 1.2f;
        [SerializeField] private float hearingCooldown = .6f;
        [SerializeField] private float searchRadius = 3f;
        [SerializeField] private int searchPointCount = 3;
        [SerializeField] private float sampleRadius = 3f;

        [Header("Sight & Light Detection")]
        [SerializeField] private float torchLightDetectionRange = 18f;
        [SerializeField] private float darkSightRange = 1.2f;
        [SerializeField] private float visionFovAngle = 140f;
        private bool isPlayerTorchOn;
        private float nextHearingTime;
        private int waypointIndex;
        private int searchedPoints;
        private bool playerHidden;
        private bool announcedFirstNoise;
        private HidingSpot checkingSpot, examinedSpot;
        private Vector3 searchOrigin;
        private CraneHerding herding;
        float serverHearingMultiplier=1f;
        public void SetServerHearingMultiplier(float value)=>serverHearingMultiplier=Mathf.Clamp(value,.5f,2f);
        public void ClearServerHearingMultiplier()=>serverHearingMultiplier=1f;
        float serverSearchMultiplier=1f;
        internal void SetServerSearchMultiplier(float value)=>serverSearchMultiplier=Mathf.Clamp(value,.5f,1.5f);
        [SerializeField] private bool bindNavigationOnAwake;
        private NavMeshAgent agent;
        [SerializeField] private StormSettings stormSettings;
        [SerializeField] private AudioClip stairFootsteps;
        [SerializeField] private AudioClip dragFootstepClip;
        private AudioSource audioSource;
        [SerializeField] Vector4 stepCadence = new(1.25f, 1f, .72f, 1.5f);
        [SerializeField, Range(0f, 1f)] float creatureBreathGain = .42f;
        [SerializeField, Range(0f, 1f)] float rumbleGain = .35f;
        private float nextDragStepTime;
        private bool stairWarned;
        private float resumeClimbAt;
        private bool playerCranking;
        private bool stormComplete;
        [Header("Act 4")]
        [SerializeField] private bool postRevealMode;
        [SerializeField] private ActFourSettings actFourSettings;
        [SerializeField] private AudioClip lullabyHum;
        private float baseSpeed;
        TidalFooting tide;
        [SerializeField,Range(.2f,1)] float submergedPace=.58f;
        [Header("Combat Stagger")]
        [SerializeField, Min(.05f)] private float lightStaggerSeconds = 2f;
        [SerializeField, Min(.05f)] private float heavyStaggerSeconds = 4f;
        private enum RetreatCause { Stagger, Catch, RevealPause }
        private RetreatCause retreatCause;
        private CraneForms audioForm;
        [SerializeField] Vector2 breathSpacing = new(3.85f, 6.45f);
        int breathIndex;
        float nextBreath, breathEnds, humOpportunity;
        bool strainedPhrase;
        // A single unfinished thought while searching. The actor owns the
        // source, so obstruction and distance follow him between floors.
        void ListenAndHum(bool boss)
        {
            if(!boss || postRevealMode || !audioSource || !lullabyHum || !player || gameObject.scene.name!="Act3")return;
            if(strainedPhrase)
            {
                if(audioSource.clip!=tornHum || !audioSource.isPlaying){strainedPhrase=false;return;}
                bool interrupt=currentState!=StalkerState.Search || audioSource.time>audioSource.clip.length-.35f ||
                    SubtitleUI.Instance && SubtitleUI.Instance.Busy;
                audioSource.volume=Mathf.MoveTowards(audioSource.volume,interrupt?0:.24f,Time.deltaTime*.93f);
                if(interrupt && audioSource.volume<=0)
                {
                    audioSource.Stop();audioSource.pitch=1;audioSource.volume=1;strainedPhrase=false;
                }
                return;
            }
            if(currentState!=StalkerState.Search || Time.time<humOpportunity || Time.time<breathEnds ||
               audioSource.isPlaying || SubtitleUI.Instance && SubtitleUI.Instance.Busy)return;
            float dist=(player.transform.position-transform.position).sqrMagnitude;
            if(dist<12 || dist>169)return;
            if(!tornHum)tornHum=Resources.Load<AudioClip>("Audio/Takes/crane.search.hum") ?? lullabyHum;
            audioSource.clip=tornHum;audioSource.loop=false;audioSource.volume=0;audioSource.pitch=.966f;
            audioSource.Play();
            strainedPhrase=true;humOpportunity=Time.time+24+Mathf.Repeat(Time.time,9);
            nextBreath=Time.time+tornHum.length+.6f;
        }
        AudioClip tornHum;
        // At night, while he looks, he sometimes says what he knows.
        float nextKnown;
        string Known(bool boss)
        {
            if(!boss || postRevealMode || currentState!=StalkerState.Search && currentState!=StalkerState.CheckHidingSpot || Time.time<nextKnown)return null;
            bool first=nextKnown<=0;
            nextKnown=Time.time+UnityEngine.Random.Range(first?6f:40f,first?14f:75f);
            return first?null:"Takes/crane.know.b";
        }
        private string breathCue;
        private float retreatUntil;
        private NavMeshPath investigationPath;
        private bool CanNavigate => agent && agent.enabled && agent.isOnNavMesh;
        private bool hummed;
        private float readingSpeed=1f;
        private void StormBeat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A2-B03")announcedFirstNoise=false;
            if(e.Id=="A3-B09"&&stormSettings)
            {
                stormComplete=true;ClearEvidence();
                StopNavigation();
                if (currentState != StalkerState.Retreat) ChangeState(StalkerState.Idle);
            }
            if(e.Id=="A4-B01") ResumeInvestigation();
            if(e.Id=="A4-B05")RestoreReveal();
        }
        private void CrankActive(bool active)=>playerCranking=active;
        private StalkerState currentState = StalkerState.Idle;
        private float searchTimeRemaining;
        private bool reportedMissingNavMesh;
        public bool HearingEnabled { get; set; } = true;

        public StalkerState CurrentState => currentState;
        internal bool Staggered => currentState==StalkerState.Retreat && retreatCause==RetreatCause.Stagger && Time.time<retreatUntil;
        public string StateName => currentState.ToString();
        internal void ResumeInvestigation()
        {
            stormComplete = false;
            if (currentState != StalkerState.Retreat) ResetPatrol();
        }
        internal void RestoreReveal()
        {
            if (postRevealMode) return;
            postRevealMode = true;
            ClearEvidence();StopNavigation();ChangeState(StalkerState.Idle);
            // Only the canonical reveal may transfer navigation to the gate.
            if(gameObject.scene.name=="Act4")
            {
                if(!gateCover)gateCover=GetComponent<GateInterception>() ?? gameObject.AddComponent<GateInterception>();
                gateCover.enabled=true;
                gateCover.Prepare();
            }
        }
        internal void ResetContactOnLoad()
        {
            examinedSpot=null;
            ClearEvidence();
            chain=0;
            if (route!=null && !postRevealMode && !stormComplete) ResetPatrol();
        }
        public bool PostRevealMode => postRevealMode;

        public void TakeHit(float damage, Vector3 hitPoint, Vector3 hitDirection, bool isHeavy)
        {
            if (postRevealMode || !isActiveAndEnabled || stormComplete) return;
            if (currentState == StalkerState.Retreat && !(Staggered && counterWindow)) return;
            Stagger(isHeavy || counterWindow);
        }

        private void Stagger(bool isHeavy)
        {
            float duration = isHeavy ? Mathf.Max(lightStaggerSeconds, heavyStaggerSeconds) : lightStaggerSeconds;
            BeginRetreat(RetreatCause.Stagger, duration);
            GameEvents.RaiseCraneAnimationRequested(transform, isHeavy ? CraneAnimationCue.HeavyHit : CraneAnimationCue.LightHit);
        }

        private void BeginRetreat(RetreatCause cause, float duration)
        {
            ClearEvidence();
            retreatCause = cause;
            retreatUntil = Time.time + duration;
            StopNavigation();
            ChangeState(StalkerState.Retreat);
        }

        private void StopNavigation()
        {
            if (!CanNavigate) return;
            agent.ResetPath();
            agent.isStopped = true;
        }

        GateInterception gateCover;
        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            // Allocate the guard component at scene activation, outside the
            // photograph and checkpoint frame. No motion or IK until recognition.
            if(gameObject.scene.name=="Act4" && !TryGetComponent(out gateCover))
            {
                gateCover=gameObject.AddComponent<GateInterception>();
                gateCover.enabled=false;
            }
            // NavMeshSurface registers the scene bake in OnEnable at execution order -102.
            if (bindNavigationOnAwake) agent.enabled = true;
            herding = GetComponent<CraneHerding>();
            if (actFourSettings && gameObject.scene.name == "Act4") stormComplete = true;
            tide=FindAnyObjectByType<TidalFooting>();
            baseSpeed = agent ? agent.speed : 3.5f;
            if (!player) player = Object.FindAnyObjectByType<PlayerHealthState>();
            if (player && player.GetComponentInChildren<FlashlightController>() is { } torch)
                isPlayerTorchOn = torch.IsOn;

            audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            SpatialAudio.Route(audioSource,"Voice","Shanty",true);
            audioSource.playOnAwake = false;

            if (!dragFootstepClip)
            {
                dragFootstepClip = Resources.Load<AudioClip>("Audio/CRANE_DRAG_STEP")
                                ?? Resources.Load<AudioClip>("CRANE_DRAG_STEP")
                                ?? Resources.Load<AudioClip>("Audio/Coat_Rustle_WetWool");
            }

            if (!lullabyHum)
            {
                lullabyHum = Resources.Load<AudioClip>("Audio/CRANE_HUM_01")
                          ?? Resources.Load<AudioClip>("Audio/Voice_Crane_CellarShanty");
            }

            if (!stairFootsteps)
            {
                stairFootsteps = dragFootstepClip;
            }
        }

        private void OnEnable()
        {
            GameEvents.NoiseHeard += HandleNoiseEmitted;
            GameEvents.PlayerHidden += Hidden;
            GameEvents.PlayerRespawned += ResetPatrol;
            GameEvents.PlayerRespawned += Forget;
            GameEvents.CrankActiveChanged += CrankActive;
            GameEvents.StoryBeatTriggered += StormBeat;
            GameEvents.ReadingStateChanged += Reading;
            GameEvents.FlashlightToggled += OnFlashlightToggled;
        }

        bool leftTread;
        CraneAnimation body;
        int heardLandings;
        private void Start()
        {
            route=new System.Random(routeSeed);
            if(player)walker=player.GetComponent<FirstPersonController>();
            if(agent){agent.acceleration=Mathf.Clamp(agent.acceleration,9,12);agent.angularSpeed=turnRate;
                agent.autoRepath=true;
                agent.obstacleAvoidanceType=ObstacleAvoidanceType.HighQualityObstacleAvoidance;}
            if (gameObject.scene.name=="Act4") TakeRounds();
            if (actTwo) ResetPatrol();

        }

        private void OnDisable()
        {
            ClearEvidence();
            if(agent && currentState==StalkerState.Hunt)agent.stoppingDistance=approachStop;
            GameEvents.NoiseHeard -= HandleNoiseEmitted;
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.PlayerRespawned -= ResetPatrol;
            GameEvents.PlayerRespawned -= Forget;
            GameEvents.CrankActiveChanged -= CrankActive;
            GameEvents.StoryBeatTriggered -= StormBeat;
            GameEvents.ReadingStateChanged -= Reading;
            GameEvents.FlashlightToggled -= OnFlashlightToggled;
        }

        const float PresenceRadius = 8;
        void UpdatePresenceAudio(float gain)
        {
            var audio = SpatialAudio.Instance;
            if (!audio) return;
            if (!audioForm) TryGetComponent(out audioForm);
            bool boss = audioForm && audioForm.IsBoss;
            ListenAndHum(boss);
            if (currentState==StalkerState.Search || currentState==StalkerState.CheckHidingSpot) gain*=.42f;
            if (postRevealMode) gain*=.35f;
            string selectedBreath = boss ? "crane.boss.breath" : "crane.breath";
            if (breathCue != selectedBreath)
            {
                nextBreath = Mathf.Max(breathEnds, Time.time + .4f);
                breathCue = selectedBreath;
            }
            if (gain > 0 && !strainedPhrase && Time.time >= nextBreath && (!SubtitleUI.Instance || !SubtitleUI.Instance.Performance))
            {
                bool alternate = ++breathIndex % 2 == 0;
                string variant = Known(boss) ?? (boss && !postRevealMode ? (alternate ? "BreathDeep" : null) :
                    (alternate ? "BreathCrane" : "CRANE_BREATH_IDLE"));
                float duration = audio.Vocal(breathCue, variant, transform.position + Vector3.up * 1.4f, gain, transform);
                breathEnds = Time.time + duration + .12f;
                float phase = .5f - .5f * Mathf.Sin(breathIndex * 2.39f);
                nextBreath = Mathf.Max(breathEnds, Time.time + Mathf.Lerp(breathSpacing.x, breathSpacing.y, phase));
            }
            float distance = player ? Vector3.Distance(player.transform.position, transform.position) : closePresenceRadius;
            // Felt through the floor from across a room, and strongest within arm's reach.
            float proximity = 1f - Mathf.Clamp01(distance / Mathf.Max(PresenceRadius, closePresenceRadius));
            audio.Loop("crane.rumble", this, transform.position, gain > 0f ? Mathf.Pow(proximity, 1.6f) * rumbleGain : 0f);
        }

        private void OnFlashlightToggled(bool isOn)
        {
            isPlayerTorchOn = isOn;
        }

        private void Reading(ReadingStateChangedEvent e){readingSpeed=e.IsReading?e.ThreatSpeed:1f;if(agent)agent.speed=baseSpeed*readingSpeed;}

        [SerializeField, Min(.1f)] private float doorReach = 1.2f;
        [SerializeField, Min(0f)] private float doorOpenDelay = .3f;
        private Door approachedDoor;
        private float openDoorAt;

        private void OpenDoorAhead()
        {
            Door door = null;
            if (agent && agent.isOnNavMesh && agent.hasPath && !agent.isStopped)
            {
                Vector3 direction = agent.steeringTarget - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > .01f && Physics.Raycast(transform.position + Vector3.up,
                    direction.normalized, out var hit, doorReach, CollisionLayers.PlayerClearanceMask,
                    QueryTriggerInteraction.Ignore))
                    door = hit.collider.GetComponentInParent<Door>();
            }
            if (door != approachedDoor)
            {
                approachedDoor = door;
                openDoorAt = Time.time + doorOpenDelay;
            }
            if (door && !door.IsLocked && !door.IsOpen && Time.time >= openDoorAt)
            {
                openDoorAt = Time.time + doorOpenDelay;
                door.TryOpen(transform.position);
            }
        }

        private void Update()
        {
            TryShove();
            if (player && (!PostRevealMode && currentState is StalkerState.Hunt or StalkerState.Climb or StalkerState.CheckHidingSpot)) player.Danger();
            if (currentState == StalkerState.Retreat)
            {
                TickShove();
                UpdatePresenceAudio(0f);
                if (retreatCause != RetreatCause.Catch && Time.time >= retreatUntil) ResetPatrol();
                return;
            }

            if(stormComplete)
            {
                UpdatePresenceAudio(0f);
                return;
            }
            UpdatePresenceAudio(creatureBreathGain);
            if(examinedSpot && !examinedSpot.CloseBreathing)examinedSpot=null;
            if(TickContact())return;
            CheckVisualLightDetection();
            if (stormSettings && MiniGameScreen.WatchVisible && !Protected && !playerHidden &&
                CanNavigate && !agent.pathPending && agent.hasPath && !agent.isStopped &&
                agent.pathStatus == NavMeshPathStatus.PathComplete &&
                (currentState == StalkerState.Climb || currentState == StalkerState.Investigate))
            {
                // The spiral can report infinite remaining distance until the final corner.
                // Only a live route to the lantern landing may announce the ascent.
                float rise = player.transform.position.y - transform.position.y;
                if (Mathf.Abs(searchOrigin.y-player.transform.position.y) <= maxFloorGap &&
                    rise >= -maxFloorGap && rise <= 8f)
                    MiniGameScreen.StairApproach(transform.position, rise <= 2.8f &&
                        (currentState == StalkerState.Climb || Visible(false)));
            }
            OpenDoorAhead();

            if (!tide && player) tide=player.GetComponent<TidalFooting>();
            float load=tide ? Mathf.Clamp01(tide.Depth(transform.position)/.46f) : 0;
            if (CanNavigate)
            {
                float desired=baseSpeed*readingSpeed*(currentState==StalkerState.Patrol || Time.time<unhurriedUntil?.56f:1f)*Mathf.Lerp(1,submergedPace,load)*(houseRounds && currentState==StalkerState.Hunt && Time.time>=unhurriedUntil?nightPace:1f);
                // Brake on the last clear approach, never while rounding an obstacle.
                if (currentState==StalkerState.Hunt && agent.hasPath && !agent.pathPending)
                {
                    float room=Mathf.Max(0,agent.remainingDistance-armReach);
                    desired=Mathf.Min(desired,Mathf.Sqrt(1.44f+2*agent.acceleration*room)+Receding);
                }
                if (!Mathf.Approximately(agent.speed,desired)) agent.speed=desired;
            }
            // 3D dragging footsteps while moving
            if (!body) TryGetComponent(out body);
            var gait = body ? body.Gait : null;
            bool footfall = gait != null ? gait.Landings != heardLandings : Time.time >= nextDragStepTime;
            if (gait != null) heardLandings = gait.Landings;
            if (agent && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.08f && footfall)
            {
                leftTread=!leftTread;
                // Out of sight the steps keep the pace his legs would.
                float pace = agent.velocity.magnitude;
                nextDragStepTime = Time.time + Mathf.Clamp(Mathf.Lerp(1.5f, 2.15f, Mathf.InverseLerp(1.9f, 3.5f, pace)) * .5f / pace, .28f, 1.2f);
                if (load>0)
                {
                    nextDragStepTime+=load*.15f;
                    tide.Wake.Contact(transform.position,true,false,false,agent.velocity,load);
                }
                else if (SpatialAudio.Instance && SpatialAudio.Instance.HasClip("crane.drag"))
                {
                    bool chase = currentState == StalkerState.Hunt;
                    GameEvents.RaiseAudioCue(new("crane.drag",transform.position +
                        transform.right * (leftTread ? -.14f : .14f), chase || playerHidden ? 1 : .85f, chase ? .9f : 1));
                }
                else if (dragFootstepClip && audioSource) audioSource.PlayOneShot(dragFootstepClip,.65f);
                GameEvents.RaiseAudioCue(new("crane.drip",transform.position,.2f));
            }
            if(postRevealMode&&player&&!hummed&&Vector3.Distance(transform.position,player.transform.position)<= (actFourSettings?actFourSettings.lullabyRange:9f))
            {
                hummed=true;GameEvents.RequestDialogue(new("","(Crane hums a broken lullaby)"));
                if(lullabyHum&&TryGetComponent<AudioSource>(out var hum)){hum.loop=false;hum.pitch=1;hum.volume=actFourSettings?actFourSettings.lullabyVolume:.45f;hum.clip=lullabyHum;hum.Play();}
            }
            if (!CanNavigate) return;
            if(stormSettings&&currentState==StalkerState.Climb)
            {
                if(!stairWarned&&transform.position.y>=stormSettings.stairY)
                {
                    stairWarned=true;resumeClimbAt=Time.time+stormSettings.stairPause;
                    if(agent.isOnNavMesh)agent.isStopped=true;
                    GameEvents.RequestDialogue(new("","(heavy footsteps on the stairs)"));
                    if (SpatialAudio.Instance && SpatialAudio.Instance.HasClip("crane.stairs"))
                        GameEvents.RaiseAudioCue(new("crane.stairs",transform.position,.8f));
                    else if(stairFootsteps&&TryGetComponent<AudioSource>(out var audio))audio.PlayOneShot(stairFootsteps);
                    GameEvents.RaiseNoiseEmitted(new(transform.position,6f,gameObject));
                    GameEvents.RaiseStorySignal("stalker-stairs");
                }
                if(Time.time<resumeClimbAt)return;
                if (!agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete)
                {
                    ResetPatrol();
                    return;
                }
                agent.isStopped=false;
                if(Arrived())
                {
                    if(playerCranking&&player&&!playerHidden &&
                        Vector3.Distance(transform.position, player.transform.position) <= armReach && Visible(false))
                    {
                        // Windup and recovery require Hunt ownership, including on the last stair.
                        lastSeen=Time.time;
                        ChangeState(StalkerState.Hunt);
                        ReachPlayer();
                    }
                    else BeginSearch();
                }
                return;
            }
            if(actTwo && currentState==StalkerState.Hunt){Hunt();return;}
            if(actTwo && currentState==StalkerState.Patrol){TickPatrol();return;}
            if(actTwo && currentState==StalkerState.CheckHidingSpot){TickInspection();return;}
            switch (currentState)
            {
                case StalkerState.Investigate:
                    UpdateInvestigation();
                    break;
                case StalkerState.Search:
                    UpdateSearch();
                    break;
            }
        }

        private void HandleNoiseEmitted(NoiseEmittedEvent eventData)
        {
            if (postRevealMode || strike!=Strike.Ready || !HearingEnabled || Time.time < deafUntil || stormComplete || currentState == StalkerState.Retreat) return;
            if (eventData.Source == gameObject || (actTwo && Time.time < nextHearingTime)) return;
            bool tracking=currentState==StalkerState.Hunt && Time.time-lastSeen<forgetAfter;
            if(currentState==StalkerState.CheckHidingSpot && playerHidden)return;
            bool machinery=stormSettings && eventData.Source && eventData.Source.GetComponent<CrankStation>();
            if(!machinery && Mathf.Abs(eventData.Position.y-transform.position.y)>maxFloorGap)return;
            if (walker && walker.Escape && walker.Escape.OnRungs && eventData.Source==walker.gameObject &&
                Mathf.Abs(eventData.Position.y-transform.position.y)>.83f) return;
            float audibleRadius = Mathf.Min(hearingRange*Mathf.Max(1,Peril.Hearing), eventData.Loudness*serverHearingMultiplier*Peril.Hearing);
            // The stationary dynamo transmits vibration down the tower. Keep the actual lead on its own floor.
            Vector3 offset = eventData.Position - transform.position;
            if (machinery) offset.y *= crankVerticalCost;
            float distanceToNoise = offset.magnitude;
            if (actTwo) audibleRadius *= Mathf.Clamp01(hearingCurve.Evaluate(distanceToNoise / Mathf.Max(hearingRange, .01f)));
            if(!machinery && !Clear(eventData.Position+Vector3.up*.85f))audibleRadius*=doorAttenuation;
            if (distanceToNoise > audibleRadius)
            {
                return;
            }

            if (!CanNavigate)
            {
                if (!reportedMissingNavMesh)
                {
                    reportedMissingNavMesh = true;
                    Debug.LogWarning("Stalker heard a noise but is not on a baked NavMesh.", this);
                }
                return;
            }

            if (tracking)
            {
                if (eventData.PlayerAction)
                {
                    GameEvents.RaiseNoiseRegistered(eventData);
                    nextHearingTime=Time.time+hearingCooldown;
                    AnnounceResponse(eventData);
                }
                return;
            }
            bool climb = machinery &&
                eventData.Position.y >= stormSettings.lanternY && transform.position.y < stormSettings.lanternY;
            if (currentState==StalkerState.Climb && (climb ||
                Time.time<resumeClimbAt && !eventData.PlayerAction)) return;
            // A regular breath tick during the same sweep is not a new lead.
            // Leave the first inspection, witnessed entry and distinct actions live.
            // NoiseManager promotes every player source to PlayerAction, even
            // automatic breaths. Identify only the synchronous breath emission.
            if(stormSettings && examinedSpot && playerHidden && player && player.CurrentSpot==examinedSpot &&
                eventData.Source==player.gameObject && examinedSpot.EmittingBreath &&
                currentState is StalkerState.Search or StalkerState.Patrol) return;
            bool breathLead=playerHidden && player && player.CurrentSpot && !player.CurrentSpot.HoldingBreath &&
                eventData.Source && eventData.Source.transform.IsChildOf(player.transform) &&
                eventData.Loudness>=3 && distanceToNoise<4;
            if (!breathLead && !climb && currentState is StalkerState.Search or StalkerState.Investigate &&
                (eventData.Position-searchOrigin).sqrMagnitude<repeatLeadRadius*repeatLeadRadius)
            {
                nextHearingTime=Time.time+hearingCooldown;
                if(currentState==StalkerState.Search && eventData.PlayerAction)
                    searchTimeRemaining=Mathf.Max(searchTimeRemaining,hearingCooldown);
                return;
            }

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            bool Route(Vector3 point,out NavMeshHit goal) =>
                NavMesh.SamplePosition(point,out goal,sampleRadius,filter) &&
                Mathf.Abs(goal.position.y-eventData.Position.y)<=maxFloorGap &&
                agent.CalculatePath(goal.position,investigationPath ??= new NavMeshPath()) &&
                investigationPath.status==NavMeshPathStatus.PathComplete && agent.SetPath(investigationPath);
            if (!Route(eventData.Position,out var target))
            {
                // The crank housing can sample an isolated polygon. Approach from the gallery walk instead.
                if (!climb || waypoints==null)return;
                bool found=false;
                foreach (var marker in waypoints)
                {
                    if (!marker || Mathf.Abs(marker.position.y-eventData.Position.y)>maxFloorGap ||
                        !Route(marker.position,out target))continue;
                    found=true;
                    break;
                }
                if(!found)return;
            }

            agent.isStopped = false;
            if(eventData.PlayerAction)GameEvents.RaiseNoiseRegistered(eventData);
            reportedMissingNavMesh = false;
            searchOrigin = target.position;
            nextHearingTime = Time.time + hearingCooldown;
            if (climb)
            {
                if (currentState != StalkerState.Climb) { stairWarned = false; resumeClimbAt = 0; }
                ChangeState(StalkerState.Climb);
                return;
            }

            if(breathLead) Inspect(player.CurrentSpot);
            else ChangeState(StalkerState.Investigate);
            AnnounceResponse(eventData);
        }

        void AnnounceResponse(NoiseEmittedEvent eventData)
        {
            bool playerNoise = player && eventData.Source &&
                eventData.Source.transform.IsChildOf(player.transform);
            if (actTwo && playerNoise && !announcedFirstNoise)
            {
                announcedFirstNoise = true;
                GameEvents.RaiseStorySignal("stalker-noise");
            }
        }

        private void UpdateInvestigation()
        {
            if (!agent.isOnNavMesh || agent.pathPending)
            {
                return;
            }

            if (agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                ResetPatrol();
                return;
            }

            float stoppingDistance = Mathf.Max(agent.stoppingDistance, arrivalDistance);
            if (agent.hasPath && agent.remainingDistance > stoppingDistance)
            {
                return;
            }

            BeginSearch();
        }

        private void UpdateSearch()
        {
            if (actTwo && searchedPoints < searchPointCount && !agent.pathPending && Time.time >= listenUntil &&
                (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete || Arrived()))
            {
                // Between one corner and the next he stands and listens, tries a handle, or looks back the way he came.
                if (!listened)
                {
                    listened = true;
                    listenSeconds = Mathf.Lerp(.9f, 2.1f, (float)route.NextDouble());
                    listenUntil = Time.time + listenSeconds;
                    glance = route.Next(3) == 0 ? 2.6f : route.Next(2) == 0 ? 1 : -1;
                    StopNavigation();
                    TryHandle();
                    return;
                }
                listened = false;
                searchedPoints++;
                float angle = (float)route.NextDouble()*Mathf.PI*2;
                Vector2 offset = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * (searchRadius*Mathf.Sqrt((float)route.NextDouble()));
                Vector3 destination = searchOrigin + new Vector3(offset.x, 0f, offset.y);
                // The place Daniel hides in is one of the corners he looks at. He stops in front of it and listens.
                if (houseRounds && searchedPoints==1 && BeforeCover(out var front)) MoveTo(front);
                else MoveTo(herding ? herding.Bias(destination) : destination);
            }
            if(!agent.hasPath && !agent.pathPending)
                transform.Rotate(Vector3.up,searchTurnSpeed*.55f*glance*Time.deltaTime,Space.World);
            searchTimeRemaining -= Time.deltaTime;
            if (searchTimeRemaining > 0f)
            {
                return;
            }

            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.isStopped = true;
            }

            if (actTwo)
            {
                ResetPatrol(); return;
            }
            ChangeState(StalkerState.Idle);
        }

        float listenUntil, listenSeconds = 1, glance = 1;
        bool listened;
        static readonly Collider[] near = new Collider[24];
        void TryHandle()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, 2.2f, near, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var door = near[i].GetComponentInParent<Door>();
                if (!door || door.IsOpen) continue;
                GameEvents.RaiseAudioCue(new("door.rattle", near[i].ClosestPoint(transform.position + Vector3.up), .9f));
                return;
            }
        }

        void Hidden(PlayerHiddenEvent e)
        {
            playerHidden=e.IsHidden;
            examinedSpot=null;
            if(!player || postRevealMode)return;
            if(!playerHidden){witnessed=false;return;}
            // The hide event arrives after the capsule has moved inside. Test the doorway it left.
            witnessed=!Protected && (CanSeePoint(player.CoverEntrance,false) ||
                Time.time-lastSeen<.32f && currentState==StalkerState.Hunt &&
                (player.CoverEntrance-searchOrigin).sqrMagnitude<armReach*armReach);
            // While he still only looks, a player who gets the door shut before he is close has hidden in time.
            if(Time.time<unhurriedUntil && (player.CoverEntrance-transform.position).sqrMagnitude>firstHidden*firstHidden) witnessed=false;
            CancelContact();
            if(witnessed)Inspect(player.CurrentSpot);
            else if(currentState==StalkerState.Hunt)BeginSearch();
        }
        void BeginSearch()
        {
            searchTimeRemaining=stormSettings&&transform.position.y>=stormSettings.lanternY?stormSettings.lanternSearchTime:searchDuration*serverSearchMultiplier*Peril.Search;searchedPoints=0;
            StopNavigation();
            deviceAt=-1;
            ChangeState(StalkerState.Search);
        }

        void TrackPlayer()
        {
            Vector3 point = player.transform.position;
            if (currentState == StalkerState.Hunt && agent.hasPath && (point - searchOrigin).sqrMagnitude <= arrivalDistance * arrivalDistance)
                return;
            if(!CanNavigate || deviceAt>=0 && (transform.position-point).sqrMagnitude<=armReach*armReach)return;
            if(walker && walker.Escape && walker.Escape.Active && Mathf.Abs(transform.position.y-point.y)>1f)return;
            if (currentState==StalkerState.Hunt && (point-transform.position).sqrMagnitude<armReach*armReach) return;
            if (!MoveTo(point)) return;
            searchOrigin = point;
            ChangeState(StalkerState.Hunt);
        }

        bool Arrived() => CanNavigate && !agent.pathPending && agent.pathStatus == NavMeshPathStatus.PathComplete &&
            agent.remainingDistance <= Mathf.Max(arrivalDistance, agent.stoppingDistance);

        bool MoveTo(Vector3 point)
        {
            if (!CanNavigate) return false;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(point, out var hit, sampleRadius, filter) || Mathf.Abs(hit.position.y-point.y)>maxFloorGap || !agent.SetDestination(hit.position))
                return false;
            agent.isStopped = false;
            return true;
        }

        [Header("Act IV rounds")]
        [Tooltip("The yard, the hall, the kitchen and the cellar door. He is in the house with Daniel from the start.")]
        [SerializeField] Vector3[] rounds={new(-.1f,.2f,-2.5f),new(-7.5f,.2f,-7f),new(-8f,.2f,-5.7f),new(-12.6f,.2f,-3.4f),new(-5.6f,.2f,-11.7f),new(-.3f,.2f,-11.7f),new(-2.2f,3.3f,-2f)};
        [SerializeField,Range(1,1.5f)] float nightPace=1.2f;
        [SerializeField,Min(0)] float doorPause=2.6f;
        bool houseRounds;
        void TakeRounds()
        {
            houseRounds=true;
            waypoints=new Transform[rounds.Length];
            for(int i=0;i<rounds.Length;i++)
            {
                waypoints[i]=new GameObject("House round "+i).transform;
                waypoints[i].SetParent(transform.parent,false);
                waypoints[i].position=rounds[i];
            }
        }
        bool BeforeCover(out Vector3 front)
        {
            front=default;
            if(!player || !player.IsHidden || !player.CurrentSpot || !Near(player.transform.position))return false;
            var pose=player.CurrentSpot.EntryRotation*Vector3.forward;
            front=new Vector3(player.CoverEntrance.x,transform.position.y,player.CoverEntrance.z)+Vector3.ProjectOnPlane(pose,Vector3.up).normalized*.9f;
            return true;
        }

        [Header("Losing interest")]
        [SerializeField,Range(1,8)] int loiterStops=3;
        [SerializeField,Min(4)] float moveOffDistance=11;
        int loiter;
        bool Near(Vector3 point)=>(point-transform.position).sqrMagnitude<64 && Mathf.Abs(point.y-transform.position.y)<maxFloorGap+1;

        /// <summary>He gives up on a quiet hiding place and walks the yard or the house before he comes back.</summary>
        bool MoveOff(Vector3 from)
        {
            var filter=new NavMeshQueryFilter {agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            for(int n=0;n<14;n++)
            {
                var way=Quaternion.Euler(0,route.Next(360),0)*Vector3.forward*(moveOffDistance+(float)route.NextDouble()*6);
                if(!NavMesh.SamplePosition(new(from.x+way.x,.3f,from.z+way.z),out var dest,sampleRadius,filter) ||
                    dest.position.y>1.4f || !agent.CalculatePath(dest.position,investigationPath??=new NavMeshPath()) ||
                    investigationPath.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(investigationPath)) continue;
                agent.isStopped=false;
                stuckSince=Time.time;
                lastProgress=transform.position;
                ChangeState(StalkerState.Patrol);
                return true;
            }
            return false;
        }

        void NextPatrolPoint()
        {
            if (!CanNavigate || waypoints==null || waypoints.Length==0)
            {
                ChangeState(StalkerState.Patrol);
                return;
            }
            route??=new System.Random(routeSeed);
            // Every ground-floor stop lies within six metres of the generator locker, so he circled a hidden player for good.
            loiter=player && player.IsHidden && Near(player.transform.position) ? loiter+1 : 0;
            if(loiter>=loiterStops && MoveOff(player.transform.position)) { loiter=0; return; }
            if(houseRounds && loiter==1 && BeforeCover(out var front) && MoveTo(front)) { stuckSince=Time.time;lastProgress=transform.position;ChangeState(StalkerState.Patrol);return; }
            int first=(waypointIndex+(waypoints.Length>2 && route.Next(4)==0?1:0))%waypoints.Length;
            var filter=new NavMeshQueryFilter {agentTypeID=agent.agentTypeID,areaMask=agent.areaMask};
            for(int n=0;n<waypoints.Length;n++)
            {
                int index=(first+n)%waypoints.Length;
                var waypoint=waypoints[index];
                if (!waypoint) continue;
                // A routine patrol can descend. Ascending to the gallery requires evidence.
                if (stormSettings && waypoint.position.y>transform.position.y+maxFloorGap) continue;
                Vector3 point=herding?herding.Bias(waypoint.position):waypoint.position;
                if ((point-transform.position).sqrMagnitude<1 ||
                    !NavMesh.SamplePosition(point,out var dest,sampleRadius,filter) ||
                    Mathf.Abs(point.y-dest.position.y)>maxFloorGap ||
                    !agent.CalculatePath(dest.position,investigationPath??=new NavMeshPath()) ||
                    investigationPath.status!=NavMeshPathStatus.PathComplete || !agent.SetPath(investigationPath)) continue;
                waypointIndex=(index+1)%waypoints.Length;
                agent.isStopped=false;
                stuckSince=Time.time;
                lastProgress=transform.position;
                bool climb=stormSettings && dest.position.y>=stormSettings.lanternY && transform.position.y<stormSettings.lanternY;
                if (climb) { stairWarned=false; resumeClimbAt=0; searchOrigin=dest.position; }
                ChangeState(climb?StalkerState.Climb:StalkerState.Patrol);
                return;
            }
            StopNavigation();
            ChangeState(StalkerState.Patrol);
            waitUntil=Time.time+observationSeconds.y;
        }
        void ResetPatrol()
        {
            ClearEvidence();waitUntil=0;
            if(!actTwo || stormComplete || postRevealMode)
            {
                StopNavigation();
                ChangeState(StalkerState.Idle);
                return;
            }
            playerHidden=player&&player.IsHidden;
            nextHearingTime=Time.time+hearingCooldown;
            NextPatrolPoint();
        }
        private void ChangeState(StalkerState nextState)
        {
            if (currentState == nextState)
            {
                return;
            }


            if(agent)
            {
                if(nextState==StalkerState.Hunt)
                {
                    approachStop=agent.stoppingDistance;
                    agent.stoppingDistance=Mathf.Min(standOff,armReach*.85f);
                }
                else if(currentState==StalkerState.Hunt) agent.stoppingDistance=approachStop;
            }
            currentState = nextState;
            GameEvents.RaiseStalkerStateChanged(currentState);
            Debug.Log($"Stalker state: {currentState}", this);
        }
    }
}
