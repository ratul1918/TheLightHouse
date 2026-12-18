using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [RequireComponent(typeof(NavMeshAgent), typeof(AudioSource))]
    public sealed class StalkerAI : MonoBehaviour, IDamageable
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
        [SerializeField] private float catchDistance = .8f;
        [SerializeField] private float hearingCooldown = .6f;
        [SerializeField] private float searchRadius = 3f;
        [SerializeField] private int searchPointCount = 3;
        [SerializeField, Range(0, 1)] private float hidingCheckChance = .25f;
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
        private HidingSpot checkingSpot;
        private Vector3 searchOrigin;
        private CraneHerding herding;
        float serverHearingMultiplier=1f;
        public void SetServerHearingMultiplier(float value)=>serverHearingMultiplier=Mathf.Clamp(value,.5f,2f);
        public void ClearServerHearingMultiplier()=>serverHearingMultiplier=1f;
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
        [Header("Combat Stagger")]
        [SerializeField, Min(.05f)] private float lightStaggerSeconds = 2f;
        [SerializeField, Min(.05f)] private float heavyStaggerSeconds = 4f;
        private enum RetreatCause { Stagger, Catch, RevealPause }
        private RetreatCause retreatCause;
        private CraneForms audioForm;
        [SerializeField] Vector2 breathSpacing = new(3.85f, 6.45f);
        int breathIndex;
        float nextBreath, breathEnds;
        private string breathCue;
        private float retreatUntil;
        private NavMeshPath investigationPath;
        private bool CanNavigate => agent && agent.enabled && agent.isOnNavMesh;
        private bool hummed;
        private float readingSpeed=1f;
        private void StormBeat(StoryBeatTriggeredEvent e)
        {
            if(e.Id=="A3-B09"&&stormSettings)
            {
                stormComplete=true;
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
            if (currentState is StalkerState.Hunt or StalkerState.Climb or StalkerState.CheckHidingSpot)
            {
                checkingSpot = null;
                ResetPatrol();
            }
        }
        public bool PostRevealMode => postRevealMode;

        public void TakeHit(float damage, Vector3 hitPoint, Vector3 hitDirection, bool isHeavy)
        {
            if (!isActiveAndEnabled || stormComplete || currentState == StalkerState.Retreat) return;
            Stagger(isHeavy);
        }

        private void Stagger(bool isHeavy)
        {
            float duration = isHeavy ? Mathf.Max(lightStaggerSeconds, heavyStaggerSeconds) : lightStaggerSeconds;
            BeginRetreat(RetreatCause.Stagger, duration);
            GameEvents.RaiseCraneAnimationRequested(transform, isHeavy ? CraneAnimationCue.HeavyHit : CraneAnimationCue.LightHit);
        }

        private void BeginRetreat(RetreatCause cause, float duration)
        {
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

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            // NavMeshSurface registers the scene bake in OnEnable at execution order -102.
            if (bindNavigationOnAwake) agent.enabled = true;
            herding = GetComponent<CraneHerding>();
            if (actFourSettings && gameObject.scene.name == "Act4") stormComplete = true;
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
#if UNITY_EDITOR
                if (!dragFootstepClip)
                    dragFootstepClip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Voice/ThomasCrane/CRANE_DRAG_STEP.wav");
#endif
            }

            if (!lullabyHum)
            {
                lullabyHum = Resources.Load<AudioClip>("Audio/CRANE_HUM_01")
                          ?? Resources.Load<AudioClip>("Audio/Voice_Crane_CellarShanty");
#if UNITY_EDITOR
                if (!lullabyHum)
                    lullabyHum = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Project/Audio/Voice/ThomasCrane/CRANE_HUM_01.wav");
#endif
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
            GameEvents.CrankActiveChanged += CrankActive;
            GameEvents.StoryBeatTriggered += StormBeat;
            GameEvents.ReadingStateChanged += Reading;
            GameEvents.FlashlightToggled += OnFlashlightToggled;
        }

        private void Start()
        {
            if (actTwo) ResetPatrol();
            Debug.Log($"Stalker state: {currentState}", this);
        }

        private void OnDisable()
        {
            GameEvents.NoiseHeard -= HandleNoiseEmitted;
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.PlayerRespawned -= ResetPatrol;
            GameEvents.CrankActiveChanged -= CrankActive;
            GameEvents.StoryBeatTriggered -= StormBeat;
            GameEvents.ReadingStateChanged -= Reading;
            GameEvents.FlashlightToggled -= OnFlashlightToggled;
        }

        void UpdatePresenceAudio(float gain)
        {
            var audio = SpatialAudio.Instance;
            if (!audio) return;
            if (!audioForm) TryGetComponent(out audioForm);
            bool boss = audioForm && audioForm.IsBoss;
            string selectedBreath = boss ? "crane.boss.breath" : "crane.breath";
            if (breathCue != selectedBreath)
            {
                nextBreath = Mathf.Max(breathEnds, Time.time + .4f);
                breathCue = selectedBreath;
            }
            if (gain > 0 && Time.time >= nextBreath && (!SubtitleUI.Instance || !SubtitleUI.Instance.Performance))
            {
                bool alternate = ++breathIndex % 2 == 0;
                string variant = boss && !postRevealMode ? (alternate ? "BreathDeep" : null) :
                    (alternate ? "BreathCrane" : "CRANE_BREATH_IDLE");
                float duration = audio.Vocal(breathCue, variant, transform.position + Vector3.up * 1.4f, gain, transform);
                breathEnds = Time.time + duration + .12f;
                float phase = .5f - .5f * Mathf.Sin(breathIndex * 2.39f);
                nextBreath = Mathf.Max(breathEnds, Time.time + Mathf.Lerp(breathSpacing.x, breathSpacing.y, phase));
            }
            float distance = player ? Vector3.Distance(player.transform.position, transform.position) : closePresenceRadius;
            float proximity = 1f - Mathf.Clamp01(distance / Mathf.Max(.01f, closePresenceRadius));
            audio.Loop("crane.rumble", this, transform.position, gain > 0f ? proximity * rumbleGain : 0f);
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
            if (player && (!PostRevealMode && currentState is StalkerState.Hunt or StalkerState.Climb or StalkerState.CheckHidingSpot)) player.Danger();
            if (currentState == StalkerState.Retreat)
            {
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
            CheckVisualLightDetection();
            OpenDoorAhead();

            // 3D dragging footsteps while moving
            if (agent && agent.isOnNavMesh && agent.velocity.sqrMagnitude > 0.08f && Time.time >= nextDragStepTime)
            {
                nextDragStepTime = Time.time + (currentState switch
                {
                    StalkerState.Hunt => stepCadence.z,
                    StalkerState.Investigate or StalkerState.Climb => stepCadence.y,
                    StalkerState.Retreat => stepCadence.w,
                    _ => stepCadence.x
                });
                if (SpatialAudio.Instance && SpatialAudio.Instance.HasClip("crane.drag"))
                    GameEvents.RaiseAudioCue(new("crane.drag",transform.position,.65f));
                else if (dragFootstepClip && audioSource) audioSource.PlayOneShot(dragFootstepClip,.65f);
                GameEvents.RaiseAudioCue(new("crane.drip",transform.position,.2f));
            }
            if(postRevealMode&&player&&!hummed&&Vector3.Distance(transform.position,player.transform.position)<= (actFourSettings?actFourSettings.lullabyRange:9f))
            {
                hummed=true;GameEvents.RequestDialogue(new("","(Crane hums a broken lullaby)"));
                if(lullabyHum&&TryGetComponent<AudioSource>(out var hum)){hum.loop=true;hum.volume=actFourSettings?actFourSettings.lullabyVolume:.45f;hum.clip=lullabyHum;hum.Play();}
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
                        Vector3.Distance(transform.position, player.transform.position) <= catchDistance)
                    {
                        ReachPlayer();
                    }
                    else BeginSearch();
                }
                return;
            }
            if (!postRevealMode && actTwo && player && !player.IsCaught && !playerHidden &&
                Vector3.Distance(transform.position, player.transform.position) <= closePresenceRadius)
            {
                TrackPlayer();
            }
            if (actTwo && currentState == StalkerState.Hunt)
            {
                if (playerHidden) { searchOrigin = transform.position; BeginSearch(); return; }
                if (player && !player.IsCaught)
                {
                    float contact=postRevealMode&&actFourSettings?actFourSettings.postRevealStopDistance:catchDistance;
                    if (Vector3.Distance(transform.position, player.transform.position) <= contact)
                    {
                        ReachPlayer();
                    }
                    else if (!agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete) ResetPatrol();
                    else if (Arrived()) BeginSearch();
                }
                return;
            }
            if (actTwo && currentState == StalkerState.Patrol)
            {
                if (!agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete || Arrived())) NextPatrolPoint();
                return;
            }
            if (actTwo && currentState == StalkerState.CheckHidingSpot)
            {
                if (!agent.pathPending && agent.pathStatus != NavMeshPathStatus.PathComplete)
                {
                    ResetPatrol();
                    return;
                }
                if (Arrived())
                {
                    if (checkingSpot && checkingSpot.Occupied)
                    {
                        GameEvents.RaiseHidingExited();
                        ReachPlayer();
                    }
                    else ResetPatrol();
                }
                return;
            }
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
            if (!HearingEnabled || stormComplete || currentState == StalkerState.Retreat) return;
            if (eventData.Source == gameObject || (actTwo && Time.time < nextHearingTime)) return;
            float audibleRadius = Mathf.Min(hearingRange, eventData.Loudness*serverHearingMultiplier);
            float distanceToNoise = Vector3.Distance(transform.position, eventData.Position);
            if (actTwo) audibleRadius *= Mathf.Clamp01(hearingCurve.Evaluate(distanceToNoise / Mathf.Max(hearingRange, .01f)));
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

            bool climb = stormSettings && eventData.Source && eventData.Source.GetComponent<CrankStation>() &&
                eventData.Position.y >= stormSettings.lanternY && transform.position.y < stormSettings.lanternY;
            if (climb && currentState == StalkerState.Climb && Time.time < resumeClimbAt) return;

            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            if (!NavMesh.SamplePosition(eventData.Position, out var target, sampleRadius, filter) ||
                !agent.CalculatePath(target.position, investigationPath ??= new NavMeshPath()) ||
                investigationPath.status != NavMeshPathStatus.PathComplete ||
                !agent.SetPath(investigationPath)) return;

            agent.isStopped = false;
            GameEvents.RaiseNoiseRegistered(eventData);
            reportedMissingNavMesh = false;
            searchOrigin = target.position;
            nextHearingTime = Time.time + hearingCooldown;
            if (climb)
            {
                if (currentState != StalkerState.Climb) { stairWarned = false; resumeClimbAt = 0; }
                ChangeState(StalkerState.Climb);
                return;
            }

            bool playerNoise = player && eventData.Source &&
                eventData.Source.transform.IsChildOf(player.transform);
            ChangeState(actTwo && playerNoise && !playerHidden ? StalkerState.Hunt : StalkerState.Investigate);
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
            if (agent.hasPath ? agent.remainingDistance > stoppingDistance :
                Vector3.Distance(transform.position, searchOrigin) > stoppingDistance)
            {
                return;
            }

            BeginSearch();
        }

        private void UpdateSearch()
        {
            if (actTwo && searchedPoints < searchPointCount && !agent.pathPending &&
                (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete || Arrived()))
            {
                searchedPoints++;
                Vector2 offset = Random.insideUnitCircle * searchRadius;
                Vector3 destination = searchOrigin + new Vector3(offset.x, 0f, offset.y);
                MoveTo(herding ? herding.Bias(destination) : destination);
            }
            transform.Rotate(Vector3.up, searchTurnSpeed * Time.deltaTime, Space.World);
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
                foreach (var spot in hidingSpots)
                {
                    float chance=stormSettings&&transform.position.y>=stormSettings.lanternY?stormSettings.lanternHidingCheckChance:hidingCheckChance;
                    if (postRevealMode || !spot || Vector3.Distance(transform.position,spot.transform.position)>searchRadius || Random.value>chance) continue;
                    if (!MoveTo(spot.transform.position)) continue;
                    checkingSpot=spot; ChangeState(StalkerState.CheckHidingSpot); return;
                }
                ResetPatrol(); return;
            }
            ChangeState(StalkerState.Idle);
        }

        void Hidden(PlayerHiddenEvent e) => playerHidden=e.IsHidden;
        void BeginSearch()
        {
            searchTimeRemaining=stormSettings&&transform.position.y>=stormSettings.lanternY?stormSettings.lanternSearchTime:searchDuration;searchedPoints=0;
            if(agent.isOnNavMesh) agent.isStopped=true;
            ChangeState(StalkerState.Search);
        }

        private void CheckVisualLightDetection()
        {
            if (postRevealMode || !player || player.IsCaught || playerHidden || currentState == StalkerState.Retreat || stormComplete) return;

            Vector3 delta = player.transform.position - transform.position;
            float range = isPlayerTorchOn ? torchLightDetectionRange : darkSightRange;
            if (delta.sqrMagnitude > range * range || Vector3.Angle(transform.forward, delta) > visionFovAngle * .5f) return;

            Vector3 eye = transform.position + Vector3.up * 1.7f;
            Vector3 playerEye = player.transform.position + Vector3.up * 1.6f;
            if (Physics.Linecast(eye, playerEye, out var hit, CollisionLayers.PlayerClearanceMask,
                QueryTriggerInteraction.Ignore) && !hit.collider.transform.IsChildOf(player.transform)) return;

            bool newlySpotted = currentState != StalkerState.Hunt;
            TrackPlayer();
            if (newlySpotted && isPlayerTorchOn && currentState == StalkerState.Hunt)
                GameEvents.RaiseStorySignal("stalker-spotted-light");
        }

        void TrackPlayer()
        {
            Vector3 point = player.transform.position;
            if (currentState == StalkerState.Hunt && (point - searchOrigin).sqrMagnitude <= arrivalDistance * arrivalDistance)
                return;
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
            if (!NavMesh.SamplePosition(point, out var hit, sampleRadius, filter) || !agent.SetDestination(hit.position))
                return false;
            agent.isStopped = false;
            return true;
        }

        void NextPatrolPoint()
        {
            if(waypoints==null||waypoints.Length==0)return;
            var waypoint=waypoints[waypointIndex++%waypoints.Length];
            if(stormSettings&&waypoint&&waypoint.position.y>=stormSettings.lanternY&&transform.position.y<stormSettings.lanternY)
            {
                stairWarned=false;resumeClimbAt=0;searchOrigin=waypoint.position;
                if (MoveTo(searchOrigin)) ChangeState(StalkerState.Climb);
                return;
            }
            if(waypoint)MoveTo(herding?herding.Bias(waypoint.position):waypoint.position);
        }
        void ResetPatrol()
        {
            if(!actTwo || stormComplete)
            {
                StopNavigation();
                ChangeState(StalkerState.Idle);
                return;
            }
            playerHidden=player&&player.IsHidden;
            nextHearingTime=Time.time+hearingCooldown;
            ChangeState(StalkerState.Patrol);NextPatrolPoint();
        }
        void ReachPlayer()
        {
            if (!player || player.IsCaught || player.IsRecoveringFromCheckpoint || currentState == StalkerState.Retreat) return;
            if(postRevealMode)
            {
                BeginRetreat(RetreatCause.RevealPause, actFourSettings ? actFourSettings.postRevealPause : 2.5f);
                GameEvents.RequestDialogue(new("","(he stops, humming)"));
                return;
            }
            if (player.TryGetComponent<AxeCombat>(out var axe) && axe.TryBlockContact(transform.position))
            {
                Stagger(false);
                return;
            }
            BeginRetreat(RetreatCause.Catch, 0f);
            GameEvents.RaisePlayerSpotted(new("crane-stalker",player.transform.position));
            GameEvents.RaiseCatchRequested();
            if (player.IsCaught) GameEvents.RaiseCraneAnimationRequested(transform, CraneAnimationCue.Catch);
            else ResetPatrol();
        }
        private void ChangeState(StalkerState nextState)
        {
            if (currentState == nextState)
            {
                return;
            }

            currentState = nextState;
            GameEvents.RaiseStalkerStateChanged(currentState);
            Debug.Log($"Stalker state: {currentState}", this);
        }
    }
}
