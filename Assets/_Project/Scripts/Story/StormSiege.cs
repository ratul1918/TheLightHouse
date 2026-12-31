using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// What the storm does between turns of the crank. The dead come up the gallery ladder and strike the balcony door until it is
    /// barred, then the lamp on the landing below goes out and has to be lit again.
    /// </summary>
    [RequireComponent(typeof(CrankSiege)), DisallowMultipleComponent]
    public sealed class StormSiege : MonoBehaviour
    {
        [SerializeField, Min(.2f)] float barSeconds = 1.5f;
        [SerializeField, Min(.2f)] float liftSeconds = .9f;
        [SerializeField, Min(.2f)] float relightSeconds = 1.8f;
        [SerializeField] Vector2 blowGap = new(.7f, 1.9f);
        [SerializeField, Range(0, 4)] float doorShake = 1.3f;
        [SerializeField, Range(0, 1)] float blowGain = 1f;

        CrankSiege siege;
        DrownedManager shore;
        Door door;
        GameObject bar;
        Transform caller;
        ShallowsPresentation body;
        SiegeLamp lamp;
        int trouble;
        float nextBlow, struck = -9, leaveAt;
        int blows;
        Quaternion doorRest;

        internal int Trouble => trouble;
        internal bool Barred => bar && door && door.IsLocked;
        internal Transform Target => door && (trouble == 1 || trouble == 2 && Barred) ? door.transform : trouble == 2 && lamp ? lamp.transform : null;
        internal float BarSeconds => barSeconds;
        internal float RelightSeconds => relightSeconds;

        void Awake()
        {
            siege = GetComponent<CrankSiege>();
            shore = FindAnyObjectByType<DrownedManager>();
            foreach (var d in FindObjectsByType<Door>()) if (d.name == "Lantern Balcony Door") door = d;
            siege.onInterrupted.AddListener(Begin);
            siege.onNoiseChanged.AddListener(Noise);
        }

        void Noise(bool turning) { if (shore) shore.CallThem(turning); }

        /// <summary>A checkpoint is being put back. The doors are not yet as they were, so nothing may be saved.</summary>
        internal bool Loading { get; set; }

        internal void Resume(int turns, bool blocked)
        {
            if (!blocked) trouble = 0;
            // The stairs lie behind this door, so the bar only stays on until he has to go down for the lamp.
            if (turns == 1 && !blocked || turns > 1 && blocked) Bar(true);
            else if (Barred) Lift(true);
        }

        void Begin(int which)
        {
            if (which == 1 && !door) { siege.ResolveInterruption(); return; }
            trouble = which;
            blows = 0;
            nextBlow = Time.time + .15f;
            MiniGameScreen.CancelCampaign(true);
            if (which == 1)
            {
                door.SlamForce();
                door.Ward = new DoorBar(this);
                Raise();
                GameEvents.RequestDialogue(new("", "(something strikes the balcony door)") { duration = 2.4f });
            }
            else if (which == 2)
            {
                Unwatch();
                if (Barred) door.Ward = new DoorBar(this);
                GameEvents.RequestDialogue(new("", "(glass ticks on the stairs, a lamp goes out)") { duration = 2.6f });
            }
            if (!Loading) FindAnyObjectByType<SaveSystem>()?.CommitSiege();
        }

        /// <summary>One of them stands on the gallery, seen through the glass. It has a body and no brain: it cannot come in.</summary>
        void Raise()
        {
            if (caller || !shore || shore.FinaleRoster == null || shore.FinaleRoster.Length == 0) return;
            DrownedFigure source = null;
            foreach (var f in shore.FinaleRoster) if (f && f.Presentation) { source = f; break; }
            if (!source) return;
            caller = new GameObject("Drowned at the gallery door").transform;
            caller.gameObject.SetActive(false);
            Vector3 outward = -Inward;
            var at = DoorCentre + outward * .62f;
            if (Physics.Raycast(at, Vector3.down, out var floor, 2.4f, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore)) at.y = floor.point.y;
            caller.SetPositionAndRotation(at, Quaternion.LookRotation(-outward));
            var own = source.Presentation;
            body = Instantiate(own, caller);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.identity;
            caller.gameObject.SetActive(true);
            if (!body.Initialize("gallery-3")) { Destroy(caller.gameObject); caller = null; body = null; return; }
            body.BeginPassage();
            body.SetFullDetail(true);
        }

        // The leaf may be standing open when this starts, so everything is measured from the closed door.
        Vector3 DoorCentre => door.ClosedCentre;
        // The tower's axis runs through the origin, so indoors is always toward it.
        Vector3 Inward => Vector3.Dot(door.ClosedFacing, DoorCentre) > 0 ? -door.ClosedFacing : door.ClosedFacing;

        internal void Bar(bool silent = false)
        {
            if (!door) return;
            door.Ward = trouble == 2 ? new DoorBar(this) : null;
            door.SetLocked(true);
            door.LockedCaption = "Barred";
            if (!bar)
            {
                bar = HarrowDressing.DoorBar(DoorCentre + Vector3.up * .08f, Inward, 1.0f);
                bar.transform.SetParent(transform, true);
            }
            if (silent) return;
            GameEvents.RaiseAudioCue(new("door.latch", door.transform.position, .9f));
            // It tries twice more, then listens, then goes.
            blows = -2;
            nextBlow = Time.time + .8f;
            leaveAt = Time.time + 6.5f;
            Resolve();
        }

        void Lift(bool silent = false)
        {
            door.Ward = null;
            door.LockedCaption = "Locked";
            door.SetLocked(false);
            if (bar) Destroy(bar);
            bar = null;
            blows = 0;
            if (!silent) GameEvents.RaiseAudioCue(new("door.latch", door.transform.position, .9f, .85f));
        }

        void Unwatch()
        {
            if (caller) Destroy(caller.gameObject);
            caller = null;
            body = null;
        }

        internal void Relit()
        {
            if (lamp) lamp.Light(true);
            GameEvents.RaiseAudioCue(new("device.ignite", lamp ? lamp.transform.position : transform.position, .7f));
            Resolve();
        }

        void Resolve()
        {
            trouble = 0;
            siege.ResolveInterruption();
            FindAnyObjectByType<SaveSystem>()?.CommitSiege();
        }

        void Update()
        {
            if (trouble == 2 && (!lamp || !lamp.Dark))
            {
                if (!lamp) lamp = HarrowStairwell.Landing?.Reach(this);
                if (lamp)
                {
                    lamp.Light(false);
                    GameEvents.RaiseAudioCue(new("device.fuse.fault", lamp.transform.position, .8f));
                }
                else { trouble = 0; siege.ResolveInterruption(); }
            }
            bool striking = door && (trouble == 1 || blows < 0);
            if (striking && Time.time >= nextBlow)
            {
                if (blows < 0) blows++; else if (trouble == 1) blows++;
                nextBlow = Time.time + (blows % 4 == 0 ? blowGap.y : blowGap.x) * Random.Range(.85f, 1.2f);
                struck = Time.time;
                bool scratch = blows > 0 && blows % 5 == 0;
                GameEvents.RaiseAudioCue(new(scratch ? "drowned.scratch" : "drowned.pound", DoorCentre, blowGain));
            }
            if (body)
            {
                body.MovePassage(caller.forward, Vector3.zero, 0, false, true);
                if (leaveAt > 0 && Time.time > leaveAt && !Watched()) Unwatch();
            }
        }

        bool Watched()
        {
            var eye = Camera.main;
            return eye && Vector3.Dot(eye.transform.forward, (caller.position + Vector3.up - eye.transform.position).normalized) > .5f &&
                eye.transform.position.y > caller.position.y - 1;
        }

        bool shaking;
        void LateUpdate()
        {
            if (!door) return;
            float age = Time.time - struck;
            if (age < .45f && !door.IsOpen && door.SwingAngle == 0)
            {
                if (!shaking) { doorRest = door.transform.localRotation; shaking = true; }
                door.transform.localRotation = doorRest * Quaternion.Euler(0, doorShake * Mathf.Exp(-age * 9) * Mathf.Sin(age * 62), 0);
            }
            else if (shaking)
            {
                shaking = false;
                if (door.SwingAngle == 0) door.transform.localRotation = doorRest;
            }
        }

        void OnDisable() { if (shore) shore.CallThem(false); }

        sealed class DoorBar : IInteractable, IInteractionProgress
        {
            readonly StormSiege owner;
            float held;
            internal DoorBar(StormSiege siege) => owner = siege;
            public string Prompt => owner.Barred ? "Hold to lift the bar" : "Hold to bar the door";
            public bool RequiresHold => true;
            float Need => owner.Barred ? owner.liftSeconds : owner.barSeconds;
            InteractionProgress? IInteractionProgress.Progress => held > 0 ? new InteractionProgress(held / Need, owner.Barred ? "Lifting the bar" : "Barring the door") : null;
            public void Interact()
            {
                if (owner.trouble == 0) return;
                held += Time.deltaTime;
                if (held < Need) return;
                held = 0;
                if (owner.Barred) owner.Lift(); else owner.Bar();
            }
            public void StopInteract() => held = 0;
        }
    }

    /// <summary>The landing lamp nearest the lantern room, while it waits to be lit.</summary>
    sealed class SiegeLamp : MonoBehaviour, IInteractable, IInteractionProgress, IDanielInteractionPose
    {
        internal StormSiege owner;
        internal System.Action<bool> flame;
        float held;
        internal bool Dark { get; private set; }
        internal void Light(bool on)
        {
            Dark = !on;
            held = 0;
            flame(on);
            foreach (var c in GetComponents<Collider>()) c.enabled = !on;
        }
        public string Prompt => "Hold to light the lamp";
        public bool RequiresHold => true;
        InteractionProgress? IInteractionProgress.Progress => held > 0 ? new InteractionProgress(held / owner.RelightSeconds, "Lighting the lamp") : null;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.Reach;
        Transform IDanielInteractionPose.ViewmodelAnchor => transform;
        public void Interact()
        {
            if (!Dark) return;
            held += Time.deltaTime;
            if (held >= owner.RelightSeconds) owner.Relit();
        }
        public void StopInteract() => held = 0;
    }
}
