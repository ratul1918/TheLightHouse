using System;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class PlayerHealthState : MonoBehaviour
    {
        [Header("Survival Health & Injury")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;
        [SerializeField] private float bleedRate = 1.2f;
        [SerializeField] private float lowHealthThreshold = 30f;
        [SerializeField] private float limpSpeedMultiplier = 0.65f;

        [Header("Respawn & Hiding")]
        [SerializeField] private Transform checkpoint;
        [SerializeField, Min(0f)] private float checkpointRecoverySeconds = 1.25f;
        private float protectedUntil;

        private FirstPersonController controller;
        private CharacterController capsule;
        DrownedManager drowned;
        [SerializeField, Min(0)] float collapseSeconds = .4f;
        [SerializeField, Min(0)] float collapseDrop = .68f;
        private Vector3 exitPosition;
        private Quaternion exitRotation;
        private bool isBleeding;

        public bool IsHidden { get; private set; }
        public bool IsCaught { get; set; }
        internal bool IsRecoveringFromCheckpoint => Time.time < protectedUntil;
        public Vector3 CheckpointPosition { get; private set; }
        internal Vector3 CoverEntrance => exitPosition;
        public HidingSpot CurrentSpot { get; private set; }

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public bool IsBleeding => isBleeding;
        public float NormalizedHealth => Mathf.Clamp01(currentHealth / maxHealth);

        public event Action<float, float> HealthChanged;
        public event Action<bool> BleedingChanged;

        private void Awake()
        {
            drowned = FindAnyObjectByType<DrownedManager>();
            controller = GetComponent<FirstPersonController>();
            capsule = GetComponent<CharacterController>();
            CheckpointPosition = checkpoint ? checkpoint.position : transform.position;
            currentHealth = maxHealth;
            HitBlood.Attach(this);
        }

        private void OnEnable()
        {
            GameEvents.HidingEntered += Enter;
            GameEvents.HidingExited += Exit;
            GameEvents.GameStateChanged += State;
        }

        private void OnDisable()
        {
            GameEvents.HidingEntered -= Enter;
            GameEvents.HidingExited -= Exit;
            GameEvents.GameStateChanged -= State;
        }

        [Serializable]
        sealed class Recovery
        {
            [Min(0)] public float delay = 15;
            [Min(0)] public float rate = 2;
            [Min(0)] public float limit = 70;
        }

        [SerializeField] Recovery story = new(), survival = new(), nightmare = new();
        [SerializeField, Min(0)] float bleedSeconds = 4;
        [SerializeField, Min(0)] float repeatHitGuard = .22f;
        [SerializeField, Range(0, 5)] float hitStagger = 3.4f;
        [SerializeField, Range(0, .5f)] float kneeDrop = .2f;
        float safeTime, bleedRemaining, nextHit;
        int dangerFrame = -2;
        internal bool RecoveryUnsafe => isBleeding || dangerFrame>=Time.frameCount-1;
        internal bool Recovering { get; private set; }
        internal bool MealConsumed { get; private set; }
        internal event Action<Vector3,float> Impact;
        internal event Action<float> Restored;

        internal void Danger()
        {
            dangerFrame = Time.frameCount;
            safeTime = 0;
            Recovering = false;
        }

        internal bool Suspended => IsCaught || Time.timeScale <= 0 ||
            LoadingScreenUI.Instance && LoadingScreenUI.Instance.IsVisible ||
            CinematicView.Current && CinematicView.Current.Busy;

        void LateUpdate()
        {
            if (Suspended) { Recovering = false; return; }
            if (controller) controller.MoveSpeedMultiplier = currentHealth <= lowHealthThreshold ? limpSpeedMultiplier : 1f;
            float dt = Time.deltaTime;
            if (isBleeding)
            {
                Danger();
                float tick = Mathf.Min(dt, bleedRemaining);
                bleedRemaining -= tick;
                if (bleedRemaining <= 0) StopBleeding();
                Lose(tick * bleedRate);
                return;
            }
            if (drowned && drowned.isActiveAndEnabled && drowned.Advancing) Danger();
            if (dangerFrame == Time.frameCount || IsRecoveringFromCheckpoint ||
                !IsHidden && controller && (!controller.MovementEnabled || controller.InteractionBlocked))
            {
                Recovering = false;
                return;
            }
            var difficulty = GameSettingsManager.Instance?.CurrentOptions?.difficulty ?? 1;
            var profile = difficulty == 0 ? story : difficulty == 2 ? nightmare : survival;
            float ceiling = Mathf.Min(maxHealth, profile.limit);
            safeTime += dt;
            float healing = Mathf.Min(dt, safeTime - profile.delay) * profile.rate;
            Recovering = healing > 0 && currentHealth > 0 && currentHealth < ceiling;
            if (Recovering) Heal(Mathf.Min(healing, ceiling - currentHealth));
        }

        public void TakeDamage(float damage, bool causeBleeding = false, Transform attacker = null)
            => ApplyImpact(damage,causeBleeding,attacker,null);

        internal void SiegeDamage(float damage,Vector3? breach)
            => ApplyImpact(damage,false,null,breach);

        void ApplyImpact(float damage,bool causeBleeding,Transform attacker,Vector3? breach)
        {
            if (Suspended || currentHealth <= 0 || !float.IsFinite(damage) || damage <= 0) return;
            Danger();
            if (attacker)
            {
                if (Time.time < nextHit || IsRecoveringFromCheckpoint) return;
                nextHit = Time.time + repeatHitGuard;
            }
            if (MiniGameScreen.IsOpen) MiniGameScreen.CancelCampaign(interrupted: true);
            CrankStation.LetGo();
            if (causeBleeding && bleedSeconds > 0)
            {
                bleedRemaining = bleedSeconds;
                if (!isBleeding) { isBleeding = true; BleedingChanged?.Invoke(true); }
            }
            Vector3 direction = transform.InverseTransformDirection((attacker ? attacker.position : breach ?? transform.position) - transform.position);
            direction.y = 0;
            Impact?.Invoke(direction.normalized, Mathf.Min(currentHealth, damage));
            // Anything with a direction is a blow. A bad landing has its own dip and only needs the gasp.
            if (controller && (attacker || breach.HasValue))
            {
                float force = Mathf.Clamp(damage / 25f, .5f, 1.6f);
                if (TryGetComponent<CameraEffects>(out var effects))
                {
                    effects.Land(controller.Settings.hardLandingSpeed * .55f * force, controller.Settings);
                    effects.Hit(direction, force);
                    effects.Buckle(kneeDrop * force);
                }
                controller.Stagger(transform.position - (attacker ? attacker.position : breach.Value), hitStagger * force);
                Vector3 chest = transform.position + Vector3.up * 1.2f;
                GameEvents.RaiseAudioCue(new("footstep.mud.land.01", chest, Mathf.Min(1, .72f * force), .74f));
                GameEvents.RaiseAudioCue(new("movement.cloth", chest, .8f, .85f));
            }
            if (damage < currentHealth)
            {
                GameEvents.RaiseAudioCue(new("daniel.hurt", Vector3.zero, .9f));
                GameEvents.RequestDialogue(new("Daniel", "(sharp choked gasp)") { duration = 1.2f });
            }
            breached = breach.HasValue;
            Lose(damage, attacker);
            breached = false;
        }

        bool breached;
        static bool fell;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => fell = false;

        internal enum Fate { Unknown, Crane, Drowned, Blood, Sea }
        internal Fate Ending { get; private set; }

        void Lose(float damage, Transform attacker = null)
        {
            Ending = attacker ? attacker.GetComponentInParent<StalkerAI>() ? Fate.Crane : Fate.Drowned :
                breached ? transform.position.y > 15 ? Fate.Drowned : Fate.Sea : isBleeding ? Fate.Blood : Fate.Unknown;
            currentHealth = Mathf.Max(0, currentHealth - damage);
            HealthChanged?.Invoke(currentHealth, maxHealth);
            if (currentHealth > 0) return;
            // Whatever killed him, he goes down the same way.
            fell = true;
            if (CatchSequence.For(this).TryFatalHit(this, attacker)) return;
            Die();
        }

        public void Heal(float amount)
        {
            if (IsCaught || currentHealth <= 0 || amount <= 0 || !float.IsFinite(amount)) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        internal void EatMeal(float amount)
        {
            if (MealConsumed || Suspended || amount <= 0 || currentHealth >= maxHealth) return;
            MealConsumed = true;
            float before = currentHealth;
            Heal(amount);
            Restored?.Invoke(currentHealth - before);
        }

        internal void CaptureVitals(MissionCheckpoint mission)
        {
            if (IsCaught || currentHealth <= 0) return;
            mission.hp = currentHealth;
            mission.bleed = bleedRemaining;
            mission.ateMeal = MealConsumed;
        }

        internal void RestoreVitals(MissionCheckpoint mission)
        {
            Danger();
            nextHit = 0;
            currentHealth = mission != null && mission.hp > 0 ? Mathf.Min(maxHealth, mission.hp) : maxHealth;
            MealConsumed = mission?.ateMeal == true;
            bleedRemaining = Mathf.Clamp(mission?.bleed ?? 0, 0, bleedSeconds);
            // A retry never hands back the wound that killed him.
            if (fell) { fell = false; currentHealth = maxHealth; bleedRemaining = 0; }
            isBleeding = bleedRemaining > 0;
            HealthChanged?.Invoke(currentHealth, maxHealth);
            BleedingChanged?.Invoke(isBleeding);
        }

        void StopBleeding()
        {
            bleedRemaining = 0;
            isBleeding = false;
            BleedingChanged?.Invoke(false);
        }

        public void ApplyBandage(float healAmount = 25f)
        {
            StopBleeding();
            Heal(healAmount);
        }

        private void Die()
        {
            if (IsCaught) return;
            IsCaught = true;
            if (controller)
            {
                controller.LockControls(this, lockLook: true);
            }
            GameEvents.RaisePlayerDeath();
            StartCoroutine(Collapse());
        }

        System.Collections.IEnumerator Collapse()
        {
            var options = GameSettingsManager.Instance?.CurrentOptions;
            var camera = controller ? controller.GetComponentInChildren<Camera>() : null;
            if (camera && options?.reducedCameraShake != true && options?.motionSicknessReduction != true)
            {
                var start = camera.transform.localPosition;
                float safeDrop=collapseDrop;
                float radius=Mathf.Max(.15f,camera.nearClipPlane*1.6f);
                if(Physics.SphereCast(camera.transform.position,radius,Vector3.down,out var floor,
                    collapseDrop,CollisionLayers.PlayerClearanceMask,QueryTriggerInteraction.Ignore))
                    safeDrop=Mathf.Max(0,floor.distance-.04f);
                for (float t = 0; t < collapseSeconds && IsCaught; t += Time.deltaTime)
                {
                    camera.transform.localPosition = start - Vector3.up * Mathf.SmoothStep(0,safeDrop,t / collapseSeconds);
                    yield return null;
                }
            }
            if (!IsCaught) yield break;
            var deathUI = DeathScreenUI.EnsureInstance();
            if (deathUI) deathUI.ShowDeath();
            else Respawn();
        }

        private void State(GameStateChangedEvent e)
        {
            if (e.Current == GameState.Storm || e.Current == GameState.Finale || e.Current == GameState.Dawn)
            {
                CheckpointPosition = transform.position;
                GameEvents.RaiseCheckpointReached(new(e.Current.ToString(), CheckpointPosition));
            }
        }

        public void SetCheckpoint(Vector3 position)
        {
            CheckpointPosition = position;
        }

        internal void BeginCheckpointRecovery() => protectedUntil = Time.time + checkpointRecoverySeconds;

        private void Enter(HidingEnteredEvent request)
        {
            var spot = request.Spot;
            if (IsHidden || IsCaught) return;
            exitPosition = transform.position;
            exitRotation = transform.rotation;
            CurrentSpot = spot;
            IsHidden = true;
            if (capsule) capsule.enabled = false;
            transform.SetPositionAndRotation(spot.Pose.position, spot.EntryRotation);
            if (controller)
            {
                controller.LockControls(this);
                controller.SetPeekLimits(spot.PeekYaw, spot.PeekPitch);
            }
            GameEvents.RaisePlayerHidden(new(true, spot.Id));
        }

        private void Exit()
        {
            if (!IsHidden) return;
            transform.SetPositionAndRotation(exitPosition, exitRotation);
            if (capsule) capsule.enabled = true;
            if (controller)
            {
                controller.SetPeekLimits(0, 0);
                controller.UnlockControls(this);
            }
            IsHidden = false;
            CurrentSpot = null;
            GameEvents.RaisePlayerHidden(new(false, ""));
        }

        public void Respawn()
        {
            Exit();
            if (capsule) capsule.enabled = false;
            transform.position = CheckpointPosition;
            if (capsule) capsule.enabled = true;
            IsCaught = false;
            BeginCheckpointRecovery();
            RestoreVitals(FindAnyObjectByType<SaveSystem>()?.Data.mission);
            if (controller)
            {
                controller.MoveSpeedMultiplier = 1.0f;
                controller.ResetControlLocks();
            }
            GameEvents.RaisePlayerRespawned();
        }
    }
}
