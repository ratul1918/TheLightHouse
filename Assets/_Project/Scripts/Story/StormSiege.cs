using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// What the storm does between turns of the crank. The dead come up the gallery ladder and strike the balcony door until it is
    /// barred. The second turn shears the pin of the crank, and the spare hangs far down the dark tower with Crane in it. The
    /// third tears a shutter loose, and it has to be lashed outside on the gallery in the wind.
    /// </summary>
    [RequireComponent(typeof(CrankSiege)), DisallowMultipleComponent]
    public sealed class StormSiege : MonoBehaviour
    {
        [SerializeField, Min(.2f)] float barSeconds = 1.5f;
        [SerializeField, Min(.2f)] float liftSeconds = .9f;
        [SerializeField, Min(.2f)] float relightSeconds = 1.8f;
        [SerializeField, Min(.2f)] float fitSeconds = 1.6f;
        [Header("The spare pin")]
        [SerializeField] Vector3 dresser = new(.06f, 7.537f, -2.26f);
        [SerializeField] Vector3 foot = new(2.78f, .16f, 1.15f);
        [SerializeField, Min(0)] float headStart = 45;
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
        StormPin pin;
        StormGale gale;
        internal int ShutterRound => gale ? gale.Round : 0;
        float fitted, lastFit;
        const string Key = "storm/pin/";
        SaveSystem Save => save ? save : save = FindAnyObjectByType<SaveSystem>();
        SaveSystem save;
        int trouble;
        float nextBlow, struck = -9, leaveAt;
        int blows;
        float barredAt = -9;
        Quaternion doorRest;

        internal int Trouble => trouble;
        internal bool Barred => bar && door && door.IsLocked;
        internal Transform Target => trouble switch
        {
            1 => door ? door.transform : null,
            2 when Barred && !PinHeld => door.transform,
            2 when !PinHeld => pin ? pin.transform : null,
            3 => gale ? gale.Shutter : null,
            _ => null
        };
        internal bool PinHeld { get; private set; }
        InteractionProgress? FitReading => fitted > 0 ? new InteractionProgress(fitted / fitSeconds, "Fitting the pin") : null;
        internal InteractionProgress? FitProgress => FitReading;
        internal string Aim => trouble switch
        {
            1 => "Bar the balcony door",
            2 => PinHeld ? "Bring the pin back to the crank" : "Fetch the spare pin. Keeper’s quarters, far down the stairs, the lit door",
            _ => "Lash the three shutters outside. Go out by the balcony door"
        };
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
            if (turns == 1 && !blocked && !siege.Sheared) Bar(true);
            else if (Barred) Lift(true);
        }

        /// <summary>Before the turns are put back: was the pin already out, and had he found the other?</summary>
        internal void Recall(int turns)
        {
            string was = Save ? Save.WatchRead(Key) : "";
            siege.Sheared = turns > 1 || turns == 1 && was != "";
            PinHeld = was == "held";
            CrankStation.Broken = null;
            fitted = 0;
            if (pin) Destroy(pin.gameObject);
            if (gale) Destroy(gale.gameObject);
        }

        /// <summary>A new storm.</summary>
        internal void Forget()
        {
            if (Save) Save.WatchValue(Key, "");
            PinHeld = siege.Sheared = false;
            CrankStation.Broken = null;
        }

        void Shear()
        {
            CrankStation.Broken = this;
            if (Save) Save.WatchValue(Key, PinHeld ? "held" : "out");
            GameEvents.RaiseAudioCue(new("device.fuse.fault", transform.position, 1));
            if (!PinHeld) pin = StormPin.Lay(this, dresser);
            // The handle has been heard all the way down. He starts from the bottom, and the pin is above him.
            var crane = FindAnyObjectByType<StalkerAI>();
            var eye = Camera.main;
            if (crane && eye && !(Vector3.Dot(eye.transform.forward, (crane.transform.position - eye.transform.position).normalized) > .3f &&
                Vector3.Distance(crane.transform.position, eye.transform.position) < 9)) crane.SendBelow(foot, headStart);
            if (!pin && !PinHeld) { Settle(); return; }
        }

        internal void Took()
        {
            PinHeld = true;
            if (Save) { Save.WatchValue(Key, "held"); Save.CommitSiege(); }
            var at = pin.transform.position;
            GameEvents.RaiseAudioCue(new("device.lock.denied", at, .9f));
            GameEvents.RequestDialogue(new("", "(the plates ring on the dresser, something below stops to listen)") { duration = 3.2f });
            FindAnyObjectByType<StalkerAI>()?.Draw(at + Vector3.down * 1.1f);
            Destroy(pin.gameObject);
        }

        internal void Fit()
        {
            if (!PinHeld) return;
            if (Time.time - lastFit > .2f) fitted = 0;
            lastFit = Time.time;
            fitted += Time.deltaTime;
            if (fitted < fitSeconds) return;
            GameEvents.RaiseAudioCue(new("device.fuse.seat", transform.position, 1));
            Settle();
        }

        void Settle()
        {
            fitted = 0;
            PinHeld = false;
            if (Save) Save.WatchValue(Key, "in");
            CrankStation.Broken = null;
            Resolve();
        }

        internal void Lashed()
        {
            // Whatever climbed after him has had time to reach the door.
            var walker = FindAnyObjectByType<FirstPersonController>();
            if (shore && walker) shore.Send(walker.transform, new(5, 14), 1.25f, 24);
            Resolve();
        }

        void Begin(int which)
        {
            if (which == 1 && !door) { siege.ResolveInterruption(); return; }
            trouble = which;
            blows = 0;
            nextBlow = Time.time + .15f;
            MiniGameScreen.CancelCampaign(true);
            CrankStation.LetGo();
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
                Shear();
                GameEvents.RequestDialogue(new("Daniel", "The pin is gone. There is a spare in the keeper’s quarters.") { duration = 3.6f });
            }
            else if (which == 3)
            {
                Unwatch();
                if (Barred) Lift(true);
                gale = StormGale.Rise(this, DoorCentre);
                GameEvents.RequestDialogue(new("Daniel", "A shutter has torn loose. It is over the glass.") { duration = 3.4f });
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
            door.Ward = new DoorBar(this);
            barredAt = Time.time;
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
            if (silent) return;
            GameEvents.RaiseAudioCue(new("door.latch", door.transform.position, .9f, .85f));
            // Whoever dies on the stairs after this finds the way down still open.
            if (!Loading && Save) Save.CommitSiege();
        }

        /// <summary>The doors have been put back from a save, which knows the lock but not the bar that made it.</summary>
        internal void Reseat()
        {
            if (!door) return;
            bool stands = trouble == 2 || trouble == 0 && siege.TurnsDone == 1 && !siege.Sheared;
            if (door.IsLocked && !stands) { Lift(true); if (trouble == 1) door.Ward = new DoorBar(this); }
            else if (door.IsLocked && !bar || bar && !door.IsLocked && trouble == 0 && stands) Bar(true);
            else if (bar && !door.IsLocked) Lift(true);
            if (pin) StormPin.LeaveOpen();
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
            relit = true;
        }

        void Resolve()
        {
            trouble = 0;
            siege.ResolveInterruption();
            FindAnyObjectByType<SaveSystem>()?.CommitSiege();
        }

        void Update()
        {
            // The dark on the stairs is his to keep or to end. Nothing waits for it.
            if (trouble == 2 && !relit && (!lamp || !lamp.Dark))
            {
                if (!lamp) lamp = HarrowStairwell.Landing?.Reach(this);
                if (lamp)
                {
                    lamp.Light(false);
                    GameEvents.RaiseAudioCue(new("device.fuse.fault", lamp.transform.position, .8f));
                }
                else relit = true;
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

        bool shaking, relit;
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
                // The hand that has just dropped it is still on it.
                if (owner.trouble == 0 && (!owner.Barred || Time.time - owner.barredAt < 2.5f)) return;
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
