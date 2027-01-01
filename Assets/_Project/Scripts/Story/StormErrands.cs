using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    /// <summary>Can be looked at and used although nothing bumps into it.</summary>
    interface ITriggerFocus { }

    /// <summary>The spare pin of the crank on the dresser in the keeper’s quarters.</summary>
    sealed class StormPin : MonoBehaviour, IInteractable, ITriggerFocus, IDanielInteractionPose
    {
        StormSiege owner;
        public string Prompt => "Take the pin";
        public bool RequiresHold => false;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.Reach;
        Transform IDanielInteractionPose.ViewmodelAnchor => transform;
        public void Interact() => owner.Took();
        public void StopInteract() { }

        internal static StormPin Lay(StormSiege owner, Vector3 shelf)
        {
            var thing = HarrowDressing.Ironwork("Spare crank pin", HarrowJoinery.ShearPin(), shelf + Vector3.up * .022f, Quaternion.Euler(0, 64, 0));
            thing.transform.SetParent(owner.transform, true);
            var box = thing.AddComponent<BoxCollider>();
            // Reaches out past the edge of the dresser, whose own collider is a plain box.
            thing.transform.rotation = Quaternion.identity;
            box.center = new(0, .06f, .12f);
            box.size = new(.5f, .30f, .36f);
            box.isTrigger = true;
            var light = new GameObject("Glint on the pin").AddComponent<Light>();
            light.transform.SetParent(thing.transform, false);
            light.transform.localPosition = new(.1f, .24f, .16f);
            light.type = LightType.Point;
            light.color = new(1, .72f, .42f);
            light.range = 1.3f;
            light.intensity = .55f;
            light.shadows = LightShadows.None;
            var self = thing.AddComponent<StormPin>();
            self.owner = owner;
            Show(shelf);
            return self;
        }

        internal static void LeaveOpen()
        {
            foreach (var d in FindObjectsByType<Door>())
                if (d.DoorId == "tower-floor-3-door" && !d.IsOpen) d.TryOpen(d.ClosedCentre + Vector3.ProjectOnPlane(d.ClosedCentre, Vector3.up).normalized);
        }

        // Seen from high up the stairs: a lamp by the open door, and another beside the pin.
        static void Show(Vector3 shelf)
        {
            LeaveOpen();
            if (GameObject.Find("Quarters door lamp") || FindAnyObjectByType<HarrowDressing>() is not { } keeper) return;
            Stand("Quarters door lamp", new(-.62f, shelf.y, 2.5f), Vector3.back, 2.6f, 7);
            keeper.StormLamp("Quarters shelf lamp", shelf + new Vector3(-.36f, 0, -.02f), Vector3.back, 1.5f, 4.5f);

            void Stand(string title, Vector3 over, Vector3 away, float strength, float reach)
            {
                if (Physics.Raycast(over, Vector3.down, out var rest, 2, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore))
                    keeper.StormLamp(title, rest.point, away, strength, reach);
            }
        }
    }

    /// <summary>
    /// The gallery in the storm. Each gust announces itself, then takes anyone who stands up. Crouched against the rail he holds.
    /// </summary>
    sealed class StormGale : MonoBehaviour
    {
        [SerializeField, Min(.5f)] float lull = 3.2f, rise = 1.5f, blow = 2.1f;
        [SerializeField, Min(0)] float push = 5;
        [SerializeField, Min(0)] float tire = 11;
        [SerializeField, Min(.3f)] float lashSeconds = 3;
        [SerializeField, Min(1)] float ring = 3.62f;
        [Tooltip("Degrees round from the door. Lashing one of them tears the next one loose: one further out, then one behind him. The deck is open past 160.")]
        [SerializeField] float[] bearings = { 92, 150, 62 };
        StormSiege owner;
        FirstPersonController player;
        Transform leaf, tied;
        int done;
        Vector3 doorway;
        float clock, swing, tiedSwing, nextClap;
        bool lashed, told;
        internal Transform Shutter => leaf;
        internal int Round => done;
        internal Vector3 Doorway => doorway;
        internal bool Blowing => clock > lull + rise;
        internal float LashSeconds => lashSeconds;

        internal static StormGale Rise(StormSiege owner, Vector3 door)
        {
            var self = new GameObject("Gale on the gallery").AddComponent<StormGale>();
            self.transform.SetParent(owner.transform, false);
            self.owner = owner;
            self.doorway = door;
            self.Hang();
            return self;
        }

        void Hang()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            // Most of the way round, short of the open stairwell, so there is a real walk to it and back.
            var way = Way;
            float out_ = ring;
            var mid = Vector3.up * (doorway.y + .25f);
            // The glass is measured from outside, because the lamp itself stands in the middle.
            if (Physics.Raycast(mid + way * 4.6f, -way, out var glass, 2, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore)) out_ = 4.6f - glass.distance;
            var side = Vector3.Cross(Vector3.up, way);
            leaf = HarrowDressing.Ironwork("Loose storm shutter", HarrowJoinery.StormShutter(1.15f, 1.7f), mid + way * (out_ + .05f) - side * .55f, Quaternion.LookRotation(way)).transform;
            leaf.SetParent(transform, true);
            var box = leaf.gameObject.AddComponent<BoxCollider>();
            box.center = new(.575f, 0, .05f);
            box.size = new(1.25f, 1.7f, .2f);
            box.isTrigger = true;
            leaf.gameObject.AddComponent<StormShutter>().owner = this;
        }

        Vector3 Way => Bearing(done);
        Vector3 Bearing(int round) => Quaternion.Euler(0, bearings[Mathf.Min(round, bearings.Length - 1)], 0) * Vector3.ProjectOnPlane(doorway, Vector3.up).normalized;

        bool Outside
        {
            get
            {
                if (!player) return false;
                var at = player.transform.position;
                return Mathf.Abs(at.y - (doorway.y - 1)) < 1.6f && new Vector2(at.x, at.z).magnitude > new Vector2(doorway.x, doorway.z).magnitude + .25f;
            }
        }

        internal void Lash()
        {
            if (lashed) return;
            GameEvents.RaiseAudioCue(new("door.latch", leaf.position, 1, .8f));
            if (done + 1 < bearings.Length)
            {
                if (tied) tied.rotation = Quaternion.LookRotation(Bearing(done - 1));
                tied = leaf;
                tiedSwing = swing;
                done++;
                Hang();
                swing = 70;
                GameEvents.RaiseAudioCue(new("door.rattle", leaf.position, 1, .62f));
                GameEvents.RequestDialogue(new("", done == 1 ? "(further round, another one tears loose)" : "(behind you, by the door, the last one goes)") { duration = 2.8f, always = true });
                return;
            }
            lashed = true;
            owner.Lashed();
        }

        void Update()
        {
            if (Time.deltaTime <= 0 || !leaf) return;
            bool outside = Outside;
            // The glass between is no help. It can only be tied from the gallery.
            if (!lashed && leaf.TryGetComponent<BoxCollider>(out var hold)) hold.enabled = outside;
            // While he is indoors the wind only waits, so the first gust never meets him on the sill.
            if (outside || clock > 0) clock += Time.deltaTime;
            if (clock > lull + rise + blow) { clock = outside ? .01f : 0; }
            float force = Mathf.Clamp01((clock - lull) / rise);
            var audio = SpatialAudio.Instance;
            if (audio && clock > 0) audio.Loop("ambience.squall", this, player.transform.position + Vector3.up * 2.5f, Mathf.Lerp(.15f, 1, force), Mathf.Lerp(.8f, 1.16f, force));
            if (clock > lull && !told && outside)
            {
                told = true;
                GameEvents.RequestDialogue(new("", $"(the wind is rising, get down and hold the rail: {Controls.Label("Crouch", "C")})") { duration = 3, always = true });
            }
            if (Blowing && outside && player && !lashed) Blow();
            float open = lashed ? 0 : 24 + 20 * Mathf.PerlinNoise(Time.time * 1.9f, 3) + force * 34 * Mathf.PerlinNoise(Time.time * 5.5f, 8);
            swing = Mathf.Lerp(swing, open, 1 - Mathf.Exp(-9 * Time.deltaTime));
            var way = Way;
            if (tied)
            {
                tiedSwing = Mathf.Lerp(tiedSwing, 0, 1 - Mathf.Exp(-9 * Time.deltaTime));
                tied.rotation = Quaternion.LookRotation(Bearing(done - 1)) * Quaternion.Euler(0, -tiedSwing, 0);
            }
            leaf.rotation = Quaternion.LookRotation(way) * Quaternion.Euler(0, -swing, 0);
            if (!lashed && Time.time > nextClap)
            {
                nextClap = Time.time + Random.Range(.9f, 2.4f) / (1 + force);
                GameEvents.RaiseAudioCue(new("door.rattle", leaf.position, .7f + .3f * force, .8f));
            }
        }

        void Blow()
        {
            // Round the gallery, back toward the door.
            var at = Vector3.ProjectOnPlane(player.transform.position, Vector3.up);
            var along = Vector3.Cross(Vector3.up, at.normalized);
            if (Vector3.Dot(along, doorway) < 0) along = -along;
            if (player.IsCrouching) return;
            player.Stagger(along, push * .55f);
            player.Stamina?.Spend(Mathf.Min(tire * Time.deltaTime, player.Stamina.Current), 1);
            if (Random.value < Time.deltaTime * 2.5f) player.GetComponent<CameraEffects>()?.Hit(along, .35f);
        }
    }

    sealed class StormShutter : MonoBehaviour, IInteractable, ITriggerFocus, IInteractionProgress, IDanielInteractionPose
    {
        internal StormGale owner;
        internal Vector3 Doorway => owner.Doorway;
        float held;
        public string Prompt => owner.Blowing ? "Wait for the wind to drop" : "Hold to lash the shutter";
        public bool RequiresHold => true;
        InteractionProgress? IInteractionProgress.Progress => held > 0 ? new InteractionProgress(held / owner.LashSeconds, "Lashing the shutter") : null;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.Reach;
        Transform IDanielInteractionPose.ViewmodelAnchor => transform;
        public void Interact()
        {
            held += Time.deltaTime;
            if (held < owner.LashSeconds) return;
            owner.Lash();
            foreach (var c in GetComponents<Collider>()) c.enabled = false;
            enabled = false;
        }
        // What is tied stays tied, a little.
        public void StopInteract() => held *= .5f;
    }
}
