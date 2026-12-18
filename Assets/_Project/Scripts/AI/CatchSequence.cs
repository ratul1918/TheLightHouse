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
        [SerializeField] DialogueLine line=new("Daniel","No—!");
        [SerializeField, Min(.1f)] float fallSeconds = .88f;
        [SerializeField, Min(.18f)] float eyeHeight = .34f;
        [SerializeField, Range(0, 70)] float roll = 48f;
        [SerializeField, Range(0, 1)] float bloodOpacity = .72f;
        bool active;
        HudRoot hud;
        Transform eye;
        Vector3 upright;
        Quaternion gaze;
        UnityEngine.UI.Image wash;
        InjuryEdges edges;
        void OnEnable()
        {
            GameEvents.CatchRequested += Begin;
            GameEvents.PlayerRespawned += OnRespawned;
        }
        void OnDisable()
        {
            GameEvents.CatchRequested -= Begin;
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
        void Begin()
        {
            if (active || !player || player.IsHidden || player.IsCaught || player.IsRecoveringFromCheckpoint) return;
            StartCoroutine(Catch(stalker, true));
        }

        internal bool TryFatalHit(PlayerHealthState victim, Transform attacker)
        {
            if (!isActiveAndEnabled || active || victim != player || victim.IsCaught) return false;
            StartCoroutine(Catch(attacker, false));
            return true;
        }

        IEnumerator Catch(Transform attacker, bool caughtByCrane)
        {
            active = true; player.IsCaught = true; GameEvents.RaisePlayerDeath();
            var movement = player.GetComponent<FirstPersonController>();
            movement.LockControls(this, lockLook: true); movement.SetPeekLimits(0, 0);
            if (caughtByCrane)
            {
                GameEvents.RequestDialogue(new("Daniel", "(sharp choked gasp)") { duration = 1.0f });
                GameEvents.RequestDialogue(line);
            }
            float elapsed = 0;
            var options = GameSettingsManager.Instance?.CurrentOptions;
            bool reduced = options?.motionSicknessReduction == true || options?.reducedCameraShake == true;
            eye = movement.GetComponentInChildren<Camera>()?.transform;
            if (eye)
            {
                upright = eye.localPosition;
                gaze = eye.localRotation;
            }
            BeginImpact();
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float fall = Mathf.Clamp01(elapsed / fallSeconds);
                float impact = Mathf.SmoothStep(0, 1, fall * fall);
                if (!reduced && eye)
                {
                    if (attacker && fall < .32f)
                    {
                        var direction = Vector3.ProjectOnPlane(attacker.position - player.transform.position, Vector3.up);
                        if (direction.sqrMagnitude > .001f)
                            player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation,
                                Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
                    }
                    eye.localPosition = Vector3.Lerp(upright, new Vector3(0, eyeHeight, 0), impact);
                    eye.localRotation = Quaternion.Slerp(gaze, Quaternion.Euler(9, 0, roll), impact);
                }
                float hit = Mathf.SmoothStep(0, 1, elapsed / .13f);
                wash.color = new Color(.71f, .005f, .012f, bloodOpacity * hit * (1 - .26f * impact));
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
