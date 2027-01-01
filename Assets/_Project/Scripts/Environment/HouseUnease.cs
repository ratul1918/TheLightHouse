using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    /// <summary>
    /// Changes the house while nobody is looking, and lets a figure stand at the
    /// edge of sight. Presentation only. It raises no AI noise, moves no collider
    /// and spends no fuel or progress.
    /// </summary>
    public sealed class HouseUnease : MonoBehaviour
    {
        [SerializeField] Vector2 firstCalm = new(38, 60);
        [SerializeField] Vector2 calm = new(75, 135);
        [SerializeField, Min(1)] float threatRadius = 11;
        [SerializeField, Min(1)] float sailorRadius = 6.5f;
        [SerializeField, Min(1)] float noticeRadius = 4.5f;
        [SerializeField, Min(1)] float heardWithin = 15;
        [SerializeField, Min(.2f)] float glimpseSeconds = 1.7f;
        [SerializeField] float crumbSpacing = .42f;
        [SerializeField] Vector2 onlookerFrom = new(26, 52);
        [Tooltip("Seconds he can stand about before something listens, and how much later it comes.")]
        [SerializeField, Min(5)] float linger = 55, visitAfter = 14;
        [SerializeField, Min(.5f)] float lingerRadius = 3;

        // Each change happens once in a run, whatever is loaded or retried.
        static readonly HashSet<string> spent = new();

        internal static HouseUnease Current { get; private set; }
        internal string Last { get; private set; } = "";
        internal bool Quiet => Blocked;

        sealed class Change
        {
            internal string id, cue;
            internal Vector3 place;
            internal float radius = .6f;
            internal bool noticed;
            internal System.Func<bool> apply;
        }

        readonly List<Change> changes = new();
        readonly List<Vector3> crumbs = new();
        readonly RaycastHit[] hits = new RaycastHit[8];
        readonly Plane[] planes = new Plane[6];
        FirstPersonController player;
        PlayerHealthState health;
        Camera eye;
        FPVFlashlightHandsController torch;
        StalkerAI crane;
        DrownedManager shore;
        StormController storm;
        FinaleDirector finale;
        UneaseAssets assets;
        int act;
        float next, troubledUntil;
        Transform figure;
        Mesh figureMesh;
        Material[] figureSkin;
        float figureHeight, glimpseUntil, regarded;
        bool atWindow;
        Transform trail;
        float trailUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            spent.Clear();
            SceneManager.sceneLoaded -= Enter;
            SceneManager.sceneLoaded += Enter;
        }

        static void Enter(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            if (scene.name == "Act1") spent.Clear();
            if (scene.name is not ("Act1" or "Act2" or "Act3" or "Act4" or "Act5")) return;
            var root = new GameObject("House unease");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<HouseUnease>();
        }

        void Awake()
        {
            Current = this;
            act = gameObject.scene.name[3] - '0';
            assets = Resources.Load<UneaseAssets>("UneaseAssets");
        }

        void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            if (!player || !assets) { enabled = false; return; }
            health = player.GetComponent<PlayerHealthState>();
            eye = player.GetComponentInChildren<Camera>();
            torch = player.GetComponentInChildren<FPVFlashlightHandsController>(true);
            crane = FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            shore = FindAnyObjectByType<DrownedManager>();
            storm = FindAnyObjectByType<StormController>();
            finale = FindAnyObjectByType<FinaleDirector>();
            sailors = FindObjectsByType<DrownedFigure>();
            CopyFigure();
            Prepare();
            next = Time.time + Random.Range(firstCalm.x, firstCalm.y);
            stillAt = player.transform.position;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (figureMesh) Destroy(figureMesh);
        }

        bool Harder => DeadReckoning.Active;

        void Prepare()
        {
            var dining = new Vector3(-11, 0, -7.45f);
            var chair = FindObjectsByType<MeshRenderer>().Where(r => r.name.StartsWith("painted_wooden_chair") && r.enabled &&
                    (r.bounds.center - dining).sqrMagnitude < 4)
                .Select(r => r.transform.parent).FirstOrDefault(t => t && t.name.StartsWith("painted_wooden_chair") && Loose(t));
            if (chair)
            {
                // Act IV finds it in the doorway. Before that it only turns.
                Add("chair-" + (act >= 4 ? "door" : "turned"), chair.position + Vector3.up * .8f, "door.creak.02", () =>
                {
                    var from = chair.position;
                    var place = act >= 4 && Open(new(-9.2f, .15f, -6f)) ? new Vector3(-9.2f, from.y, -6f) : from;
                    var away = Vector3.ProjectOnPlane(player.transform.position - place, Vector3.up);
                    if (away.sqrMagnitude < .1f) return false;
                    // It starts out facing the table to its east.
                    chair.rotation = Quaternion.FromToRotation(Vector3.right, away.normalized) * chair.rotation;
                    chair.position = place;
                    return true;
                });
            }

            var photo = FindAnyObjectByType<FamilyPhoto>();
            var room = GameObject.Find("Keeper Bedroom Quarters Furnishings");
            var print = room ? room.transform.Find("Family Photo Print") : null;
            // The quarters are safe until the storm. Act IV needs the picture facing Daniel.
            if (act == 3 && photo && print && Loose(photo.transform) && Loose(print))
                Add("photograph", photo.transform.position, "ambience.wood.groan", () =>
                {
                    // Found lying on its face. The portrait itself stays unseen until Act IV.
                    var frame = photo.GetComponentInChildren<Renderer>();
                    if (!frame) return false;
                    var pivot = photo.transform.position;
                    float table = frame.bounds.min.y, tilt = Vector3.Angle(print.forward, Vector3.down);
                    var axis = Vector3.Cross(print.forward, Vector3.down).normalized;
                    foreach (var part in new[] { photo.transform, print }) part.RotateAround(pivot, axis, tilt);
                    float settle = table + .004f - Mathf.Min(frame.bounds.min.y, print.GetComponent<Renderer>().bounds.min.y);
                    foreach (var part in new[] { photo.transform, print }) part.position += Vector3.up * settle;
                    return true;
                });

            foreach (var door in FindObjectsByType<Door>())
            {
                var item = door;
                bool quarters = item.DoorId == "tower-floor-3-door";
                if (item.DoorId is not ("tower-floor-2-door" or "keeper-tower-gate") && !(quarters && act == 3)) continue;
                Add("door-" + item.DoorId, item.transform.position + Vector3.up, "door.creak.01", () =>
                {
                    if (!item.isActiveAndEnabled || item.IsOpen || item.IsLocked) return false;
                    // Set the leaf ajar without the acoustic event of a used door.
                    item.Restore(item.ExplicitlyLocked, true, 38);
                    return true;
                }, 1.2f);
            }
        }

        static bool Loose(Transform root) => root.GetComponentsInChildren<Renderer>(true).All(r => !r.isPartOfStaticBatch);

        bool Open(Vector3 floor) => !Physics.CheckBox(floor + Vector3.up * .6f, new(.24f, .4f, .24f), Quaternion.identity,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        void Add(string id, Vector3 place, string cue, System.Func<bool> apply, float radius = .6f)
        {
            string key = act + "/" + id;
            if (!spent.Contains(key))
                changes.Add(new Change { id = key, place = place, cue = cue, apply = apply, radius = radius });
        }

        DrownedFigure[] sailors = System.Array.Empty<DrownedFigure>();
        bool Pressed
        {
            get
            {
                foreach (var sailor in sailors)
                    if (sailor && sailor.isActiveAndEnabled && (sailor.transform.position - player.transform.position).sqrMagnitude < sailorRadius * sailorRadius) return true;
                return false;
            }
        }

        bool Blocked
        {
            get
            {
                if (Time.timeScale <= 0 || !player || !eye || !eye.isActiveAndEnabled || !health || health.IsCaught || health.IsHidden ||
                    health.IsBleeding || !player.MovementEnabled || player.InteractionBlocked) return true;
                if (LogbookReaderUI.Reading || MiniGameScreen.IsOpen || PauseMenu.Open) return true;
                if (CinematicView.Current && CinematicView.Current.Busy) return true;
                if (LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible) return true;
                if (finale && finale.ThreatActive || shore && shore.FiguresAtDoor > 0 || Pressed) return true;
                return crane && crane.isActiveAndEnabled && (crane.CurrentState is not (StalkerAI.StalkerState.Idle or StalkerAI.StalkerState.Patrol) ||
                    Mathf.Abs(crane.transform.position.y - player.transform.position.y) < 4 &&
                    (crane.transform.position - player.transform.position).sqrMagnitude < threatRadius * threatRadius);
            }
        }

        void Update()
        {
            if (Blocked)
            {
                // Real danger owns the scene. Give the player time to breathe after it.
                troubledUntil = Time.time + 14;
                if (figure && figure.gameObject.activeSelf) Dismiss(false);
                return;
            }
            Vector3 feet = player.transform.position;
            Walked(feet);
            if (trail && Time.time > trailUntil && !Visible(trail.position, 3)) Destroy(trail.gameObject);
            Watch();
            foreach (var change in changes)
                if (!change.noticed && (change.place - eye.transform.position).sqrMagnitude < noticeRadius * noticeRadius &&
                    Visible(change.place, change.radius)) change.noticed = true;
            if (act == 1 ? Onlooker() : Window()) return;
            if (act > 1) Linger(feet);
            if (Time.time < next || Time.time < troubledUntil) return;
            next = Time.time + 2;
            int first = Random.Range(0, 3);
            for (int i = 0; i < 3; i++)
            {
                bool done = ((first + i) % 3) switch { 0 => Disturb(), 1 => Follow(), _ => act > 1 && Glimpse() };
                if (!done) continue;
                next = Time.time + Random.Range(calm.x, calm.y) * (Harder ? .6f : 1);
                return;
            }
        }

        internal bool Visible(Vector3 point, float radius)
        {
            GeometryUtility.CalculateFrustumPlanes(eye, planes);
            if (!GeometryUtility.TestPlanesAABB(planes, new Bounds(point, Vector3.one * radius * 2))) return false;
            Vector3 from = eye.transform.position, side = eye.transform.right * radius * .6f;
            return Clear(from, point) || Clear(from, point + side) || Clear(from, point - side) || Clear(from, point + Vector3.up * radius * .6f);
        }

        static bool Clear(Vector3 from, Vector3 to)
        {
            var ray = to - from;
            float length = Mathf.Max(0, ray.magnitude - .35f);
            return !Physics.Raycast(from + ray.normalized * .3f, ray.normalized, Mathf.Max(0, length - .3f),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        internal bool Disturb()
        {
            foreach (var change in changes.OrderBy(_ => Random.value))
            {
                if (!change.noticed || Visible(change.place, change.radius * 1.6f)) continue;
                float distance = Vector3.Distance(change.place, eye.transform.position);
                if (distance < 1.2f || !change.apply()) continue;
                Physics.SyncTransforms();
                spent.Add(change.id);
                changes.Remove(change);
                if (distance < heardWithin) GameEvents.RaiseAudioCue(new(change.cue, change.place, .34f, .92f));
                Last = change.id;
                return true;
            }
            return false;
        }

        void Walked(Vector3 feet)
        {
            if (crumbs.Count > 0 && (crumbs[^1] - feet).sqrMagnitude > 9) crumbs.Clear();
            if (crumbs.Count > 0 && Vector3.ProjectOnPlane(crumbs[^1] - feet, Vector3.up).sqrMagnitude < crumbSpacing * crumbSpacing) return;
            crumbs.Add(feet);
            if (crumbs.Count > 24) crumbs.RemoveAt(0);
        }

        /// <summary>Wet prints along the path Daniel just walked. They stop close behind him.</summary>
        internal bool Follow()
        {
            const int steps = 9, gap = 4;
            string key = act + "/prints";
            if (trail || spent.Contains(key) || crumbs.Count < steps + gap || !assets.footprint) return false;
            if (!Physics.Raycast(eye.transform.position, Vector3.up, 6, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            var path = crumbs.GetRange(crumbs.Count - gap - steps, steps);
            var floor = new Vector3[steps];
            var normal = new Vector3[steps];
            for (int i = 0; i < steps; i++)
            {
                if (Mathf.Abs(path[i].y - player.transform.position.y) > .25f || Visible(path[i], .3f)) return false;
                int count = Physics.RaycastNonAlloc(path[i] + Vector3.up * .5f, Vector3.down, hits, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                for (int h = 0; h < count; h++)
                {
                    if (hits[h].distance >= best || hits[h].collider.GetComponentInParent<FirstPersonController>()) continue;
                    best = hits[h].distance;
                    floor[i] = hits[h].point;
                    normal[i] = hits[h].normal;
                }
                if (best == float.MaxValue || normal[i].y < .97f) return false;
            }
            var sheen = new MaterialPropertyBlock();
            var tint = assets.footprint.GetColor("_BaseColor");
            sheen.SetColor("_BaseColor", Color.Lerp(tint, new Color(1.2f, 1.7f, 2, tint.a), .3f));
            trail = new GameObject("Prints behind").transform;
            trail.SetParent(transform);
            trail.position = floor[^1];
            for (int i = 0; i < steps; i++)
            {
                var along = Vector3.ProjectOnPlane(path[Mathf.Min(i + 1, steps - 1)] - path[Mathf.Min(i, steps - 2)], normal[i]).normalized;
                if (along == Vector3.zero) along = Vector3.forward;
                float side = i % 2 == 0 ? 1 : -1;
                var foot = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(foot.GetComponent<Collider>());
                foot.name = "Print";
                foot.transform.SetParent(trail);
                foot.transform.SetPositionAndRotation(floor[i] + normal[i] * .04f + Vector3.Cross(normal[i], along) * side * .11f,
                    Quaternion.LookRotation(-normal[i], along) * Quaternion.Euler(0, 0, -6 * side));
                foot.transform.localScale = new(.12f, .28f, 1);
                foot.GetComponent<MeshFilter>().sharedMesh = HarrowJoinery.Sole(side > 0);
                var surface = foot.GetComponent<Renderer>();
                surface.sharedMaterial = assets.footprint;
                surface.SetPropertyBlock(sheen);
                surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            trailUntil = Time.time + 40;
            spent.Add(key);
            GameEvents.RaiseAudioCue(new("footstep.water.walk.01", floor[^1], .3f, .86f));
            Last = key;
            return true;
        }

        void CopyFigure()
        {
            var source = FindObjectsByType<DrownedFigure>().SelectMany(f => f.GetComponentsInChildren<SkinnedMeshRenderer>(true)).FirstOrDefault(r => r.sharedMesh);
            if (!source)
            {
                // Act I has none of them walking about, so it borrows one that stands still.
                if (act > 1 || !assets.onlooker || !assets.onlookerSkin) return;
                figure = new GameObject("Onlooker", typeof(MeshFilter), typeof(MeshRenderer)).transform;
                figure.SetParent(transform);
                figure.GetComponent<MeshFilter>().sharedMesh = assets.onlooker;
                figure.GetComponent<MeshRenderer>().sharedMaterial = assets.onlookerSkin;
                figureHeight = assets.onlooker.bounds.size.y;
                figure.gameObject.SetActive(false);
                return;
            }
            figureMesh = new Mesh { name = "Glimpse" };
            source.BakeMesh(figureMesh, true);
            figureMesh.RecalculateBounds();
            figureSkin = source.sharedMaterials;
            figure = new GameObject("Glimpse", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            figure.SetParent(transform);
            var body = new GameObject("Body", typeof(MeshFilter), typeof(MeshRenderer)).transform;
            body.SetParent(figure, false);
            // Keep the rig's own up axis, then stand the baked shape on its feet.
            var owner = source.GetComponentInParent<DrownedFigure>().transform;
            body.localRotation = Quaternion.Inverse(owner.rotation) * source.transform.rotation;
            body.localScale = source.transform.lossyScale;
            body.GetComponent<MeshFilter>().sharedMesh = figureMesh;
            var skin = body.GetComponent<MeshRenderer>();
            skin.sharedMaterials = figureSkin;
            figure.position = Vector3.zero;
            figure.rotation = Quaternion.identity;
            var box = skin.bounds;
            body.localPosition = -new Vector3(box.center.x, box.min.y, box.center.z);
            figureHeight = box.size.y;
            figure.gameObject.SetActive(false);
        }

        void Show(Vector3 floor, float seconds, bool window)
        {
            var facing = Vector3.ProjectOnPlane(eye.transform.position - floor, Vector3.up);
            figure.SetPositionAndRotation(floor, Quaternion.LookRotation(facing));
            figure.gameObject.SetActive(true);
            glimpseUntil = Time.time + seconds;
            atWindow = window;
            regarded = 0;
        }

        /// <summary>A figure at the edge of the torch. It does not survive a second look.</summary>
        internal bool Glimpse()
        {
            string key = act + "/glimpse";
            if (!figure || figureHeight is < 1 or > 2.6f || spent.Contains(key) || figure.gameObject.activeSelf) return false;
            Vector3 from = eye.transform.position, feet = player.transform.position;
            float half = Camera.VerticalToHorizontalFieldOfView(eye.fieldOfView, eye.aspect) * .5f;
            for (int i = 0; i < 24; i++)
            {
                float side = i % 2 == 0 ? 1 : -1;
                var heading = Quaternion.Euler(0, side * Random.Range(half * .52f, half * .84f), 0) *
                    Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
                var wanted = feet + heading * Random.Range(5.5f, 13f) + Vector3.down * (i % 3 == 2 ? 3 : 0);
                if (!NavMesh.SamplePosition(wanted, out var stand, 1.2f, NavMesh.AllAreas)) continue;
                var chest = stand.position + Vector3.up * figureHeight * .66f;
                if ((chest - from).magnitude < 4.5f || !Clear(from, chest) || !Clear(from, chest + Vector3.up * figureHeight * .26f)) continue;
                var view = eye.WorldToViewportPoint(chest);
                if (view.z <= 0 || view.x is < .04f or > .96f || view.x is > .27f and < .73f || view.y is < .1f or > .92f) continue;
                if (Physics.CheckCapsule(stand.position + Vector3.up * .45f, stand.position + Vector3.up * 1.6f, .24f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                Show(stand.position, glimpseSeconds, false);
                spent.Add(key);
                Last = key;
                return true;
            }
            return false;
        }

        static readonly (Vector3 inside, Vector3 outside)[] Panes =
        {
            (new(-12.2f, 1.5f, -5f), new(-16.4f, 0, -5f)),
            (new(-10.5f, 1.5f, -7.2f), new(-10.5f, 0, -10.1f)),
            (new(-6.5f, 1.5f, -7.2f), new(-6.5f, 0, -10.1f))
        };

        bool Window()
        {
            string key = act + "/window";
            if (!storm || !storm.IsFlashing || !figure || figure.gameObject.activeSelf || Time.time < troubledUntil || spent.Contains(key)) return false;
            foreach (var pane in Panes)
            {
                if ((eye.transform.position - pane.inside).sqrMagnitude > 16) continue;
                var floor = pane.outside;
                if (Physics.Raycast(floor + Vector3.up * 1.5f, Vector3.down, out var ground, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    floor.y = ground.point.y;
                var head = eye.WorldToViewportPoint(floor + Vector3.up * figureHeight * .9f);
                if (head.z <= 0 || head.x is < .1f or > .9f || head.y is < .1f or > .9f) continue;
                Show(floor, .42f, true);
                spent.Add(key);
                Last = key;
                next = Mathf.Max(next, Time.time + calm.x);
                return true;
            }
            return false;
        }

        void Watch()
        {
            if (!figure || !figure.gameObject.activeSelf) return;
            if (onRocks)
            {
                // It stays for as long as he looks. It is gone when he looks again.
                var middle = figure.position + Vector3.up * figureHeight * .6f;
                var at = eye.WorldToViewportPoint(middle);
                bool inView = at.z > 0 && at.x is > .02f and < .98f && at.y is > .02f and < .98f;
                if (inView && at.x is > .2f and < .8f) regarded += Time.deltaTime;
                bool near = (figure.position - player.transform.position).sqrMagnitude < 18 * 18;
                if (inView && !near || !inView && regarded < .8f && Time.time < glimpseUntil) return;
                onRocks = false;
                figure.gameObject.SetActive(false);
                if (regarded >= .8f) spent.Add(act + "/onlooker");
                return;
            }
            if (atWindow)
            {
                if (Time.time > glimpseUntil) Dismiss(false);
                return;
            }
            var chest = figure.position + Vector3.up * figureHeight * .7f;
            float angle = Vector3.Angle(eye.transform.forward, chest - eye.transform.position);
            regarded = angle < 11 ? regarded + Time.deltaTime : 0;
            bool close = (figure.position - player.transform.position).sqrMagnitude < 16;
            if (!Visible(chest, .5f)) Dismiss(false);
            else if (Time.time > glimpseUntil || regarded > .22f || close) Dismiss(true);
        }

        bool onRocks;
        float nextLook;

        /// <summary>Someone down on the rocks, a long way off, looking up at him.</summary>
        internal bool Onlooker()
        {
            string key = act + "/onlooker";
            if (!figure || figure.gameObject.activeSelf || spent.Contains(key) || Time.time < nextLook || Time.timeSinceLevelLoad < 16) return false;
            nextLook = Time.time + .5f;
            Vector3 from = eye.transform.position;
            if (Physics.Raycast(from, Vector3.up, 12, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            float half = Camera.VerticalToHorizontalFieldOfView(eye.fieldOfView, eye.aspect) * .5f;
            var ahead = Vector3.ProjectOnPlane(eye.transform.forward, Vector3.up).normalized;
            for (int i = 0; i < 10; i++)
            {
                // Off to one side, so that it is found and not presented.
                var heading = Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * Random.Range(half * .35f, half * .8f), 0) * ahead;
                var above = from + heading * Random.Range(onlookerFrom.x, onlookerFrom.y);
                above.y = 30;
                if (!Physics.Raycast(above, Vector3.down, out var ground, 40, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (ground.point.y is < .1f or > 4 || ground.normal.y < .72f || ground.point.y > player.transform.position.y + 1) continue;
                // On the shore itself. Open water has to begin close by.
                var out_ = Vector3.ProjectOnPlane(ground.point, Vector3.up).normalized;
                if (Physics.Raycast(ground.point + out_ * 7 + Vector3.up * 20, Vector3.down, out var beyond, 40, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    beyond.point.y > ground.point.y - .5f) continue;
                var chest = ground.point + Vector3.up * figureHeight * .6f;
                var view = eye.WorldToViewportPoint(chest);
                if (view.z <= 0 || view.y is < .1f or > .9f || !Clear(from, chest) || !Clear(from, chest + Vector3.up * .4f)) continue;
                Show(ground.point, 25, false);
                onRocks = true;
                Last = key;
                next = Time.time + calm.x * .5f;
                return true;
            }
            return false;
        }

        Vector3 stillAt;
        float still;
        bool warned;

        /// <summary>The night does not wait. Whoever stands about is heard first, and then visited.</summary>
        void Linger(Vector3 feet)
        {
            bool busy = CrankStation.InHand || SubtitleUI.Instance && SubtitleUI.Instance.Busy || KeeperChoice.Pending || NishiNight.Listening;
            if ((feet - stillAt).sqrMagnitude > lingerRadius * lingerRadius)
            {
                stillAt = feet;
                still = 0;
                warned = false;
                return;
            }
            if (!busy) still += Time.deltaTime;
            if (still < linger * Peril.Patience || Time.time < troubledUntil) return;
            if (!warned)
            {
                warned = true;
                var behind = player.transform.position - player.transform.forward * 4.5f + Vector3.up * .4f;
                GameEvents.RaiseAudioCue(new("ambience.wood.groan", behind, .8f, .82f));
                GameEvents.RaiseAudioCue(new("drowned.exhale", behind, .45f, .84f));
                if (torch && torch.IsOn) torch.TriggerFlicker(.5f, 5);
                Last = act + "/listened";
                return;
            }
            if (still < linger * Peril.Patience + visitAfter) return;
            still = 0;
            warned = false;
            if (crane && crane.isActiveAndEnabled && crane.HearingEnabled && crane.Draw(feet)) Last = act + "/crane-comes";
            else if (act >= 3 && shore && shore.Callers.Count == 0 && shore.Send(player.transform, new(7, 15), 1.25f, 34)) Last = act + "/one-comes";
            else
            {
                StartCoroutine(AtHisBack());
                // The next one does not wait as long.
                still = linger * Peril.Patience * Mathf.Min(.6f, .3f * ++visits);
            }
        }

        int visits;

        /// <summary>Before either of them may show himself, something still comes. It walks up behind him, stops, and breathes. Moving away ends it.</summary>
        System.Collections.IEnumerator AtHisBack()
        {
            Last = act + "/at-his-back";
            var from = player.transform.position;
            var back = -player.transform.forward;
            const int Steps = 9;
            for (int i = 0; i < Steps; i++)
            {
                if ((player.transform.position - from).sqrMagnitude > 4) yield break;
                float near = i / (Steps - 1f);
                var foot = from + back * Mathf.Lerp(8, 1.1f, near);
                GameEvents.RaiseAudioCue(new(i % 2 == 0 ? "footstep.wetstone.walk.01" : "footstep.wetstone.walk.02", foot, Mathf.Lerp(.5f, 1, near), .78f));
                yield return new WaitForSeconds(Mathf.Lerp(.95f, .62f, near));
            }
            yield return new WaitForSeconds(1.3f);
            if ((player.transform.position - from).sqrMagnitude > 4) yield break;
            if (torch && torch.IsOn) torch.TriggerFlicker(1.5f, 9);
            GameEvents.RaiseAudioCue(new("drowned.exhale", from + back * .55f + Vector3.up * 1.55f, 1, .74f));
            player.GetComponent<CameraEffects>()?.Hit(Vector3.forward, .25f);
        }

        void Dismiss(bool blink)
        {
            if (blink && torch && torch.IsOn) torch.TriggerFlicker(.32f, 4);
            if (blink) GameEvents.RaiseAudioCue(new("drowned.exhale", figure.position + Vector3.up * 1.4f, .2f, .8f));
            figure.gameObject.SetActive(false);
        }
    }
}
