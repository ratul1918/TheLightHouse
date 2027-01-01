using System.Linq;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter))]
    public class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] protected string doorId = "tower-front-door";
        [SerializeField] private DoorConfig config;
        [SerializeField] private bool locked;
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private float turnSpeed = 120f;
        [SerializeField] private float loudness = 5f;
        [SerializeField] private bool blockDuringActTwo;
        [SerializeField] private AudioClip rattle;
        [SerializeField] private float slamLoudness = 28f;
        [SerializeField] private BoxCollider leaf;
        [SerializeField] private Door pairedDoor;
        [SerializeField] private string unlockBeat;
        [SerializeField] protected Inventory inventory;
        [SerializeField] protected string keyId;
        [SerializeField] protected string keyName;
        [SerializeField] protected float unlockNoise = 5f;

        private bool held;
        private bool open;
        private bool defaultLocked;
        private bool initialized;
        private float angle;
        private float openTarget;
        private float autoCloseAt;
        private Quaternion closedRotation;
        private DoorSwing swing;
        private GameObject interactionTarget;
        private NavMeshObstacle obstacle;
        private NoiseEmitter noise;

        protected virtual bool StartsLocked => locked;
        protected virtual string UnlockSignal => null;
        private bool ActTwoKnocking => blockDuringActTwo && knocker && knocker.IsKnocking;
        private DoorKnocker knocker;
        private bool IsPassable => Mathf.Abs(angle) > 20f;
        private string Key => string.IsNullOrEmpty(keyId) && config ? config.keyId : keyId;
        public string Prompt => ActTwoKnocking ? "Keep the door shut · hide" : IsLocked ? (string.IsNullOrEmpty(Key) ? LockedCaption :
            $"Needs key ({(string.IsNullOrEmpty(keyName) ? config && !string.IsNullOrEmpty(config.keyName) ? config.keyName : Key : keyName)})") :
            open ? "Close door" : "Open door";
        public virtual bool RequiresHold => false;
        public bool IsLocked => locked || ActTwoKnocking;
        public bool IsOpen => open;
        public string DoorId => doorId;
        /// <summary>Something to be done to the door before it can be used as one.</summary>
        internal IInteractable Ward { get; set; }
        internal string LockedCaption { get; set; } = "Locked";
        internal Vector3 ClosedCentre { get { Initialize(); return swing?.ClosedCenter ?? transform.position; } }
        internal Vector3 ClosedFacing { get { Initialize(); return Vector3.ProjectOnPlane(swing?.ClosedNormal ?? transform.forward, Vector3.up).normalized; } }
        public float SwingAngle => angle;
        public string Obstruction => swing?.Blocker;

        protected virtual void Awake() => Initialize();

        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            defaultLocked = StartsLocked || (config && config.locked);
            locked = defaultLocked;
            closedRotation = transform.localRotation;
            noise = GetComponent<NoiseEmitter>();
            if (blockDuringActTwo) knocker = FindAnyObjectByType<DoorKnocker>();
            if (!leaf) leaf = GetComponentsInChildren<BoxCollider>().Where(c => c.enabled && !c.isTrigger)
                .OrderByDescending(c => c.bounds.size.sqrMagnitude).FirstOrDefault();
            if (!leaf) return;
            swing = new DoorSwing(this, leaf, closedRotation);
            if (Application.isPlaying) CreateInteractionTarget();
        }

        private void CreateInteractionTarget()
        {
            if (swing == null || interactionTarget) return;
            interactionTarget = new GameObject(name + " interaction");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(interactionTarget, gameObject.scene);
            interactionTarget.transform.SetPositionAndRotation(swing.ClosedCenter, swing.ClosedOrientation);
            var trigger = interactionTarget.AddComponent<BoxCollider>();
            trigger.size = swing.HalfSize * 2f + new Vector3(.18f, .05f, .12f);
            trigger.isTrigger = true;
            interactionTarget.AddComponent<DoorInteractionTarget>().Initialize(this);
            obstacle = interactionTarget.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = swing.HalfSize * 2f + new Vector3(.05f, 0f, .12f);
            CollisionLayers.SetLayer(interactionTarget, "Doors");
            UpdateCollision();
        }

        private void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= StoryBeat;
            held = false;
            if (interactionTarget) interactionTarget.SetActive(false);
        }

        private void OnEnable()
        {
            GameEvents.StoryBeatTriggered += StoryBeat;
            if (interactionTarget) interactionTarget.SetActive(true);
        }

        private void StoryBeat(StoryBeatTriggeredEvent beat)
        {
            if (!string.IsNullOrEmpty(unlockBeat) && beat.Id == unlockBeat) SetLocked(false);
        }

        private void OnDestroy()
        {
            if (interactionTarget) Destroy(interactionTarget);
        }

        public void SetLocked(bool value)
        {
            Initialize();
            if (locked == value) return;
            DoorState previous = State();
            locked = value;
            if (locked && open) TryClose(false);
            UpdateCollision();
            var current = State();
            if (current != previous) GameEvents.RaiseDoorStateChanged(new(doorId, previous, current));
        }

        private DoorState State() => IsLocked ? DoorState.Locked : open ? DoorState.Open : DoorState.Closed;

        private void Update()
        {
            if (open && (locked ||
                (config && config.autoCloseDelay > 0f && Time.time >= autoCloseAt))) TryClose(false);

            float next = Mathf.MoveTowards(angle, open ? openTarget : 0f,
                (config ? config.swingAngle / config.openTime : turnSpeed) * Time.deltaTime);
            if (Mathf.Approximately(angle, next)) return;
            if (swing != null && !swing.IsClear(angle, next, open)) return;
            ApplyAngle(next);
            if (!open && next == 0) GameEvents.RaiseAudioCue(new("door.latch", transform.position, .31f));
        }

        private void ApplyAngle(float value)
        {
            angle = value;
            transform.localRotation = closedRotation * Quaternion.Euler(0f, angle, 0f);
            UpdateCollision();
        }

        private void UpdateCollision()
        {
            if (leaf) leaf.isTrigger = IsPassable;
            if (obstacle)
            {
                obstacle.enabled = !IsPassable;
                obstacle.carving = IsLocked;
            }
        }

        public void Interact()
        {
            var player = FindAnyObjectByType<FirstPersonController>();
            InteractFrom(player ? player.transform.position : transform.position - transform.forward);
        }

        public virtual void InteractFrom(Vector3 opener)
        {
            Initialize();
            if (held) return;
            held = true;
            if (ActTwoKnocking)
            {
                Play("door.rattle", config ? config.lockedClip : rattle);
                GameEvents.RaiseFrontDoorTried();
                return;
            }
            if (locked && doorId == "cellar-door" && unlockBeat == "A2-B01")
                GameEvents.RaiseStorySignal("reserve-inspection");
            if (locked)
            {
                if (!inventory) inventory = FindAnyObjectByType<Inventory>();
                if (string.IsNullOrEmpty(Key) || !inventory || !inventory.Contains(Key))
                {
                    Play("door.rattle", config ? config.lockedClip : rattle);
                    return;
                }
                SetLocked(false);
                Emit(unlockNoise, true);
                if (!string.IsNullOrEmpty(UnlockSignal)) GameEvents.RaiseStorySignal(UnlockSignal);
            }
            bool answered = open ? TryClose(false, true) : TryOpen(opener, true);
            if (!answered && stepping == null && isActiveAndEnabled && PlayerInArc) stepping = StartCoroutine(StepClear(open));
        }

        [SerializeField, Range(.5f, 4f)] float yieldSpeed = 2.1f;
        Coroutine stepping;
        bool PlayerInArc => FindAnyObjectByType<FirstPersonController>() is { } body &&
            (swing?.Blocker == body.name || pairedDoor && pairedDoor.swing?.Blocker == body.name);

        /// <summary>A door that swings toward Daniel used to ignore him. He now gives it room, and it moves.</summary>
        System.Collections.IEnumerator StepClear(bool closing)
        {
            var body = FindAnyObjectByType<FirstPersonController>().GetComponent<CharacterController>();
            Vector3 away = body.transform.position - swing.ClosedCenter;
            away = swing.ClosedNormal * Mathf.Sign(Vector3.Dot(away, swing.ClosedNormal));
            for (float t = 0; t < .8f && open == closing && !IsLocked && body && body.enabled; t += Time.deltaTime)
            {
                body.Move((away * yieldSpeed + Vector3.down) * Time.deltaTime);
                yield return null;
                if (closing ? TryClose(false, true) : TryOpen(body.transform.position, true)) break;
                if (!PlayerInArc) break;
            }
            stepping = null;
        }

        public bool TryOpen(Vector3 opener) => TryOpen(opener, false);

        private bool TryOpen(Vector3 opener, bool playerAction)
        {
            Initialize();
            if (IsLocked) return false;
            Physics.SyncTransforms();
            if (!PlanOpen(opener, out float target)) return false;
            float pairedTarget = 0f;
            if (pairedDoor && !pairedDoor.PlanOpen(opener, out pairedTarget)) return false;
            if (!open) BeginOpen(target, playerAction);
            if (pairedDoor && !pairedDoor.open) pairedDoor.BeginOpen(pairedTarget, playerAction);
            return true;
        }

        private bool PlanOpen(Vector3 opener, out float target)
        {
            Initialize();
            target = openTarget;
            if (IsLocked) return false;
            if (open) return true;
            float maximum = config ? config.swingAngle : Mathf.Abs(openAngle);
            int direction = config && !config.swingAwayFromOpener
                ? (config.reverseSwing ^ config.hingeOnRight ? -1 : 1)
                : swing?.DirectionAwayFrom(opener) ?? (openAngle < 0f ? -1 : 1);
            if (angle != 0f) direction = angle > 0f ? 1 : -1;
            target = maximum * direction;
            if (swing == null || swing.IsClear(angle, target, true)) return true;
            if (angle != 0f || (config && !config.swingAwayFromOpener) || !swing.IsClear(0f, -target, true))
                return false;
            target = -target;
            return true;
        }

        private void BeginOpen(float target, bool playerAction)
        {
            openTarget = target;
            open = true;
            autoCloseAt = Time.time + (config ? config.openTime + config.autoCloseDelay : 0f);
            Emit(config ? config.openLoudness : loudness, playerAction);
            Play(doorId == "cellar-door" ? "door.cellar" : "door.open", config ? config.openClip : null);
            GameEvents.RaiseDoorStateChanged(new(doorId, DoorState.Closed, DoorState.Open));
        }

        private bool TryClose(bool slam, bool playerAction = false)
        {
            Physics.SyncTransforms();
            if (swing != null && !swing.IsClear(angle, 0f)) return false;
            if (pairedDoor && pairedDoor.swing != null && !pairedDoor.swing.IsClear(pairedDoor.angle, 0f)) return false;
            BeginClose(slam, playerAction);
            if (pairedDoor && pairedDoor.open) pairedDoor.BeginClose(slam, playerAction);
            return true;
        }

        private void BeginClose(bool slam, bool playerAction)
        {
            var previous = State();
            open = false;
            Emit(slam ? config ? config.slamLoudness : slamLoudness : config ? config.closeLoudness : loudness, playerAction);
            Play(slam ? "door.slam" : "door.close", config ? slam ? config.slamClip : config.closeClip : null);
            var current = State();
            if (previous != current || slam) GameEvents.RaiseDoorStateChanged(new(doorId, previous, current));
        }

        private void Emit(float value, bool playerAction)
        {
            if (noise) noise.EmitAt(noise.transform.position, value, playerAction);
        }

        private void Play(string cue, AudioClip clip)
        {
            if (clip && (!SpatialAudio.Instance || !SpatialAudio.Instance.HasClip(cue)))
            {
                var source = GetComponent<AudioSource>();
                if (source)
                {
                    SpatialAudio.Route(source, "SFX", "Door");
                    source.PlayOneShot(clip);
                    return;
                }
            }
            GameEvents.RaiseAudioCue(new(cue, transform.position, cue == "door.slam" ? 1f : .7f));
        }

        public virtual void StopInteract() => held = false;

        public void SlamForce()
        {
            Initialize();
            TryClose(true);
        }

        internal void Restore(bool? savedLock, bool savedOpen, float savedAngle)
        {
            Initialize();
            locked = savedLock ?? defaultLocked;
            open = savedOpen && !IsLocked;
            openTarget = savedAngle;
            autoCloseAt = Time.time + (config ? config.autoCloseDelay : 0f);
            held = false;
            ApplyAngle(open ? openTarget : 0f);
        }

        internal string UnlockBeat => unlockBeat;
        internal bool CanUseCheckpoint => isActiveAndEnabled;
        internal bool ExplicitlyLocked => locked;
        internal float CheckpointAngle => open ? openTarget : 0f;
    }
}
