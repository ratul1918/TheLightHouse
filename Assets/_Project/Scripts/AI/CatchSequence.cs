using System.Collections;
using UnityEngine;
namespace TheLightHouse
{
    public sealed class CatchSequence : MonoBehaviour
    {
        [SerializeField] PlayerHealthState player;
        [SerializeField] Transform stalker;
        [SerializeField] float duration=2;
        [SerializeField] float turnSpeed=180;
        [SerializeField, Min(.1f)] float fallSeconds = .88f;
        [SerializeField, Min(.18f)] float eyeHeight = .62f;
        [SerializeField, Range(.2f,1)] float turnFraction=.85f;
        [SerializeField, Range(-20,10)] float finalPitch=-9f;
        [SerializeField, Range(0, 70)] float roll = 48f;
        [SerializeField, Range(0, 1)] float bloodOpacity = .72f;
        [SerializeField, Range(0, .4f)] float impactTravel = .24f;
        [SerializeField, Range(0,.4f)] float extraSetback=.16f;
        [SerializeField, Min(.05f)] float cameraRadius = .18f;
        bool active;
        HudRoot hud;
        Transform eye;
        Vector3 upright;
        Quaternion gaze;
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
                upright = eye.localPosition;
                gaze = eye.localRotation;
            }
            int surfaces=CollisionLayers.PlayerClearanceMask | LayerMask.GetMask("Props");
            BeginImpact();
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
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
                    var origin = eye.parent.TransformPoint(upright);
                    var target = eye.parent.TransformPoint(new Vector3(0,eyeHeight,0));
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
                    eye.localRotation = Quaternion.Slerp(gaze, Quaternion.Euler(finalPitch, 0, roll), impact);
                }
                float hit = Mathf.SmoothStep(0, 1, elapsed / .13f);
                wash.color = new Color(.55f, .009f, .015f, bloodOpacity * hit * (.78f - .36f * impact));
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
