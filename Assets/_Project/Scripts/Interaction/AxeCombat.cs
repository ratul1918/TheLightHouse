using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public sealed class AxeCombat : MonoBehaviour
    {
        [Header("Weapon Stats")]
        [SerializeField] private float lightDamage = 25f;
        [SerializeField] private float heavyDamage = 55f;
        [SerializeField] private float shoveDamage = 10f;
        [SerializeField] private float attackRange = 1.85f;
        [SerializeField] private float attackRadius = 0.35f;
        [SerializeField] private LayerMask hitLayers = ~0;

        [Header("Stamina Costs")]
        [SerializeField] private float lightStaminaCost = 15f;
        [SerializeField] private float heavyStaminaCost = 35f;
        [SerializeField] private float shoveStaminaCost = 20f;
        [SerializeField] private float blockStaminaCostPerHit = 15f;
        [SerializeField, Range(0f, 90f)] private float blockHalfAngle = 60f;

        [Header("Durability")]
        [SerializeField] private WeaponDurability durability;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private FirstPersonArms arms;
        [SerializeField] private PlayerStamina stamina;
        [SerializeField] private NoiseEmitter noiseEmitter;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip swingSound;
        [SerializeField] private AudioClip heavySwingSound;
        [SerializeField] private AudioClip fleshImpactSound;
        [SerializeField] private AudioClip woodImpactSound;
        [SerializeField] private AudioClip blockImpactSound;

        private AudioSource audioSource;
        [SerializeField] private GameObject equippedVisual;
        [SerializeField] private Key shoveKey = Key.F;
        private GameObject axeModel;
        private DanielViewmodel daniel;
        private bool isAttacking;
        [SerializeField,Min(0)] float guardDrain=7, perfectCost=7, perfectWindow=.23f, guardReset=.4f;
        float raisedAt, nextGuard;
        bool spentGuard;
        private bool isBlocking;
        private float attackHoldTimer;
        private bool isHoldingAttack;
        private bool attackButtonDown;
        private bool shoveButtonDown;
        private readonly RaycastHit[] hitResults = new RaycastHit[16];
        readonly Collider[] insideSwing = new Collider[8];

        public bool IsBlocking => isBlocking;
        public bool IsEquipped { get; private set; } = true;
        public WeaponDurability Durability => durability;
        internal bool CanHolster => !isAttacking && !isHoldingAttack;
        private FirstPersonController campaignPlayer;

        private void Awake()
        {
            if (gameObject.scene.name.StartsWith("Act") || GetComponent<CampaignAxeEquipment>()) { enabled=false; return; }
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
            if (!arms) arms = GetComponentInChildren<FirstPersonArms>();
            if (!stamina) stamina = GetComponent<PlayerStamina>();
            if (!noiseEmitter) noiseEmitter = GetComponent<NoiseEmitter>();
            if (!durability) durability = GetComponent<WeaponDurability>();
            if (!durability) durability = gameObject.AddComponent<WeaponDurability>();

            audioSource = GetComponent<AudioSource>();
            if (!audioSource) audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.spatialBlend = 0.5f;

            daniel = GetComponentInChildren<DanielViewmodel>();
            if (daniel && !daniel.IsReady) daniel = null;
            BuildAxeModel();
            axeModel.SetActive(isActiveAndEnabled && IsEquipped);
            if (daniel)
            {
                var visual = axeModel.GetComponentInChildren<GameplayPropVisual>();
                var grip = visual ? visual.Anchor("MainGrip") : null;
                daniel.AttachProp(axeModel.transform, grip, false, Quaternion.Euler(6f,0f,-23f));
                daniel.BindAxe(this, axeModel, grip, visual ? visual.Anchor("SupportGrip") : null);
            }
        }

        private void BuildAxeModel()
        {
            if (axeModel) return;

            Transform mount = arms && arms.RightHandSocket ? arms.RightHandSocket : (cameraTransform ? cameraTransform : transform);
            axeModel = new GameObject("FireAxe_Model");
            axeModel.transform.SetParent(mount, false);
            axeModel.transform.localPosition = new Vector3(0.04f, 0.05f, 0.12f);
            axeModel.transform.localRotation = Quaternion.Euler(15f, -10f, 45f);

            if (equippedVisual)
            {
                Instantiate(equippedVisual, axeModel.transform, false);
                return;
            }

            // Handle (Hickory Wood)
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            handle.name = "Axe_Handle";
            handle.transform.SetParent(axeModel.transform, false);
            handle.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            handle.transform.localScale = new Vector3(0.035f, 0.42f, 0.035f);
            DestroyImmediate(handle.GetComponent<Collider>());
            var woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            woodMat.color = new Color(0.42f, 0.28f, 0.18f);
            handle.GetComponent<Renderer>().sharedMaterial = woodMat;

            // Axe Head (Red Iron)
            var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
            head.name = "Axe_Head";
            head.transform.SetParent(axeModel.transform, false);
            head.transform.localPosition = new Vector3(0.055f, 0.24f, 0f);
            head.transform.localScale = new Vector3(0.12f, 0.12f, 0.032f);
            DestroyImmediate(head.GetComponent<Collider>());
            var headMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            headMat.color = new Color(0.65f, 0.15f, 0.12f); // Red maritime fire axe
            head.GetComponent<Renderer>().sharedMaterial = headMat;

            // Cutting Edge
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.name = "Axe_BladeEdge";
            blade.transform.SetParent(head.transform, false);
            blade.transform.localPosition = new Vector3(0.55f, 0f, 0f);
            blade.transform.localScale = new Vector3(0.2f, 1.15f, 0.5f);
            DestroyImmediate(blade.GetComponent<Collider>());
            var bladeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            bladeMat.color = new Color(0.85f, 0.88f, 0.9f); // Steel edge
            blade.GetComponent<Renderer>().sharedMaterial = bladeMat;
        }

        private void OnEnable() { if (gameObject.scene.name.StartsWith("Act")) { enabled=false; return; } if (axeModel) axeModel.SetActive(IsEquipped); }
        private void OnDisable()
        {
            StopAllCoroutines();
            isAttacking=false;
            if (axeModel) axeModel.SetActive(false);
            isBlocking = false;
            isHoldingAttack = false;
            attackButtonDown = false;
            shoveButtonDown = false;
            if (daniel) daniel.CancelAxeBlock();
        }

        private void Update()
        {
            var mouse = Mouse.current;
            var shove = Keyboard.current?[shoveKey];
            bool attackPressed = mouse?.leftButton.isPressed == true;
            bool attackStarted = (attackPressed && !attackButtonDown) || mouse?.leftButton.wasPressedThisFrame == true;
            bool shovePressed = shove?.isPressed == true;
            bool shoveStarted = (shovePressed && !shoveButtonDown) || shove?.wasPressedThisFrame == true;
            attackButtonDown = attackPressed;
            shoveButtonDown = shovePressed;
            if (!IsEquipped || isAttacking || mouse == null || (campaignPlayer && campaignPlayer.InteractionBlocked) ||
                (daniel && daniel.EquipmentInteraction))
            {
                isHoldingAttack = false;
                ReleaseBlock();
                return;
            }
            if (!mouse.rightButton.isPressed) spentGuard=false;
            // A broken guard requires release. Stamina cannot refill behind a raised axe.
            if (mouse.rightButton.isPressed)
            {
                isHoldingAttack = false;
                if (spentGuard || Time.time<nextGuard) return;
                if (stamina && guardDrain>0)
                {
                    stamina.Spend(guardDrain*Time.deltaTime,1);
                    if(stamina.Current<=0){ spentGuard=true; ReleaseBlock(); return; }
                }
                if (!isBlocking)
                {
                    raisedAt=Time.time;
                    isBlocking = true;
                    if (arms) arms.AnimateBlock(true);
                    if (daniel) daniel.AxePose(DanielCue.AxeBlock,float.PositiveInfinity);
                }
                return;
            }
            ReleaseBlock();

            if (shoveStarted)
            {
                if (CanAffordStamina(shoveStaminaCost))
                {
                    StartCoroutine(ExecuteShove());
                    return;
                }
            }

            // Attack handling (Left click - tap for light, hold for heavy)
            if (attackStarted && !isAttacking)
            {
                isHoldingAttack = true;
                attackHoldTimer = 0f;
            }

            if (isHoldingAttack && !isAttacking)
            {
                attackHoldTimer += Time.deltaTime;
                if (!attackPressed)
                {
                    isHoldingAttack = false;
                    if (attackHoldTimer >= 0.35f)
                    {
                        if (CanAffordStamina(heavyStaminaCost))
                            StartCoroutine(ExecuteHeavySwing());
                    }
                    else
                    {
                        if (CanAffordStamina(lightStaminaCost))
                            StartCoroutine(ExecuteLightSwing());
                    }
                }
            }
        }

        private void ReleaseBlock()
        {
            if (!isBlocking) return;
            nextGuard=Time.time+guardReset;
            isBlocking = false;
            if (arms) arms.AnimateBlock(false);
            if (daniel) daniel.CancelAxeBlock();
        }

        private bool CanAffordStamina(float cost)
        {
            return stamina == null || stamina.Current >= cost;
        }

        private IEnumerator ExecuteLightSwing()
        {
            isAttacking = true;
            ConsumeStamina(lightStaminaCost);
            EmitNoise(0.4f);

            if (swingSound && audioSource) audioSource.PlayOneShot(swingSound, 0.8f);

            float duration = 0.38f;
            if (daniel) daniel.AxePose(DanielCue.AxeLightAttack,duration);
            float elapsed = 0f;
            bool hitDetected = false;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                if (arms) arms.AnimateLightSwing(progress);

                if (!hitDetected && progress >= 0.42f)
                {
                    hitDetected = true;
                    PerformHitCheck(lightDamage * (durability ? durability.DamageMultiplier : 1f), false);
                }
                yield return null;
            }

            if (arms) arms.AnimateLightSwing(0f);
            isAttacking = false;
        }

        private IEnumerator ExecuteHeavySwing()
        {
            isAttacking = true;
            ConsumeStamina(heavyStaminaCost);
            EmitNoise(0.7f);

            if (heavySwingSound && audioSource) audioSource.PlayOneShot(heavySwingSound, 1f);

            float duration = 0.72f;
            if (daniel) daniel.AxePose(DanielCue.AxeHeavyAttack,duration);
            float elapsed = 0f;
            bool hitDetected = false;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                if (arms) arms.AnimateHeavySwing(progress);

                if (!hitDetected && progress >= 0.48f)
                {
                    hitDetected = true;
                    PerformHitCheck(heavyDamage * (durability ? durability.DamageMultiplier : 1f), true);
                }
                yield return null;
            }

            if (arms) arms.AnimateHeavySwing(0f);
            isAttacking = false;
        }

        private IEnumerator ExecuteShove()
        {
            isAttacking = true;
            ConsumeStamina(shoveStaminaCost);
            EmitNoise(0.3f);

            float duration = 0.32f;
            if (daniel) daniel.AxePose(DanielCue.AxeShove,duration);
            float elapsed = 0f;
            bool hitDetected = false;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                if (arms) arms.AnimateShove(progress);

                if (!hitDetected && progress >= 0.35f)
                {
                    hitDetected = true;
                    PerformHitCheck(shoveDamage, true); // Shove staggers
                }
                yield return null;
            }

            if (arms) arms.AnimateShove(0f);
            isAttacking = false;
        }

        private void PerformHitCheck(float damage, bool isHeavy)
        {
            if (!cameraTransform) return;

            Vector3 origin = cameraTransform.position;
            Vector3 direction = cameraTransform.forward;
            int count = Physics.SphereCastNonAlloc(origin, attackRadius, direction, hitResults, attackRange, hitLayers, QueryTriggerInteraction.Ignore);

            if (count == hitResults.Length) return;
            float limit = attackRange;
            Collider nearest = null;
            Vector3 point = origin + direction * limit;
            for (int i = 0; i < count; i++)
            {
                var hit = hitResults[i];
                if (hit.collider.transform.IsChildOf(transform) || hit.distance >= limit) continue;
                nearest = hit.collider;
                limit = hit.distance;
                point = hit.point;
            }

            int mask = hitLayers.value & LayerMask.GetMask("Stalker");
            // The guard can stop Crane inside the starting sphere. A sweep alone misses initial overlaps.
            int overlaps = Physics.OverlapSphereNonAlloc(origin, attackRadius, insideSwing, mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < overlaps; i++)
            {
                var body = insideSwing[i];
                if (body.GetComponentInParent<StalkerAI>() is not { } enemy) continue;
                var toward = body.bounds.center - origin;
                if (Vector3.Dot(direction, toward.normalized) < .38f || toward.magnitude > attackRange) continue;
                if (Physics.Raycast(origin, toward.normalized, toward.magnitude, CollisionLayers.PlayerClearanceMask & ~mask |
                    LayerMask.GetMask("Props"), QueryTriggerInteraction.Ignore)) continue;
                Impact(enemy, body.ClosestPoint(origin), direction, damage, isHeavy);
                return;
            }
            if (Physics.SphereCast(origin, attackRadius, direction, out var contact, limit, mask, QueryTriggerInteraction.Collide)
                && contact.collider.GetComponentInParent<StalkerAI>() is { } crane)
            {
                Impact(crane, contact.point, direction, damage, isHeavy);
                return;
            }
            if (!nearest) return;
            if (nearest.GetComponentInParent<IDamageable>() is { } target)
                Impact(target, point, direction, damage, isHeavy);
            else if (nearest.GetComponentInParent<DrownedFigure>() is { } drowned)
            {
                drowned.StepBack();
                if (durability) durability.Consume(1);
                PlayImpactAudio(fleshImpactSound);
            }
            else
            {
                PlayImpactAudio(woodImpactSound);
                EmitNoise(.6f);
            }
        }

        private void Impact(IDamageable target, Vector3 point, Vector3 direction, float damage, bool isHeavy)
        {
            target.TakeHit(damage, point, direction, isHeavy);
            if (durability) durability.Consume(1);
            PlayImpactAudio(fleshImpactSound);
            EmitNoise(.9f);
        }

        private void PlayImpactAudio(AudioClip clip)
        {
            if (clip && audioSource)
                audioSource.PlayOneShot(clip, 0.9f);
        }

        private void ConsumeStamina(float cost)
        {
            if (stamina) stamina.Spend(cost, 1.0f);
        }

        [SerializeField,Min(1)] float impactRadius=17f;
        private void EmitNoise(float intensity)
        {
            if (noiseEmitter) noiseEmitter.Emit(intensity*impactRadius);
        }

        public bool TryBlock(float incomingDamage, out float reducedDamage)
        {
            if (SpendBlock())
            {
                reducedDamage = incomingDamage * 0.3f; // 70% damage reduction
                return true;
            }

            reducedDamage = incomingDamage;
            return false;
        }

        internal bool TryBlockContact(Vector3 attackerPosition)
        {
            Vector3 direction = Vector3.ProjectOnPlane(attackerPosition - transform.position, Vector3.up);
            Transform view = cameraTransform ? cameraTransform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up);
            return direction.sqrMagnitude > Mathf.Epsilon &&
                Vector3.Angle(forward, direction) <= blockHalfAngle && SpendBlock();
        }

        private bool SpendBlock()
        {
            float cost=Time.time-raisedAt<=perfectWindow ? Mathf.Min(perfectCost,blockStaminaCostPerHit) : blockStaminaCostPerHit;
            if (!isActiveAndEnabled || !IsEquipped || !isBlocking ||
                (campaignPlayer && campaignPlayer.InteractionBlocked) ||
                (daniel && daniel.EquipmentInteraction) ||
                !CanAffordStamina(cost))
                return false;

            ConsumeStamina(cost);
            PlayImpactAudio(blockImpactSound);
            return true;
        }
    }
}
