using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace TheLightHouse
{
    /// <summary>
    /// The last night on foot. The dead leave their lanes: some hunt Daniel across the flooded yard, some climb the
    /// tower while he turns the crank, and when the light has held long enough Crane meets them at the balcony door.
    /// </summary>
    public sealed class FinaleSiege : MonoBehaviour
    {
        internal static FinaleSiege Current { get; private set; }

        [Header("The yard")]
        [SerializeField, Min(0)] float firstHunter = 1.6f;
        [Tooltip("Seconds to take in the yard from where he stands. Walking on ends them at once.")]
        [SerializeField, Min(0)] float firstLook = 6;
        [SerializeField, Min(1)] float hunterEvery = 4.5f;
        [SerializeField, Range(0, 4)] int hunters = 3;
        [SerializeField] Vector2 hunterFrom = new(6, 15);
        [SerializeField, Min(.3f)] float hunterPace = 1.7f;
        [SerializeField, Min(1)] float yardHeight = 2;
        [Header("The stairs")]
        [Tooltip("Seconds of steady light before each one reaches the top.")]
        [SerializeField] float[] climbers = { 5, 18 };
        [SerializeField] Vector2 climberFrom = new(8, 20);
        [SerializeField, Min(.3f)] float climberPace = 1.35f;
        [Header("With the lamp out")]
        [Tooltip("Seconds of darkness before the first one is heard on the stairs, then between one and the next.")]
        [SerializeField, Min(1)] float darkFirst = 7;
        [SerializeField, Min(1)] float darkEvery = 13;
        [SerializeField, Range(1, 3)] int darkTogether = 2;
        [Header("Crane in the yard")]
        [SerializeField] Vector3 wardPost = new(-4.6f, .2f, -16.5f);
        [Header("Crane at the door")]
        [SerializeField, Min(.2f)] float turnSeconds = .8f;
        [SerializeField, Min(.5f)] float watchSeconds = 3.4f;
        [SerializeField, Min(.5f)] float threshold = .95f;
        [SerializeField, Range(1, 4)] int shoves = 2;
        [SerializeField, Min(4)] float patience = 24;

        FirstPersonController player;
        PlayerHealthState health;
        Camera eye;
        DrownedManager shore;
        FinaleDirector watch;
        Door door;
        FinalePhase phase;
        float yardTime, nextHunter;
        int sent, climbed;
        float looked;
        Vector3 stood;
        Coroutine stand, ward, regard;
        float dark;
        int darkSent;
        bool above;
        DrownedCaller warded;
        /// <summary>Up at the lamp the dead come on foot and can be met. Nothing unseen may hurt him there.</summary>
        internal static bool Answering => Current && Current.isActiveAndEnabled && Current.Aloft;

        internal static void Clear(DrownedManager shore)
        {
            if (!shore) return;
            foreach (var walker in shore.Callers) Destroy(walker.gameObject);
        }

        void Awake() => Current = this;
        void OnEnable() => GameEvents.PlayerRespawned += Again;
        void OnDisable()
        {
            GameEvents.PlayerRespawned -= Again;
            if (Current == this) Current = null;
        }

        void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            shore = FindAnyObjectByType<DrownedManager>();
            watch = FindAnyObjectByType<FinaleDirector>();
            if (!player || !shore || !watch) { enabled = false; return; }
            health = player.GetComponent<PlayerHealthState>();
            nextHunter = firstHunter * Peril.Grace;
            eye = player.GetComponentInChildren<Camera>();
            foreach (var d in FindObjectsByType<Door>()) if (d.name == "Lantern Balcony Door") door = d;
        }

        void Again()
        {
            if (stand != null) StopCoroutine(stand);
            stand = null;
            EndWard();
            if (regard != null) StopCoroutine(regard);
            regard = null;
            if (player) player.UnlockControls(this);
            Clear(shore);
            looked = 0;
            dark = 0;
            darkSent = 0;
            above = false;
            yardTime = 0;
            sent = climbed = 0;
            nextHunter = firstHunter * Peril.Grace;
        }

        bool Aloft => door && player.transform.position.y > door.ClosedCentre.y - 2;

        void Update()
        {
            if (Time.deltaTime <= 0 || !watch) return;
            if (phase != watch.CurrentPhase)
            {
                phase = watch.CurrentPhase;
                if (phase == FinalePhase.Flood) { yardTime = 0; sent = climbed = 0; nextHunter = firstHunter * Peril.Grace; }
                if (phase is not (FinalePhase.Flood or FinalePhase.Hold)) EndWard();
                if (phase == FinalePhase.Escape) Clear(shore);
            }
            if (phase == FinalePhase.Escape || health.IsCaught || health.IsRecoveringFromCheckpoint || health.Suspended) return;
            if (Aloft != above)
            {
                above = Aloft;
                // Nothing in the yard can follow him up a ladder. What comes up there takes the stairs, and is heard.
                if (above) foreach (var walker in shore.Callers) if (walker != warded) walker.Leave();
            }
            if (Aloft) Dark();
            if (phase is not (FinalePhase.Flood or FinalePhase.Hold) || !player.MovementEnabled && !(player.Escape && player.Escape.Active)) return;
            if (player.transform.position.y < yardHeight) { Ward(); Yard(); return; }
            EndWard();
            // Those below lose him once he is on the stairs.
            if (!Aloft) { foreach (var walker in shore.Callers) if (walker.Figure && walker.Figure.transform.position.y < yardHeight) walker.Leave(); return; }
            Climb();
        }

        void Yard()
        {
            if (looked < firstLook)
            {
                if (looked <= 0) stood = player.transform.position;
                looked += Time.deltaTime;
                if ((player.transform.position - stood).sqrMagnitude > 9) looked = firstLook;
                return;
            }
            yardTime += Time.deltaTime;
            if (sent >= hunters || yardTime < nextHunter) return;
            bool came = shore.Send(player.transform, new(hunterFrom.x * Peril.Grace, hunterFrom.y), hunterPace / Peril.Reach, 40);
            if (came) sent++;
            nextHunter = yardTime + (came ? hunterEvery * Peril.Between : 1.2f);
        }

        // No light, no wall. They are heard on the stairs, then at the door, and the lamp sends them back down.
        void Dark()
        {
            if (watch.HoldingLight || stand != null || KeeperChoice.Pending || phase is FinalePhase.CraneIntervenes or FinalePhase.Flood)
            {
                if (watch.HoldingLight && darkSent > 0)
                {
                    bool any = false;
                    foreach (var walker in shore.Callers) if (!walker.Leaving) { walker.Leave(); any = true; }
                    if (any) GameEvents.RequestDialogue(new("", "(the light finds them, and they go back down)") { duration = 2.6f });
                }
                dark = 0;
                darkSent = 0;
                return;
            }
            dark += Time.deltaTime;
            if (dark < darkFirst * Peril.Grace + darkSent * darkEvery * Peril.Between || shore.Callers.Count >= darkTogether) return;
            if (!shore.Send(player.transform, climberFrom, climberPace + .15f * Mathf.Min(darkSent, 3), 60)) { dark -= 1.5f; return; }
            darkSent++;
            GameEvents.RequestDialogue(new("", darkSent == 1 ? "(the lamp is out, and wet feet start up the stairs)" : "(another one, climbing in the dark)") { duration = 3 });
        }

        // He holds one of them off in the water, so there is a way past.
        void Ward()
        {
            if (ward != null || yardTime > 0 || FindAnyObjectByType<CraneFinale>() is not { } crane || !crane.Agent) return;
            ward = StartCoroutine(Warding(crane));
        }

        void EndWard()
        {
            if (ward == null) return;
            StopCoroutine(ward);
            ward = null;
            var crane = FindAnyObjectByType<CraneFinale>();
            if (crane)
            {
                crane.GetComponent<GateInterception>()?.SetGuard(null);
                if (crane.Agent) { crane.Agent.updateRotation = true; if (crane.Agent.isOnNavMesh) crane.Agent.isStopped = false; }
                crane.StandDown();
            }
            if (!warded) return;
            if (warded.Figure) { warded.Figure.Adversary = null; warded.Figure.Reaching = false; }
            warded.Held = false;
            warded.Leave();
            warded = null;
        }

        IEnumerator Warding(CraneFinale crane)
        {
            if (!NavMesh.SamplePosition(wardPost, out var post, 3, NavMesh.AllAreas)) yield break;
            crane.Lend();
            crane.Warp(post.position, Quaternion.LookRotation(Flat(player.transform.position - post.position, Vector3.back)));
            crane.Agent.isStopped = true;
            crane.Agent.updateRotation = false;
            GameEvents.RequestDialogue(new("Thomas Crane", "Up to the light, Daniel. Go. I will hold them here.") { duration = 3.6f, always = true });
            var block = crane.GetComponent<GateInterception>();
            if (!block) block = crane.gameObject.AddComponent<GateInterception>();
            while (!health.IsCaught)
            {
                warded = shore.Send(Spot(post.position), new(5, 16), 1.9f, 60);
                if (!warded) { yield return new WaitForSeconds(1); continue; }
                Keep(warded, crane);
                while (warded && !health.IsCaught)
                {
                    yield return Shove(crane, block, warded, Time.time + 14);
                    if (!warded) break;
                    warded.Mark = Away(warded, crane, 2.4f);
                    float rest = Time.time + 2.2f;
                    while (Time.time < rest && warded) { Face(crane, warded.Figure.transform.position); yield return null; }
                }
            }
        }

        Transform Spot(Vector3 at)
        {
            var mark = new GameObject("Yard post").transform;
            mark.SetParent(transform, false);
            mark.position = at;
            return mark;
        }

        // His hands leave the crank for a moment. This is the one thing he should not miss.
        IEnumerator Regard(Transform who)
        {
            while (!player.MovementEnabled && !health.IsCaught) yield return null;
            if (health.IsCaught || !Aloft) { regard = null; yield break; }
            player.LockControls(this, true);
            var back = player.transform.rotation;
            float pitch = player.ViewPitch;
            for (float t = 0; t < watchSeconds + turnSeconds * 2 && !health.IsCaught && who; t += Time.deltaTime)
            {
                float s = Mathf.SmoothStep(0, 1, t / turnSeconds) * Mathf.SmoothStep(0, 1, (watchSeconds + turnSeconds * 2 - t) / turnSeconds);
                var to = who.position + Vector3.up * 1.35f - eye.transform.position;
                var level = Vector3.ProjectOnPlane(to, Vector3.up);
                player.transform.rotation = Quaternion.Slerp(back, Quaternion.LookRotation(Flat(to, player.transform.forward)), s);
                player.RestorePitch(Mathf.Lerp(pitch, Mathf.Atan2(-to.y, level.magnitude) * Mathf.Rad2Deg, s));
                yield return null;
            }
            player.UnlockControls(this);
            regard = null;
        }

        void Climb()
        {
            if (climbed >= climbers.Length || watch.HealthySeconds < climbers[climbed] || shore.Callers.Count > 0) return;
            if (!shore.Send(player.transform, climberFrom, climberPace, 45)) return;
            climbed++;
            GameEvents.RequestDialogue(new("", climbed == 1 ? "(wet feet on the gallery stairs)" : "(another one, climbing)") { duration = 2.6f });
        }

        /// <summary>Crane takes the doorway. Daniel has only to turn his head to see it.</summary>
        internal void Stand(CraneFinale crane)
        {
            if (stand != null || !crane || !door || !Aloft) return;
            stand = StartCoroutine(Hold(crane));
        }

        IEnumerator Hold(CraneFinale crane)
        {
            crane.Lend();
            var agent = crane.Agent;
            var outward = Vector3.ProjectOnPlane(door.ClosedCentre, Vector3.up).normalized;
            NavMesh.SamplePosition(door.ClosedCentre + outward * threshold + Vector3.down * 1.1f, out var post, 2.2f, NavMesh.AllAreas);
            foreach (var old in shore.Callers) old.Leave();
            var walker = Send(post.position);
            // He comes up the same stairs ahead of it.
            float until = Time.time + patience;
            if (walker)
            {
                var path = new NavMeshPath();
                NavMesh.CalculatePath(walker.Figure.transform.position, post.position, NavMesh.AllAreas, path);
                var from = Along(path, .55f, post.position);
                crane.Warp(from, Quaternion.LookRotation(Flat(post.position - from, outward)));
                Keep(walker, crane);
            }
            else crane.Warp(post.position, Quaternion.LookRotation(outward));
            agent.isStopped = false;
            agent.stoppingDistance = .05f;
            agent.speed = 3.1f;
            agent.SetDestination(post.position);
            while (Time.time < until && (agent.pathPending || agent.remainingDistance > .2f)) yield return null;
            if (!door.IsOpen) { door.SetLocked(false); door.TryOpen(crane.transform.position); }
            GameEvents.RequestDialogue(new("Thomas Crane", "Do not stop turning, boy. They will not pass me.") { duration = 4, always = true });
            if (regard == null) regard = StartCoroutine(Regard(crane.transform));
            agent.isStopped = true;
            bool turned = agent.updateRotation;
            agent.updateRotation = false;
            var block = crane.GetComponent<GateInterception>();
            if (!block) block = crane.gameObject.AddComponent<GateInterception>();
            for (int i = 0; i < shoves && walker && Time.time < until && !health.IsCaught; i++)
            {
                yield return Shove(crane, block, walker, until);
                if (!walker) break;
                // It reels, finds its feet and comes again.
                walker.Mark = Away(walker, crane, 2.4f);
                float rest = Time.time + 1.9f;
                while (Time.time < rest && walker) { Face(crane, walker.Figure.transform.position); yield return null; }
            }
            if (walker) { walker.Held = false; walker.Leave(); }
            agent.updateRotation = turned;
            agent.isStopped = false;
            if (health.IsCaught) { stand = null; yield break; }
            float last = Time.time + .8f;
            while (Time.time < last) { Face(crane, eye.transform.position); yield return null; }
            crane.StandDown();
            stand = null;
            crane.Remember();
        }

        DrownedCaller Send(Vector3 post)
        {
            var mark = new GameObject("Balcony threshold").transform;
            mark.SetParent(transform, false);
            mark.position = post;
            Destroy(mark.gameObject, patience + 5);
            return shore.Send(mark, climberFrom, 1.9f, patience);
        }

        static void Keep(DrownedCaller walker, CraneFinale crane)
        {
            walker.Held = true;
            walker.Mark = crane.transform.position;
        }

        IEnumerator Shove(CraneFinale crane, GateInterception block, DrownedCaller walker, float until)
        {
            var figure = walker.Figure;
            // Let it close to arm's length first.
            while (walker && figure && Time.time < until)
            {
                var gap = Vector3.ProjectOnPlane(figure.transform.position - crane.transform.position, Vector3.up);
                walker.Mark = crane.transform.position + gap.normalized * .69f;
                Face(crane, figure.transform.position);
                if (gap.magnitude < .8f) break;
                yield return null;
            }
            if (!walker || !figure || Time.time >= until) yield break;
            figure.Adversary = crane.transform;
            block.SetGuard(figure);
            bool struck = false;
            for (float t = 0; t < 1.06f && figure; t += Time.deltaTime)
            {
                Face(crane, figure.transform.position);
                figure.Reaching = !struck;
                bool touch = block.Block(t, struck);
                if (!struck && (touch || t > .6f))
                {
                    struck = true;
                    figure.Repelled(byKeeper: true);
                    GameEvents.RaiseAudioCue(new("movement.cloth", Vector3.Lerp(crane.transform.position, figure.transform.position, .55f) + Vector3.up, .9f, .8f));
                    GameEvents.RaiseAudioCue(new("drowned.moan" + figure.Presentation.Voice, figure.Presentation.FacePoint, 1));
                    walker.Mark = Away(walker, crane, 2.4f);
                }
                yield return null;
            }
            block.SetGuard(null);
            if (figure) { figure.Adversary = null; figure.Reaching = false; }
        }

        static Vector3 Away(DrownedCaller walker, CraneFinale crane, float by)
        {
            var at = walker.Figure.transform.position;
            var way = Flat(at - crane.transform.position, crane.transform.forward);
            return NavMesh.SamplePosition(at + way * by, out var spot, 1.6f, NavMesh.AllAreas) ? spot.position : at;
        }

        static Vector3 Flat(Vector3 way, Vector3 otherwise)
        {
            way.y = 0;
            return way.sqrMagnitude > .01f ? way.normalized : otherwise;
        }

        static void Face(CraneFinale crane, Vector3 at) => crane.transform.rotation =
            Quaternion.RotateTowards(crane.transform.rotation, Quaternion.LookRotation(Flat(at - crane.transform.position, crane.transform.forward)), 220 * Time.deltaTime);

        static Vector3 Along(NavMeshPath path, float share, Vector3 otherwise)
        {
            var c = path.corners;
            float whole = 0;
            for (int i = 1; i < c.Length; i++) whole += Vector3.Distance(c[i - 1], c[i]);
            float left = whole * share;
            for (int i = 1; i < c.Length; i++)
            {
                float leg = Vector3.Distance(c[i - 1], c[i]);
                if (left <= leg && leg > 0) return Vector3.Lerp(c[i - 1], c[i], left / leg);
                left -= leg;
            }
            return otherwise;
        }
    }
}
