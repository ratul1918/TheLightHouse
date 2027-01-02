using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    /// <summary>
    /// From the storm onward a drowned hand can close on Daniel. It always gives him a sound and a raised
    /// arm first. He can step out of reach, or shove it off once it holds him. A lit lamp stops all of it.
    /// </summary>
    public sealed class DrownedGrasp : MonoBehaviour
    {
        const float Notice = 2.55f, Escaped = 3f, Within = 1.95f, WarnSeconds = 1.15f, LungeSeconds = .24f;
        const float BiteEvery = 1.05f, Effort = 20, Rest = 4.5f, AfterMiss = .9f, Press = 2.3f;
        // One that stands in the shallows cannot follow him, so it needs as long as ever before it reaches again.
        const float RootedMiss = 5, RootedHold = 11;
        const int Bites = 2;
        // Nothing covers his throat. The second bite is the end of him.
        [SerializeField, Min(1)] float biteDamage = 55;
        enum Phase { Idle, Warn, Lunge, Hold }

        internal static DrownedGrasp Current { get; private set; }
        internal bool Reaching => phase is Phase.Warn or Phase.Lunge;
        internal bool Holding => phase == Phase.Hold && !(health && health.IsCaught);

        DrownedManager shore;
        PlayerHealthState health;
        FirstPersonController walker;
        StalkerAI crane;
        Camera eye;
        DrownedFigure figure;
        Phase phase;
        float since, next, biteAt;
        int bites, shoves;

        void OnEnable()
        {
            Current = this;
            shore = GetComponent<DrownedManager>();
            next = Time.time + 6;
            GameEvents.PlayerRespawned += Drop;
        }

        void OnDisable()
        {
            GameEvents.PlayerRespawned -= Drop;
            Drop();
            if (Current == this) Current = null;
        }

        // The next pair of hands comes sooner on Nightmare.
        static float Pause => Rest * Peril.Between;
        void Drop() => Free(Rest);

        bool Bind()
        {
            if (!health) health = FindAnyObjectByType<PlayerHealthState>();
            if (!health) return false;
            if (!walker) walker = health.GetComponent<FirstPersonController>();
            if (!eye && walker) eye = walker.GetComponentInChildren<Camera>();
            if (!crane) crane = FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            return walker && eye;
        }

        // Anything that takes the story or the controls away also takes the hands off him. So does first light.
        bool Allowed => shore && shore.isActiveAndEnabled && !shore.DawnCame && (shore.Advancing || shore.Summoned) && !shore.HornSounding && !health.Suspended && !health.IsHidden &&
            !health.IsRecoveringFromCheckpoint && !MiniGameScreen.IsOpen && !CourtyardIntervention.Showing && !KeeperChoice.Choosing && !(walker.Escape && walker.Escape.Active) &&
            !(crane && crane.isActiveAndEnabled && !crane.PostRevealMode && crane.CurrentState == StalkerAI.StalkerState.Hunt);

        void Update()
        {
            if (Time.deltaTime <= 0 || !Bind()) return;
            if (phase == Phase.Idle)
            {
                if (Time.time < next || !Allowed || !walker.MovementEnabled || walker.InteractionBlocked || !walker.Grounded) return;
                next = Time.time + .12f;
                Seek();
                return;
            }
            if (phase == Phase.Hold && figure && health.IsCaught)
            {
                // It does not let go of a dead man until he falls.
                figure.Presentation.Grasp(eye.transform.position, 1, 1);
                if (Time.time - biteAt + BiteEvery > .2f && !CatchSequence.Held) Free(Rest);
                return;
            }
            if (!figure || !figure.CanGrasp || !Allowed) { Free(Rest); return; }
            health.Danger();
            float t = Time.time - since;
            var face = eye.transform.position;
            float away = Distance(figure);
            if (Holding && away > Escaped) { Free(Rest); return; }
            if (phase == Phase.Warn)
            {
                float raise = Mathf.Clamp01(t / (WarnSeconds * Peril.Reach));
                // The ones that walk the island come on while they reach. A man who strolls backward is still caught.
                figure.Press(walker.transform.position, Press / Peril.Reach, .95f);
                figure.Presentation.Grasp(face, .72f * raise, 0);
                if (away > Escaped || !Clear(figure)) { Free(AfterMiss); return; }
                if (raise < 1) return;
                Enter(Phase.Lunge);
                Cry("drowned.grab", 1);
                return;
            }
            if (phase == Phase.Lunge)
            {
                float rush = Mathf.Clamp01(t / LungeSeconds);
                figure.Press(walker.transform.position, Press * 1.6f / Peril.Reach, .95f);
                figure.Presentation.Grasp(face, Mathf.Lerp(.72f, 1, rush), rush);
                // The hand on his shoulder turns him before it closes, so he always sees what has him.
                if (away < Within + .45f) Face(face, 320);
                if (rush < 1) return;
                if (away > Within + .45f || !Clear(figure)) { Free(AfterMiss); return; }
                Enter(Phase.Hold);
                figure.Holds++;
                bites = shoves = 0;
                biteAt = Time.time + BiteEvery;
                walker.LockControls(this, lockLook: true);
                walker.GetComponent<CameraEffects>()?.Hit(Vector3.forward, .75f);
                GameEvents.RaiseAudioCue(new("movement.cloth", figure.Presentation.FacePoint, 1, .75f));
                return;
            }
            Hold(face, t);
        }

        void Face(Vector3 face, float rate)
        {
            var sight = figure.Presentation.FacePoint - face;
            var flat = Vector3.ProjectOnPlane(sight, Vector3.up);
            if (flat.sqrMagnitude <= .01f) return;
            walker.transform.rotation = Quaternion.RotateTowards(walker.transform.rotation, Quaternion.LookRotation(flat), rate * Time.deltaTime);
            walker.RestorePitch(Mathf.MoveTowards(walker.ViewPitch, Mathf.Clamp(-Mathf.Atan2(sight.y, flat.magnitude) * Mathf.Rad2Deg, -30, 35), rate * .4f * Time.deltaTime));
        }

        void Hold(Vector3 face, float t)
        {
            figure.Presentation.Grasp(face, 1, 1);
            // His head is dragged round to the thing that has him.
            Face(face, 560);
            if (t > .18f && Controls.Get("Shove")?.WasPressedThisFrame() == true)
            {
                walker.GetComponent<CameraEffects>()?.Hit(Vector3.back, .3f);
                // A spent man still gets free. It only takes him longer.
                bool fresh = walker.Stamina && walker.Stamina.Current >= Effort;
                if (++shoves >= (fresh ? 1 : 3)) { BreakAway(true); return; }
                GameEvents.RaiseAudioCue(new("movement.cloth", face, .9f, .9f));
            }
            if (Time.time < biteAt) return;
            biteAt = Time.time + BiteEvery;
            var hand = figure.transform;
            Cry("drowned.click", .9f);
            health.TakeDamage(biteDamage, false, hand);
            if (phase != Phase.Hold) return;
            if (health.IsCaught) return;
            if (++bites >= Bites) BreakAway(false);
        }

        void BreakAway(bool shoved)
        {
            var loose = figure;
            var from = loose.Presentation.transform.position;
            Free(Pause);
            if (shoved)
            {
                walker.Stamina?.Spend(Mathf.Min(Effort, walker.Stamina.Current), 1.1f);
                walker.GetComponentInChildren<DanielViewmodel>()?.BracePush();
                walker.GetComponent<NoiseEmitter>()?.Emit(8);
                GameEvents.RaiseAudioCue(new("footstep.mud.land.02", from + Vector3.up * 1.25f, .9f, .8f));
                walker.GetComponent<CameraEffects>()?.Hit(Vector3.forward, .4f);
            }
            if (shoved) CrankStation.LetGo();
            walker.Stagger(walker.transform.position - from, 2.6f);
            loose.Repelled(true);
            loose.StepBack();
        }

        void Seek()
        {
            DrownedFigure nearest = null;
            float best = Notice;
            // The one he called by answering comes through the light. The rest still need the dark.
            int count = shore.Advancing ? shore.FinaleRoster.Length : 0;
            var callers = shore.Callers;
            for (int i = -callers.Count; i < count; i++)
            {
                var candidate = i < 0 ? callers[-i - 1].Figure : shore.FinaleRoster[i];
                if (!candidate || !candidate.CanGrasp || Time.time < candidate.SpentUntil || i < 0 && callers[-i - 1].Held) continue;
                float away = Distance(candidate);
                if (away >= best || Mathf.Abs(candidate.Presentation.transform.position.y - walker.transform.position.y) > .55f || !Clear(candidate)) continue;
                best = away;
                nearest = candidate;
            }
            if (!nearest) return;
            figure = nearest;
            figure.BeginGrasp();
            Enter(Phase.Warn);
            Cry("drowned.warn", .95f);
        }

        void Enter(Phase value) { phase = value; since = Time.time; }

        void Cry(string id, float gain)
        {
            var at = figure.Presentation.FacePoint;
            if (!SpatialAudio.Instance) return;
            SpatialAudio.Instance.Vocal(id + figure.Presentation.Voice, null, at, gain, figure.Presentation.transform);
        }

        float Distance(DrownedFigure other) => Vector3.ProjectOnPlane(other.Presentation.transform.position - walker.transform.position, Vector3.up).magnitude;

        bool Clear(DrownedFigure other) => !Physics.Linecast(other.Presentation.transform.position + Vector3.up * 1.25f, eye.transform.position - Vector3.up * .2f,
            CollisionLayers.PlayerClearanceMask & ~LayerMask.GetMask("Drowned", "Player", "Enemy", "Stalker"), QueryTriggerInteraction.Ignore);

        void Free(float rest)
        {
            if (phase == Phase.Idle) return;
            phase = Phase.Idle;
            next = Time.time + rest;
            if (figure)
            {
                if (!figure.Summoned) figure.SpentUntil = Time.time + (rest <= AfterMiss ? RootedMiss : RootedHold);
                figure.EndGrasp();
            }
            figure = null;
            if (walker) walker.UnlockControls(this);
        }
    }
}
