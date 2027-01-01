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
        [SerializeField, Min(0)] float firstHunter = 3.5f;
        [SerializeField, Min(1)] float hunterEvery = 6;
        [SerializeField, Range(0, 4)] int hunters = 3;
        [SerializeField] Vector2 hunterFrom = new(6, 15);
        [SerializeField, Min(.3f)] float hunterPace = 1.7f;
        [SerializeField, Min(1)] float yardHeight = 2;
        [Header("The stairs")]
        [Tooltip("Seconds of steady light before each one reaches the top.")]
        [SerializeField] float[] climbers = { 5, 18 };
        [SerializeField] Vector2 climberFrom = new(8, 20);
        [SerializeField, Min(.3f)] float climberPace = 1.35f;
        [Header("Crane at the door")]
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
        Coroutine stand;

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
            eye = player.GetComponentInChildren<Camera>();
            foreach (var d in FindObjectsByType<Door>()) if (d.name == "Lantern Balcony Door") door = d;
        }

        void Again()
        {
            if (stand != null) StopCoroutine(stand);
            stand = null;
            Clear(shore);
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
                if (phase == FinalePhase.Hold) { yardTime = 0; sent = climbed = 0; nextHunter = firstHunter * Peril.Grace; }
            }
            if (phase != FinalePhase.Hold || health.IsCaught || health.IsRecoveringFromCheckpoint || health.Suspended) return;
            if (player.transform.position.y < yardHeight) { Yard(); return; }
            // Those below lose him once he is on the stairs.
            if (!Aloft) { foreach (var walker in shore.Callers) if (walker.Figure && walker.Figure.transform.position.y < yardHeight) walker.Leave(); return; }
            Climb();
        }

        void Yard()
        {
            yardTime += Time.deltaTime;
            if (sent >= hunters || yardTime < nextHunter) return;
            nextHunter = yardTime + (shore.Send(player.transform, new(hunterFrom.x * Peril.Grace, hunterFrom.y), hunterPace / Peril.Reach, 40) ? hunterEvery * Peril.Between : 1.2f);
            sent = Mathf.Max(sent, shore.Callers.Count);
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
