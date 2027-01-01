using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace TheLightHouse
{
    /// <summary>
    /// One lamp and two men. Before the dawn can come, Daniel turns the beam on his father in the yard or on
    /// the door behind him. If he turns it on neither, Crane settles it himself.
    /// </summary>
    public sealed class KeeperChoice : MonoBehaviour
    {
        internal enum Fate { Open, CraneLives, DoorHeld, CraneChose }

        const string Key = "finale/choice/";
        internal static KeeperChoice Current { get; private set; }
        internal static bool Choosing => Current && Current.choosing;
        /// <summary>The dawn waits for this.</summary>
        internal static bool Pending => Current && (Current.choosing || Current.busy);
        internal static Fate Result => Current ? Current.fate : Fate.Open;
        internal static bool CraneGone => Result is Fate.DoorHeld or Fate.CraneChose;

        [SerializeField, Min(.5f)] float holdSeconds = 5;
        [SerializeField, Min(1)] float patience = 20;
        [SerializeField, Range(2, 30)] float aimAngle = 9;
        [SerializeField, Min(1)] float beamTurn = 70;
        [SerializeField, Min(0)] float breachDelay = 2.4f;
        [SerializeField, Min(1)] float lastSeconds = 7;
        [SerializeField] Vector3 yard = new(-3, 0, -27);
        [Tooltip("The gallery floor hides the yard from the crank. The choice shows him from this place on the tower.")]
        [SerializeField] Vector3 rail = new(-1.1f, 14.5f, -6.2f);
        [SerializeField, Range(4, 40)] float railView = 12;
        [SerializeField, Min(0)] float moonlight = 60;

        FirstPersonController player;
        PlayerHealthState health;
        Camera eye;
        CraneFinale crane;
        DrownedManager shore;
        FinaleDirector watch;
        SaveSystem save;
        Door door;
        Fate fate;
        bool choosing, busy, asked;
        float left, onCrane, onDoor, nextBlow;
        CanvasGroup view;
        Text heading, clock;
        Mark craneMark, doorMark;
        Camera far;
        RenderTexture picture;
        RectTransform spyglass;
        Light moon;

        internal float Left => left;
        internal float Held => Mathf.Max(onCrane, onDoor) / holdSeconds;
        internal Vector3 CranePoint => crane ? crane.transform.position + Vector3.up * 1.2f : yard;
        internal Vector3 DoorPoint => door ? door.ClosedCentre : Vector3.up * 27.6f;

        sealed class Mark
        {
            internal RectTransform place;
            internal Image fill;
            internal Text name;
        }

        internal static void Begin(GameObject host, int act)
        {
            if (act == 5 && !DeviceShowcase.Active) { host.AddComponent<KeeperChoice>(); host.AddComponent<FinaleSiege>(); }
        }

        void Awake() => Current = this;

        void OnEnable()
        {
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.PlayerRespawned += Again;
        }

        void OnDisable()
        {
            GameEvents.StoryBeatTriggered -= Beat;
            GameEvents.PlayerRespawned -= Again;
            LampBeamVisual.Aim = null;
            if (Current == this) Current = null;
            Shut();
        }

        // He stands under the edge of the gallery, so his marker carries a picture of him.
        void Watch()
        {
            Shut();
            if (!crane || !eye) return;
            picture = new RenderTexture(512, 320, 24, RenderTextureFormat.DefaultHDR) { name = "Crane from the rail" };
            far = new GameObject("Crane from the rail").AddComponent<Camera>();
            far.transform.SetParent(transform, false);
            far.CopyFrom(eye);
            far.fieldOfView = railView;
            far.nearClipPlane = .3f;
            far.targetTexture = picture;
            far.cullingMask &= ~LayerMask.GetMask("Viewmodel", "UI");
            var own = eye.GetUniversalAdditionalCameraData();
            var extra = far.GetUniversalAdditionalCameraData();
            extra.renderPostProcessing = own.renderPostProcessing;
            extra.volumeLayerMask = own.volumeLayerMask;
            extra.volumeTrigger = eye.transform;
            // Enough to know him by before the lamp finds him.
            moon = new GameObject("Moon on the yard").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.type = LightType.Point;
            moon.range = 9;
            moon.intensity = moonlight;
            moon.color = new(.62f, .76f, 1);
            moon.shadows = LightShadows.None;
            Follow();
            spyglass.GetComponentInChildren<RawImage>().texture = picture;
            spyglass.gameObject.SetActive(true);
        }

        void Follow()
        {
            if (!far) return;
            far.transform.position = rail;
            moon.transform.position = CranePoint + Vector3.up * 1.2f + (rail - CranePoint).normalized * 3.4f;
            far.transform.rotation = Quaternion.LookRotation(CranePoint - Vector3.up * .15f - rail);
        }

        void Shut()
        {
            if (spyglass) spyglass.gameObject.SetActive(false);
            if (far) Destroy(far.gameObject);
            if (moon) Destroy(moon.gameObject);
            if (picture) { picture.Release(); Destroy(picture); }
            far = null;
            picture = null;
        }

        IEnumerator Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            crane = FindAnyObjectByType<CraneFinale>();
            shore = FindAnyObjectByType<DrownedManager>();
            watch = FindAnyObjectByType<FinaleDirector>();
            save = FindAnyObjectByType<SaveSystem>();
            if (!player || !watch) { enabled = false; yield break; }
            health = player.GetComponent<PlayerHealthState>();
            eye = player.GetComponentInChildren<Camera>();
            foreach (var d in FindObjectsByType<Door>()) if (d.name == "Lantern Balcony Door") door = d;
            // The checkpoint is put back during the first frames.
            yield return null;
            yield return null;
            Recall();
        }

        void Recall()
        {
            fate = save ? save.WatchRead(Key) switch { "crane" => Fate.CraneLives, "door" => Fate.DoorHeld, "none" => Fate.CraneChose, _ => Fate.Open } : Fate.Open;
            asked = fate != Fate.Open || watch.CurrentPhase == FinalePhase.Escape;
            if (CraneGone && crane && watch.CurrentPhase is FinalePhase.DawnCountdown or FinalePhase.Escape) crane.gameObject.SetActive(false);
        }

        void Beat(StoryBeatTriggeredEvent e)
        {
            // A new finale, even in a save that has seen one before.
            if (e.Id != "A5-B01") return;
            if (save) save.WatchValue(Key, "");
            fate = Fate.Open;
            asked = false;
        }

        void Again()
        {
            StopAllCoroutines();
            choosing = busy = false;
            LampBeamVisual.Aim = null;
            if (crane) crane.StandDown();
            if (view) view.alpha = 0;
            Shut();
            Recall();
        }

        void Update()
        {
            if (Time.deltaTime <= 0 || watch.CurrentPhase != FinalePhase.DawnCountdown || CourtyardIntervention.Showing) return;
            if (!asked && !busy && !health.IsCaught && !health.IsRecoveringFromCheckpoint && !(DrownedGrasp.Current is { } hand && (hand.Holding || hand.Reaching))) Ask();
            if (!choosing) return;
            if (health.IsCaught) { Drop(); return; }
            var sight = eye.transform;
            float toCrane = Off(sight, CranePoint), toDoor = Off(sight, DoorPoint);
            bool crn = toCrane < aimAngle && toCrane <= toDoor, dor = !crn && toDoor < aimAngle * 1.6f;
            LampBeamVisual.Aim = crn ? CranePoint : dor ? DoorPoint + Vector3.ProjectOnPlane(DoorPoint, Vector3.up).normalized * 12 + Vector3.down * 2 :
                sight.position + sight.forward * 60;
            LampBeamVisual.AimSpeed = beamTurn;
            bool lit = LampBeamVisual.AimError < 4;
            onCrane = Mathf.MoveTowards(onCrane, crn ? holdSeconds : 0, crn && !lit ? 0 : Time.deltaTime * (crn ? 1 : .6f));
            onDoor = Mathf.MoveTowards(onDoor, dor ? holdSeconds : 0, dor && !lit ? 0 : Time.deltaTime * (dor ? 1 : .6f));
            // Light already on one of them is an answer being given, so the clock lets it finish.
            if (!(lit && (crn || dor))) left -= Time.deltaTime;
            if (Time.time > nextBlow && door)
            {
                nextBlow = Time.time + Random.Range(1.6f, 2.8f);
                GameEvents.RaiseAudioCue(new("drowned.pound", door.ClosedCentre, dor && lit ? .35f : .85f));
            }
            Show(crn, dor);
            if (onCrane >= holdSeconds) Settle(Fate.CraneLives);
            else if (onDoor >= holdSeconds) Settle(Fate.DoorHeld);
            else if (left <= 0) Settle(Fate.CraneChose);
        }

        static float Off(Transform sight, Vector3 at) => Vector3.Angle(sight.forward, at - sight.position);

        void Ask()
        {
            asked = choosing = true;
            left = patience;
            onCrane = onDoor = 0;
            MiniGameScreen.CancelCampaign(true);
            CrankStation.LetGo();
            if (door) door.SlamForce();
            if (crane) crane.StandAt(yard);
            GameEvents.RequestDialogue(new("Thomas Crane", "One lamp, boy. They are on me and they are on your stairs. Turn it where you will.") { duration = 5.2f, always = true });
            Build();
            Watch();
        }

        void Drop()
        {
            choosing = asked = false;
            LampBeamVisual.Aim = null;
            if (view) view.alpha = 0;
            Shut();
        }

        void Settle(Fate result)
        {
            fate = result;
            choosing = false;
            busy = true;
            if (save)
            {
                save.WatchValue(Key, result switch { Fate.CraneLives => "crane", Fate.DoorHeld => "door", _ => "none" });
                save.CommitFinale();
            }
            StartCoroutine(result == Fate.CraneLives ? Inside() : Under());
        }

        // The light is on the yard, so the stairs are dark.
        IEnumerator Inside()
        {
            GameEvents.RequestDialogue(new("Thomas Crane", "Not me. The door, Daniel!") { duration = 3, always = true });
            yield return Fade(0, .5f);
            float until = Time.time + breachDelay;
            while (Time.time < until) yield return null;
            LampBeamVisual.Aim = null;
            if (door)
            {
                door.SetLocked(false);
                door.TryOpen(door.ClosedCentre + Vector3.ProjectOnPlane(door.ClosedCentre, Vector3.up).normalized);
                GameEvents.RaiseAudioCue(new("drowned.pound", door.ClosedCentre, 1));
            }
            GameEvents.RequestDialogue(new("", "(the balcony door gives, they are inside)") { duration = 3, always = true });
            player.GetComponent<CameraEffects>()?.Hit(Vector3.back, .5f);
            if (shore && Resources.Load<NishiSettings>("NishiCalls") is { } manner) shore.Summon(player.transform, manner);
            if (crane) crane.StandDown();
            busy = false;
        }

        // The stairs are lit, or nothing is. Either way the yard is dark and he is in it.
        IEnumerator Under()
        {
            bool chose = fate == Fate.CraneChose;
            GameEvents.RequestDialogue(new("Thomas Crane", chose ? "Then I will choose it for you. Keep the light, son." : "Good lad. Hold it there. Do not look down.") { duration = 4.2f, always = true });
            yield return Fade(0, .5f);
            for (float t = 0; t < 1.6f; t += Time.deltaTime) yield return null;
            var story = player.GetComponent<CinematicView>();
            player.LockControls(this, true);
            if (story) { story.Begin(this); yield return story.MoveLids(this, true, .25f); }
            CourtyardIntervention shot = null;
            if (crane && crane.isActiveAndEnabled)
            {
                crane.WalkUnder(shore);
                shot = crane.gameObject.AddComponent<CourtyardIntervention>();
                shot.Unattended = true;
                shot.Follow(crane, shore ? shore.FinaleRoster : System.Array.Empty<DrownedFigure>());
            }
            yield return null;
            if (story) yield return story.MoveLids(this, false, .4f);
            for (float t = 0; t < lastSeconds && !(story && story.Skipped); t += Time.deltaTime) yield return null;
            if (crane && shore && System.Array.Find(shore.FinaleRoster, f => f && f.Presentation) is { } voice)
                GameEvents.RaiseAudioCue(new("drowned.moan" + voice.Presentation.Voice, crane.transform.position + Vector3.up, .9f));
            if (story) yield return story.MoveLids(this, true, .9f);
            if (shot) Destroy(shot);
            yield return null;
            if (crane) crane.gameObject.SetActive(false);
            for (float t = 0; t < .8f; t += Time.deltaTime) yield return null;
            LampBeamVisual.Aim = null;
            if (story) { yield return story.MoveLids(this, false, .6f); story.End(this); }
            player.UnlockControls(this);
            GameEvents.RequestDialogue(new("Daniel", chose ? "I had the light in my hands. I did nothing with it." : "The door is quiet. So is the yard.") { duration = 4 });
            busy = false;
        }

        IEnumerator Fade(float to, float seconds)
        {
            if (!view) yield break;
            float from = view.alpha;
            for (float t = 0; t < seconds; t += Time.deltaTime) { view.alpha = Mathf.Lerp(from, to, t / seconds); yield return null; }
            view.alpha = to;
            if (to <= 0) Shut();
        }

        void Build()
        {
            if (view) { view.alpha = 0; return; }
            var canvas = DeviceSkin.Canvas(transform, "Keeper choice", 36);
            foreach (var ray in canvas.GetComponents<GraphicRaycaster>()) ray.enabled = false;
            view = canvas.gameObject.AddComponent<CanvasGroup>();
            view.alpha = 0;
            view.blocksRaycasts = view.interactable = false;
            var plate = DeviceSkin.Rect(canvas, "Plate", new(.27f, .79f), new(.73f, .90f));
            DeviceSkin.Plate(plate, new Color(.03f, .06f, .07f, .82f), false, true);
            heading = DeviceSkin.Label(DeviceSkin.Rect(plate, "Heading", new(.04f, .46f), new(.96f, .94f)), "Light Crane, or light the door", 24, DeviceSkin.Bone, TextAnchor.MiddleCenter, true);
            clock = DeviceSkin.Label(DeviceSkin.Rect(plate, "Clock", new(.04f, .08f), new(.96f, .46f)), "", 17, DeviceSkin.Brass, TextAnchor.MiddleCenter);
            craneMark = Marker(canvas, "CRANE");
            spyglass = DeviceSkin.Rect(canvas, "From the rail", new(.985f, .755f), new(.985f, .755f));
            spyglass.pivot = Vector2.one;
            spyglass.sizeDelta = new(330, 208);
            spyglass.anchoredPosition = Vector2.zero;
            DeviceSkin.Plate(spyglass, DeviceSkin.Brass * new Color(.55f, .55f, .55f, 1), false, true);
            DeviceSkin.Rect(spyglass, "Picture", new(.012f, .02f), new(.988f, .98f)).gameObject.AddComponent<RawImage>().raycastTarget = false;
            doorMark = Marker(canvas, "THE DOOR");
        }

        static Mark Marker(RectTransform canvas, string label)
        {
            var place = DeviceSkin.Rect(canvas, label, new(.5f, .5f), new(.5f, .5f));
            place.sizeDelta = new(150, 46);
            DeviceSkin.Plate(place, new Color(.03f, .06f, .07f, .78f), false, true);
            var name = DeviceSkin.Label(DeviceSkin.Rect(place, "Name", new(.04f, .3f), new(.96f, .96f)), label, 17, DeviceSkin.Bone, TextAnchor.MiddleCenter);
            var track = DeviceSkin.Rect(place, "Track", new(.08f, .13f), new(.92f, .25f));
            DeviceSkin.Plate(track, new Color(1, 1, 1, .14f));
            var bar = DeviceSkin.Rect(track, "Held", Vector2.zero, new(0, 1));
            return new Mark { place = place, name = name, fill = DeviceSkin.Plate(bar, DeviceSkin.Brass) };
        }

        void Show(bool crn, bool dor)
        {
            view.alpha = Mathf.MoveTowards(view.alpha, 1, Time.deltaTime * 3);
            clock.text = crn || dor ? "Hold it there" : $"Look at one of them and keep looking  ·  {Mathf.CeilToInt(left)}";
            Follow();
            Put(craneMark, CranePoint + Vector3.up * 1.3f, onCrane / holdSeconds, crn);
            Put(doorMark, DoorPoint + Vector3.up * .9f, onDoor / holdSeconds, dor);
        }

        // Kept on the screen, so the one behind him can still be found.
        void Put(Mark mark, Vector3 at, float amount, bool on, float side = .08f, float low = .14f)
        {
            var local = eye.transform.InverseTransformPoint(at);
            var p = eye.WorldToViewportPoint(at);
            if (local.z < .1f) p = new(local.x < 0 ? side : 1 - side, .5f, 1);
            var point = new Vector2(Mathf.Clamp(p.x, side, 1 - side), Mathf.Clamp(p.y, low, .74f));
            mark.place.anchorMin = mark.place.anchorMax = point;
            mark.place.anchoredPosition = Vector2.zero;
            ((RectTransform)mark.fill.transform).anchorMax = new(Mathf.Clamp01(amount), 1);
            mark.name.color = on ? DeviceSkin.Brass : DeviceSkin.Bone;
        }
    }
}
