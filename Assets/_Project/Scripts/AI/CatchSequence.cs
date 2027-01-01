using System.Collections;
using UnityEngine;
namespace TheLightHouse
{
    public sealed class CatchSequence : MonoBehaviour
    {
        [SerializeField] PlayerHealthState player;
        [SerializeField] Transform stalker;
        [SerializeField] float duration=2.5f;
        [SerializeField, Min(0)] float faceSeconds=1.05f;
        [SerializeField] float turnSpeed=180;
        [SerializeField, Min(.1f)] float fallSeconds = .88f;
        [SerializeField, Min(0)] float screamSeconds = 1.75f;
        [SerializeField, Min(.18f)] float eyeHeight = .27f;
        [SerializeField, Range(.2f,1)] float turnFraction=.85f;
        [SerializeField, Range(-20,10)] float finalPitch=-4f;
        [SerializeField, Range(0, 90)] float roll = 74f;
        [SerializeField, Range(0, .2f)] float bounce = .06f;
        [SerializeField, Range(0, 1)] float bloodOpacity = .72f;
        [SerializeField, Range(0, .4f)] float impactTravel = .24f;
        [SerializeField, Range(0,.4f)] float extraSetback=.16f;
        [SerializeField, Min(.05f)] float cameraRadius = .18f;
        bool active;
        HudRoot hud;
        Transform eye;
        Vector3 upright;
        Quaternion gaze, fallGaze;
        Vector3 fallFrom;
        UnityEngine.UI.Image wash;
        InjuryEdges edges;
        void OnEnable()
        {

            GameEvents.PlayerRespawned += OnRespawned;
        }
        void OnDisable()
        {

            GameEvents.PlayerRespawned -= OnRespawned;
            OnRespawned();
            if (player && player.TryGetComponent<FirstPersonController>(out var movement))
                movement.UnlockControls(this);
        }
        void OnRespawned()
        {
            Held = null;
            StopAllCoroutines();
            if (eye)
            {
                eye.SetLocalPositionAndRotation(upright, gaze);
                eye = null;
            }
            if (hud) hud.SetEpiloguePresentation(false);
            hud = null;
            if (wash && wash.canvas) Destroy(wash.canvas.gameObject);
            wash = null;
            active = false;
        }

        void BeginImpact()
        {
            hud = FindAnyObjectByType<HudRoot>();
            if (hud) hud.SetEpiloguePresentation(true);
            var canvas = new GameObject("Catch impact", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            T Layer<T>() where T : UnityEngine.UI.Graphic
            {
                var layer = new GameObject(typeof(T).Name, typeof(RectTransform)).AddComponent<T>();
                layer.transform.SetParent(canvas.transform, false);
                layer.rectTransform.anchorMin = Vector2.zero;
                layer.rectTransform.anchorMax = Vector2.one;
                layer.rectTransform.offsetMin = layer.rectTransform.offsetMax = Vector2.zero;
                layer.raycastTarget = false;
                return layer;
            }
            wash = Layer<UnityEngine.UI.Image>();
            edges = Layer<InjuryEdges>();
        }
        // The last thing he sees is the face, held close, before his legs go.
        IEnumerator Face(Transform attacker)
        {
            var rig = System.Array.Find(attacker.GetComponentsInChildren<Animator>(), a => a.isHuman && a.isActiveAndEnabled);
            var face = rig ? rig.GetBoneTransform(HumanBodyBones.Head) : null;
            if (!face) yield break;
            var from = eye.localPosition;
            Held = attacker;
            int solid = CollisionLayers.PlayerClearanceMask | LayerMask.GetMask("Props");
            for (float t = 0; t < faceSeconds; t += Time.deltaTime)
            {
                var target = face.position + Vector3.up * .07f;
                var flat = Vector3.ProjectOnPlane(target - player.transform.position, Vector3.up);
                if (flat.sqrMagnitude > .01f)
                    player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, Quaternion.LookRotation(flat), 520 * Time.deltaTime);
                var home = eye.parent.TransformPoint(from);
                var sight = target - home;
                float pull = Mathf.SmoothStep(0, 1, t / .3f), near = Mathf.Clamp(sight.magnitude - .62f, 0, .5f);
                float room = Physics.SphereCast(home, cameraRadius, sight.normalized, out var wall, near, solid, QueryTriggerInteraction.Ignore) &&
                    !wall.transform.IsChildOf(attacker) ? Mathf.Max(0, wall.distance - .03f) : near;
                float shake = (1 - t / faceSeconds) * .012f;
                eye.position = home + sight.normalized * (room * pull) + new Vector3(Mathf.Sin(t * 61), Mathf.Sin(t * 47 + 1), 0) * shake;
                eye.rotation = Quaternion.Slerp(eye.rotation, Quaternion.LookRotation(target - eye.position), 1 - Mathf.Exp(-16 * Time.deltaTime));
                wash.color = new Color(.55f, .009f, .015f, bloodOpacity * .45f * Mathf.Exp(-t * 5));
                edges.Draw(.7f, 0, Vector2.zero);
                yield return null;
            }
            Held = null;
            fallGaze = eye.localRotation;
            fallFrom = eye.localPosition;
        }

        /// <summary>Whoever has him by the collar while the camera is held on the face.</summary>
        internal static Transform Held { get; private set; }

        // Act I has no attacker and so no sequence of its own, but a fall can still kill him there.
        internal static CatchSequence For(PlayerHealthState victim)
        {
            if (FindAnyObjectByType<CatchSequence>() is { } placed) return placed;
            var made = new GameObject("Catch Sequence").AddComponent<CatchSequence>();
            made.player = victim;
            return made;
        }

        internal bool TryFatalHit(PlayerHealthState victim, Transform attacker)
        {
            if (!isActiveAndEnabled || active || !victim || victim.CurrentHealth>0 || victim != player || victim.IsCaught) return false;
            StartCoroutine(Catch(attacker));
            return true;
        }

        IEnumerator Catch(Transform attacker)
        {
            active = true; player.IsCaught = true; GameEvents.RaisePlayerDeath();
            var movement = player.GetComponent<FirstPersonController>();
            movement.LockControls(this, lockLook: true); movement.SetPeekLimits(0, 0);
            float elapsed = 0;
            var options = GameSettingsManager.Instance?.CurrentOptions;
            bool reduced = options?.motionSicknessReduction == true || options?.reducedCameraShake == true;
            eye = movement.GetComponentInChildren<Camera>()?.transform;
            if (eye)
            {
                fallFrom = upright = eye.localPosition;
                fallGaze = gaze = eye.localRotation;
            }
            int surfaces=CollisionLayers.PlayerClearanceMask | LayerMask.GetMask("Props");
            BeginImpact();
            // He screams as the blow lands. What is left of his breath goes out of him on the floor.
            GameEvents.RaiseAudioCue(new("daniel.scream", Vector3.zero, 1));
            GameEvents.RequestDialogue(new("Daniel", "(screams)") { duration = 1.8f, always = true });
            float screamed = Time.time;
            bool spent = false;
            if (!reduced && eye && attacker) yield return Face(attacker);
            bool landed = false;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                if (!landed && elapsed >= fallSeconds)
                {
                    landed = true;
                    var floor = player.transform.position + Vector3.up * .1f;
                    GameEvents.RaiseAudioCue(new("footstep.mud.land.01", floor, 1, .62f));
                    GameEvents.RaiseAudioCue(new("movement.cloth", floor, 1, .7f));
                    GameEvents.RaiseAudioCue(new("crane.blow", floor, .8f, .62f));
                    PadResponse.Pulse(.9f, .4f, .22f);
                }
                if (landed && !spent && elapsed > fallSeconds + .25f && Time.time - screamed > screamSeconds)
                {
                    spent = true;
                    GameEvents.RaiseAudioCue(new("daniel.last", Vector3.zero, 1));
                }
                float fall = Mathf.Clamp01(elapsed / fallSeconds);
                float impact = Mathf.SmoothStep(0, 1, fall * fall);
                if (!reduced && eye)
                {
                    if (attacker && fall < turnFraction)
                    {
                        var direction = Vector3.ProjectOnPlane(attacker.position - player.transform.position, Vector3.up);
                        if (direction.sqrMagnitude > .001f)
                            player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation,
                                Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
                    }
                    var origin = eye.parent.TransformPoint(fallFrom);
                    // The head comes off the boards once, then lies still.
                    float after = Mathf.Clamp01((elapsed - fallSeconds) / .34f);
                    float lift = bounce * Mathf.Sin(after * Mathf.PI);
                    var target = eye.parent.TransformPoint(new Vector3(0,eyeHeight + lift,0));
                    var point = Vector3.Lerp(origin,target,impact);
                    if (attacker)
                    {
                        var back = Vector3.ProjectOnPlane(player.transform.position-attacker.position,Vector3.up).normalized;
                        point += back * (impactTravel + extraSetback) * Mathf.SmoothStep(0,1,elapsed/.22f);
                    }
                    // Sweep the whole diagonal. Casting only backward from the low endpoint misses stair treads.
                    var path = point-origin;
                    if (path.sqrMagnitude>.00001f && Physics.SphereCast(origin,cameraRadius,path.normalized,
                        out var obstacle,path.magnitude,surfaces,QueryTriggerInteraction.Ignore))
                        point = origin + path.normalized*Mathf.Max(0,obstacle.distance-.02f);
                    eye.position = point;
                    eye.localRotation = Quaternion.Slerp(fallGaze, Quaternion.Euler(finalPitch, 0, roll - lift * 70), impact);
                }
                float hit = Mathf.SmoothStep(0, 1, elapsed / .13f);
                wash.color = new Color(.55f, .009f, .015f, bloodOpacity * hit * (.62f - .34f * impact));
                edges.Draw(.85f * hit, 0, Vector2.zero);
                yield return null;
            }
            // Hand off to the menu's own translucent backdrop so buttons stay clear.
            Destroy(wash.canvas.gameObject);
            wash = null;
            var deathUI = DeathScreenUI.EnsureInstance();
            if (deathUI) deathUI.ShowDeath();
            else player.Respawn();
        }
    }
}
