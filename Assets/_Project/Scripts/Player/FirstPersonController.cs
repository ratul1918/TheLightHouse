using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(NoiseEmitter))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        private const float MovementInputThreshold = 0.01f;

        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string lookActionName = "Look";
        [SerializeField] private string sprintActionName = "Sprint";
        [SerializeField] private string crouchActionName = "Crouch";

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private NoiseEmitter noiseEmitter;
        [SerializeField] private FlashlightController flashlight;

        [SerializeField] private PlayerMovementSettings settings;
        [SerializeField] private string jumpActionName = "Jump";
        [SerializeField] private string leanLeftActionName = "LeanLeft";
        [SerializeField] private string leanRightActionName = "LeanRight";
        [SerializeField] private string debugActionName = "MovementDebug";
        private InputAction jumpAction, leanLeftAction, leanRightAction, debugAction;
        private PlayerStamina stamina;
        private HeadBob bob;
        internal float VisualStride => bob ? bob.Stride : 0f;
        internal HeadBob GaitClock => bob;
        private CameraEffects effects;
        private FootstepSystem footsteps;
        private FootstepSurface surface;
        private Lean lean;
        private FallDamageSafety safety;
        private PlayerDebugPanel debugPanel;
        private Vector3 horizontalVelocity;
        private float lastGroundedTime = float.NegativeInfinity;
        private float lastJumpTime = float.NegativeInfinity;
        private bool lookLocked;
        private readonly PlayerControlLocks controlLocks = new();
        private bool LookLocked => lookLocked || controlLocks.LookLocked;
        private float peekYawLimit, peekPitchLimit, peekYaw, peekPitchCenter;
        public void SetPeekLimits(float yaw, float pitchLimit)
        {
            peekYawLimit=yaw;peekPitchLimit=pitchLimit;peekYaw=0f;peekPitchCenter=0f;pitch=0f;
        }
        internal void ReleasePeek()
        {
            peekYawLimit=peekPitchLimit=peekYaw=peekPitchCenter=0;
            if(cameraTransform) pitch=Mathf.DeltaAngle(0,cameraTransform.localEulerAngles.x);
        }

        internal void FramePeek(Vector3 focus)
        {
            peekYaw = 0f;
            FollowPeek(focus, false);
        }

        internal void FollowPeek(Vector3 focus, bool retainPitch = true)
        {
            Vector3 direction = focus - cameraTransform.position;
            Vector3 flat = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (flat.sqrMagnitude <= .01f) return;

            transform.rotation = Quaternion.AngleAxis(peekYaw, Vector3.up) * Quaternion.LookRotation(flat);
            float offset = retainPitch ? pitch - peekPitchCenter : 0f;
            peekPitchCenter = Mathf.Clamp(Mathf.Atan2(-direction.y, flat.magnitude) * Mathf.Rad2Deg,
                settings.minimumPitch, settings.maximumPitch);
            pitch = Mathf.Clamp(peekPitchCenter + offset,
                settings.minimumPitch, settings.maximumPitch);
        }
        private bool hidden;
        private bool crouching;
        private bool sprinting;
        private bool movementEnabled = true;
        public bool InteractionBlocked => hidden || LookLocked || Time.timeScale == 0f;
        public float Speed { get; private set; }
        public bool Grounded { get; private set; }
        TidalFooting tide;
        internal bool IsSprinting => sprinting;
        internal bool IsCrouching => crouching;
        internal bool IsHidden => hidden;
        internal float VerticalSpeed => verticalVelocity;
        public PlayerStamina Stamina => stamina;
        internal float ViewPitch => pitch;
        internal void RestorePitch(float value)
        {
            pitch = Mathf.Clamp(value, settings.minimumPitch, settings.maximumPitch);
            if (cameraTransform) cameraTransform.localRotation = Quaternion.Euler(pitch,0,0);
        }
        public FootstepSurface Surface => surface;
        public PlayerMovementSettings Settings => settings;
        private CharacterController characterController;
        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction sprintAction;
        private InputAction crouchAction;
        private float verticalVelocity;
        private float pitch;
        private float lookSensitivityMultiplier=1f;
        private bool invertY;
        private FirstPersonArms arms;
        public float MoveSpeedMultiplier { get; set; } = 1f;
        public float LookSensitivityMultiplier => lookSensitivityMultiplier;
        public bool InvertY => invertY;
        public FirstPersonArms Arms => arms;
        public FlashlightController Flashlight => flashlight;
        internal InputAction MiniGameMoveInput => moveAction;
        internal bool AllowsDevicePose(Behaviour owner) =>
            movementEnabled && !hidden && !lookLocked && Time.timeScale > 0 && controlLocks.AllowsOnly(owner);
        internal InputAction ChartInput => inputActions?.FindAction("Player/Map");
        internal bool CanReadChart(Behaviour owner) => movementEnabled && !hidden && !lookLocked && controlLocks.AllowsOnly(owner);
        internal InputAction FlashlightInput => inputActions?.FindActionMap(actionMapName)?.FindAction("Flashlight");
        public FPVFlashlightHandsController FpvHands => GetComponentInChildren<FPVFlashlightHandsController>();
        public void ApplyOptions(float sensitivityMultiplier,bool disableBobAndFov,bool invert=false)
        {
            lookSensitivityMultiplier=Mathf.Max(.01f,sensitivityMultiplier);
            if (!settings) settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            if (!settings) settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            settings.disableBobAndFov=disableBobAndFov;
            invertY=invert;
        }
        public bool MovementEnabled
        {
            get => movementEnabled && !controlLocks.MovementLocked;
            set { movementEnabled = value; if (!value) { horizontalVelocity = Vector3.zero; lastJumpTime = float.NegativeInfinity; } }
        }
        public void SetMovementLocked(bool locked) => MovementEnabled = !locked;
        public void SetLookLocked(bool locked) => lookLocked = locked;
        public void LockControls(Behaviour owner, bool lockLook = false, bool timed = false)
        {
            controlLocks.ClaimControls(owner, lockLook, timed ? settings.transientLockTimeout : 0f);
            horizontalVelocity = Vector3.zero;
            lastJumpTime = float.NegativeInfinity;
        }

        internal bool AllowsInventoryAction(JournalUI journal) => journal && journal.IsOpen &&
            !hidden && !lookLocked && controlLocks.AllowsInventoryAction(journal);

        public void UnlockControls(Behaviour owner) => controlLocks.Release(owner);

        public void ResetControlLocks()
        {
            if(Escape && Escape.Active)Escape.Release(false);
            controlLocks.Clear();
            MovementEnabled = true;
            lookLocked = false;
            SetPeekLimits(0f, 0f);
        }

        public bool TryUnstuck()
        {
            if (Escape && Escape.Active || !characterController || !characterController.enabled || hidden ||
                GetComponent<PlayerHealthState>() is { IsCaught: true }) return false;
            safety.Unstuck(characterController, settings);
            ResetMotion();
            return true;
        }

        // A blow borrows the walking velocity. Normal deceleration, walls and
        // the shoreline limit still apply, so it can never throw Daniel through one.
        internal void Stagger(Vector3 away, float speed)
        {
            away.y = 0;
            if (!MovementEnabled || hidden || !Grounded || Escape && Escape.Active || away.sqrMagnitude < .0001f) return;
            horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity * .35f + away.normalized * speed, settings.sprintSpeed);
        }

        private void ResetMotion()
        {
            verticalVelocity = 0f;
            horizontalVelocity = Vector3.zero;
            bob.ResetPhase();
            lastJumpTime = lastGroundedTime = float.NegativeInfinity;
        }

        private void ResetTransientLocks(GameStateChangedEvent state) => controlLocks.Refresh(resetTransient: true);

        private void Hidden(PlayerHiddenEvent e) { hidden = e.IsHidden; if (hidden) horizontalVelocity = Vector3.zero; }
        private T Ensure<T>() where T : Component => GetComponent<T>() ?? gameObject.AddComponent<T>();

        private void Awake()
        {
            if (Time.timeScale <= 0f) Time.timeScale = 1.0f;
            characterController = GetComponent<CharacterController>();
            CollisionLayers.SetLayer(gameObject, "Player");
            if (cameraTransform) pitch = Mathf.DeltaAngle(0f, cameraTransform.localEulerAngles.x);
            noiseEmitter ??= GetComponent<NoiseEmitter>();

            if (!settings) settings = Resources.Load<PlayerMovementSettings>("PlayerMovementSettings");
            if (!settings) settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            stamina = Ensure<PlayerStamina>();
            stamina.Initialize(settings);
            tide = Ensure<TidalFooting>();
            surface = Ensure<FootstepSurface>();
            footsteps = Ensure<FootstepSystem>();
            footsteps.Initialize();
            bob = Ensure<HeadBob>();
            effects = Ensure<CameraEffects>();
            lean = Ensure<Lean>();
            safety = Ensure<FallDamageSafety>();
            safety.Initialize();
            debugPanel = Ensure<PlayerDebugPanel>();
            debugPanel.Initialize(this);
            Ensure<StaminaBar>();
            if (cameraTransform && cameraTransform.TryGetComponent<Camera>(out var viewCamera))
                viewCamera.nearClipPlane = settings.cameraNearClip;
            characterController.height = settings.standingHeight;
            characterController.radius = settings.capsuleRadius;
            characterController.center = Vector3.up * (settings.standingHeight * .5f);
            characterController.stepOffset = settings.stepOffset;
            characterController.minMoveDistance = 0f;
            characterController.slopeLimit = settings.slopeLimit;
            characterController.skinWidth = settings.skinWidth;
            arms = GetComponentInChildren<FirstPersonArms>();
            flashlight = EnsureFlashlight();
            if (cameraTransform && gameObject.scene.name.StartsWith("Act", System.StringComparison.Ordinal))
            {
                Ensure<CinematicView>();
                Ensure<KeeperBody>();
            }
            ResolveActions();
        }

        internal GalleryEscape Escape {get;private set;}
        private void Start()
        {
            Escape=GalleryEscape.Install(this);
            var settingsMgr = GameSettingsManager.Instance;
            if (settingsMgr != null && settingsMgr.CurrentOptions != null)
            {
                var opt = settingsMgr.CurrentOptions;
                ApplyOptions(opt.sensitivity, opt.disableBobAndFov || !opt.cameraBob || opt.motionSicknessReduction, opt.invertY);
            }
            if (inputActions != null)
            {
                InputRebindManager.LoadOverrides(inputActions);
            }
        }

        private FlashlightController EnsureFlashlight()
        {
            if (flashlight) return flashlight;
            flashlight = GetComponentInChildren<FlashlightController>();
            if (flashlight) return flashlight;

            Transform cam = cameraTransform ?? GetComponentInChildren<Camera>()?.transform;
            if (!cam) return null;

            var existingHands = cam.Find("FPV_Flashlight_Hands");
            if (existingHands)
            {
                flashlight = existingHands.GetComponentInChildren<FlashlightController>();
                if (flashlight) return flashlight;
            }

            var fpvRoot = FPVArmsRigBuilder.BuildFPVArmsRig(cam, out var handsCtrl);
            flashlight = fpvRoot.GetComponentInChildren<FlashlightController>();
            return flashlight;
        }

        private void OnEnable()
        {
            GameEvents.PlayerHidden += Hidden;
            GameEvents.GameStateChanged += ResetTransientLocks;
            EnableActions();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus || InteractionBlocked || !MovementEnabled) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            GameEvents.PlayerHidden -= Hidden;
            GameEvents.GameStateChanged -= ResetTransientLocks;
            controlLocks.Clear();
            DisableActions();
        }

        private void Update()
        {
            controlLocks.Refresh();
            if(Escape && Escape.Active)
            {
                Grounded=false; Speed=0; sprinting=false;
                Escape.Tick(moveAction?.ReadValue<Vector2>().y ?? 0);
                if(!Escape.Active)ResetMotion();
                return;
            }
            if (Keyboard.current?.f10Key.wasPressedThisFrame == true)
            {
                if (hidden) GameEvents.RaiseHidingExited();
                ResetControlLocks();
            }
            if (!characterController.enabled && !hidden) return;
            if (moveAction == null || lookAction == null || cameraTransform == null)
            {
                return;
            }

            if (debugAction != null && debugAction.WasPressedThisFrame()) debugPanel.Toggle();
            if (!LookLocked) UpdateLook();
            UpdateMovement();
        }

        private void ResolveActions()
        {
            if (inputActions == null)
            {
                Debug.LogError("FirstPersonController requires an InputActionAsset.", this);
                return;
            }

            InputActionMap actionMap = inputActions.FindActionMap(actionMapName, true);
            moveAction = actionMap.FindAction(moveActionName, true);
            lookAction = actionMap.FindAction(lookActionName, true);
            sprintAction = actionMap.FindAction(sprintActionName, true);
            crouchAction = actionMap.FindAction(crouchActionName, true);
            jumpAction = actionMap.FindAction(jumpActionName, false);
            leanLeftAction = actionMap.FindAction(leanLeftActionName, false);
            leanRightAction = actionMap.FindAction(leanRightActionName, false);
            debugAction = actionMap.FindAction(debugActionName, false);
        }

        private void EnableActions()
        {
            moveAction?.Enable();
            lookAction?.Enable();
            sprintAction?.Enable();
            crouchAction?.Enable();
            jumpAction?.Enable();
            leanLeftAction?.Enable();
            leanRightAction?.Enable();
            debugAction?.Enable();
        }

        private void DisableActions()
        {
            moveAction?.Disable();
            lookAction?.Disable();
            sprintAction?.Disable();
            crouchAction?.Disable();
            jumpAction?.Disable();
            leanLeftAction?.Disable();
            leanRightAction?.Disable();
            debugAction?.Disable();
        }

        bool sprintLatched, crouchLatched;
        // Nobody can keep a stick pressed in and steer with it. On a controller one press starts, the next one ends.
        static bool Held(InputAction action, ref bool latched)
        {
            if (action == null) return false;
            if (action.activeControl?.device is not Gamepad) { if (!Controls.Pad) latched = false; return latched || action.IsPressed(); }
            if (action.WasPressedThisFrame()) latched = !latched;
            return latched;
        }

        private void UpdateLook()
        {
            Vector2 lookInput = lookAction.ReadValue<Vector2>();
            // A mouse reports how far it moved, a stick how far it leans. The stick needs time and a soft centre.
            if (lookAction.activeControl?.device is Gamepad)
                lookInput *= lookInput.magnitude * settings.stickDegrees * Time.deltaTime * lookSensitivityMultiplier;
            else lookInput *= settings.lookSensitivity * lookSensitivityMultiplier;
            float yDelta = invertY ? lookInput.y : -lookInput.y;
            pitch = Mathf.Clamp(pitch + yDelta, settings.minimumPitch, settings.maximumPitch);
            if (peekPitchLimit > 0f) pitch = Mathf.Clamp(pitch, peekPitchCenter - peekPitchLimit, peekPitchCenter + peekPitchLimit);
            if (peekYawLimit > 0f)
            {
                float nextYaw = Mathf.Clamp(peekYaw + lookInput.x, -peekYawLimit, peekYawLimit);
                lookInput.x = nextYaw - peekYaw; peekYaw = nextYaw;
            }
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.Rotate(Vector3.up, lookInput.x, Space.Self);
            if (arms) arms.UpdateMotion(lookInput, Speed, Time.deltaTime);
        }

        private void UpdateMovement()
        {
            float dt = Time.deltaTime;
            if (hidden)
            {
                horizontalVelocity=Vector3.zero;verticalVelocity=0f;Speed=0f;Grounded=false;
                lastJumpTime=float.NegativeInfinity;
                stamina.Tick(false,dt);bob.Tick(false,0f,settings,dt);
                effects.Walk(bob,Vector3.zero,settings,dt);
                effects.Tick(cameraTransform,pitch,characterController.height,false,
                    stamina.Normalized,0f,settings,dt);
                return;
            }
            bool wasGrounded = Grounded;
            float incomingFallSpeed = Mathf.Max(0f, -verticalVelocity);
            bool canMove = MovementEnabled && !hidden;
            Vector2 input = canMove ? Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f) : Vector2.zero;
            if (input.sqrMagnitude < .2f) sprintLatched = false;
            if (canMove && jumpAction != null && jumpAction.WasPressedThisFrame()) lastJumpTime = Time.time;
            if (!canMove) lastJumpTime = float.NegativeInfinity;
            bool requestedCrouch = canMove && Held(crouchAction, ref crouchLatched);
            UpdateCrouch(requestedCrouch);

            bool walkableProbe = ProbeGround(out RaycastHit groundHit);
            // At a riser the sphere can hit its vertical face before the floor. Preserve the
            // controller's below-contact so that stepOffset stays enabled for stair climbing.
            bool groundBefore = (characterController.isGrounded || walkableProbe) && verticalVelocity <= 0f;
            surface.Detect(groundHit, settings);
            tide.Sample(groundHit,surface);
            if (groundBefore) lastGroundedTime = Time.time;
            sprinting = canMove && !crouching && groundBefore && input.sqrMagnitude > MovementInputThreshold
                && Held(sprintAction, ref sprintLatched) && stamina.CanSprint && !tide.Deep;
            float speed = (crouching ? settings.crouchSpeed : sprinting ? settings.sprintSpeed : settings.walkSpeed) * MoveSpeedMultiplier * tide.Pace * LensShard.Pace
                * Mathf.Lerp(1, settings.backwardPace, -input.y);
            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;
            float rate = input.sqrMagnitude > MovementInputThreshold ? settings.acceleration : settings.deceleration;
            horizontalVelocity = canMove ? Vector3.MoveTowards(horizontalVelocity, target,
                rate * (groundBefore ? 1f : settings.airControl) * dt) : Vector3.zero;
            if (groundBefore && verticalVelocity < 0f) verticalVelocity = settings.groundedVelocity;
            if (canMove && !crouching && Time.time - lastGroundedTime <= settings.coyoteTime
                && Time.time - lastJumpTime <= settings.jumpBuffer && stamina.TryJump())
            {
                verticalVelocity = Mathf.Sqrt(2f * Physics.gravity.magnitude * settings.gravityMultiplier * settings.jumpHeight);
                lastJumpTime = lastGroundedTime = float.NegativeInfinity;
                footsteps.Takeoff(settings);
                groundBefore = false;
            }

            verticalVelocity = Mathf.Max(verticalVelocity - Physics.gravity.magnitude * settings.gravityMultiplier * dt,
                -settings.terminalVelocity);
            float impactSpeed = Mathf.Max(incomingFallSpeed, -verticalVelocity);
            characterController.stepOffset = groundBefore ? Mathf.Min(settings.stepOffset, characterController.height) : 0f;
            Vector3 previousPosition = transform.position;
            CollisionFlags flags = characterController.Move(tide.Limit(horizontalVelocity * dt) + Vector3.up * (verticalVelocity * dt));
            if (groundBefore && verticalVelocity <= 0f && (flags & CollisionFlags.Below) == 0)
                flags |= ControllerGrounding.Snap(characterController, settings);
            if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f) verticalVelocity = 0f;
            Grounded = verticalVelocity <= 0f && ((flags & CollisionFlags.Below) != 0 || ProbeGround(out groundHit));
            safety.TrackLanding(previousPosition.y, Grounded, canMove, impactSpeed);
            if (Grounded && ProbeGround(out groundHit))
            {
                surface.Detect(groundHit, settings);
                tide.Sample(groundHit,surface);
            }
            if (Grounded && !wasGrounded && impactSpeed >= settings.minimumLandingSpeed)
            {
                footsteps.Land(impactSpeed, settings);
                effects.Land(impactSpeed, settings);
                if (impactSpeed >= settings.hardLandingSpeed * 0.75f)
                {
                    GameEvents.RequestDialogue(new("Daniel", "(stifled grunt on hard drop)") { duration = 1.0f });
                }
            }
            Vector3 actual = transform.position - previousPosition;
            actual.y = 0f;
            Speed = dt > 0f ? actual.magnitude / dt : 0f;
            stamina.Tick(sprinting && Speed > settings.movementThreshold, dt);
            bool moving = Grounded && canMove && Speed > settings.movementThreshold;
            if (bob.Tick(moving, Speed, settings, dt)) footsteps.Step(crouching, sprinting, settings);

            Vector3 neutralView = transform.TransformPoint(new Vector3(0f, cameraTransform.localPosition.y, 0f));
            float leanInput = LookLocked || hidden ? 0f :
                (leanRightAction != null && leanRightAction.IsPressed() ? 1f : 0f)
                - (leanLeftAction != null && leanLeftAction.IsPressed() ? 1f : 0f);
            lean.Tick(leanInput, transform, neutralView, settings, dt);
            effects.Walk(bob, dt > 0f && Grounded ? transform.InverseTransformDirection(actual / dt) : Vector3.zero, settings, dt);
            if (!LookLocked) effects.Tick(cameraTransform, pitch, characterController.height, sprinting,
                stamina.Normalized, lean.Amount, settings, dt);
            if (safety.Tick(characterController, Grounded, settings, dt))
                ResetMotion();
        }

        private bool ProbeGround(out RaycastHit hit) => ControllerGrounding.Probe(characterController, settings, out hit);

        private void UpdateCrouch(bool requested)
        {
            bool blocked = false;
            if (!requested && characterController.height < settings.standingHeight)
            {
                Vector3 lower = transform.position + Vector3.up *
                    (characterController.height - characterController.radius + settings.ceilingClearance);
                Vector3 upper = transform.position + Vector3.up *
                    (settings.standingHeight - characterController.radius + settings.ceilingClearance);
                float radius = characterController.radius - settings.ceilingClearance;
                blocked = Physics.CheckSphere(lower, radius, CollisionLayers.PlayerClearanceMask,
                    QueryTriggerInteraction.Ignore) || Physics.SphereCast(lower, radius, Vector3.up, out _,
                    upper.y - lower.y, CollisionLayers.PlayerClearanceMask, QueryTriggerInteraction.Ignore);
            }
            crouching = requested || blocked;
            float target = crouching ? settings.crouchingHeight : settings.standingHeight;
            characterController.height = Mathf.MoveTowards(characterController.height, target,
                settings.crouchTransitionSpeed * Time.deltaTime);
            characterController.center = Vector3.up * (characterController.height * .5f);
            // Don't allow a jump until the capsule has completely stood up.
            if (characterController.height < settings.standingHeight - settings.ceilingClearance) crouching = true;
        }
    }
}
