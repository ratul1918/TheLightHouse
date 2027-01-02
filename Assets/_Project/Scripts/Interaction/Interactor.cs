using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public sealed class Interactor : MonoBehaviour
    {
        [Header("Input")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string interactActionName = "Interact";

        [Header("Raycast")]
        [SerializeField] private Camera viewCamera;
        [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
        [SerializeField] private LayerMask interactionLayers = ~0;
        [SerializeField, Min(0f)] private float pickupAimRadius = .10f;
        [SerializeField, Min(0f)] private float fuseAimRadius = .035f;
        [Tooltip("Room round a dial, switch or tape button when nothing else usable is under the crosshair.")]
        [SerializeField, Min(0f)] private float controlAimRadius = .11f;
        [SerializeField, Min(0f)] private float tapeAimRadius = .2f;
        [SerializeField, Min(0f)] private float coverAimMargin = .22f;
        [SerializeField, Min(0f)] private float reachSeconds = .24f;
        [SerializeField, Min(.1f)] private float axePickupDistance = 1.45f;
        [SerializeField, Min(0f)] private float axeReturnSeconds = .24f;

        [Header("UI")]
        [SerializeField] private InteractionPrompt interactionPrompt;

        readonly List<MonoBehaviour> behaviours = new(16);
        private readonly RaycastHit[] raycastHits = new RaycastHit[32];
        private readonly RaycastHit[] pickupHits = new RaycastHit[24];
        private HidingSpot[] covers;
        private InputAction interactAction;
        private IInteractable focusedInteractable;
        private bool isInteracting;
        private bool requestedPress;
        private bool reachingForCrank;
        private string shownPrompt, shownCategory, shownPath;
        private Transform contactSurface;
        private Vector3 localContact;
        private FirstPersonController player;
        private PlayerHealthState health;
        private IReachInteraction pendingReach;
        private float reachAt;
        private float handsFreeAt;
        private bool restoreTorch;
        private bool restoreTorchLight;
        private bool waitingForTorch;
        private DanielViewmodel viewmodel;
        private CampaignAxeEquipment crankEquipment;

#if UNITY_EDITOR
        public static bool EditorDeviceInterfaceOpen => DevicePopup.IsOpen;

        public static bool PhysicalValidationMode
        {
            get => DevicePopup.PhysicalFixture;
            set => DevicePopup.PhysicalFixture = value;
        }
#endif

        internal (Transform surface, Vector3 point) Contact => (contactSurface, localContact);
        internal float ReachDuration => reachSeconds;
        internal bool OwnsAxePickupHands => pendingReach is Pickup { IsFireAxe: true } || Time.time < handsFreeAt;
        internal bool IsFocusedOn(IInteractable target) => ReferenceEquals(focusedInteractable, target);

        StalkerAI keeper;
        DrownedManager shore;
        // The door's interaction trigger can extend beyond its leaf. Test the
        // actual focused ray against actors that are omitted by the use mask.
        bool Screened(Ray ray,float range)
        {
            bool Between(Vector3 feet,float radius)
            {
                var delta=feet-ray.origin;
                float distance=Vector3.Dot(Vector3.ProjectOnPlane(delta,Vector3.up),ray.direction);
                if(distance<=0 || distance>range+radius) return false;
                var point=ray.GetPoint(Mathf.Min(range,distance/Mathf.Max(.05f,1-ray.direction.y*ray.direction.y)));
                var offset=point-feet;
                return offset.y>.14f && offset.y<1.95f && offset.x*offset.x+offset.z*offset.z<radius*radius;
            }
            if(keeper && keeper.isActiveAndEnabled && Between(keeper.transform.position,.35f))return true;
            if(shore && shore.FinaleRoster!=null)
                foreach(var figure in shore.FinaleRoster)
                    if(figure && figure.isActiveAndEnabled && Between(figure.transform.position,.28f))return true;
            return false;
        }

        private void Awake()
        {
            player = GetComponentInParent<FirstPersonController>();
            keeper=FindAnyObjectByType<StalkerAI>(FindObjectsInactive.Include);
            shore=FindAnyObjectByType<DrownedManager>();
            if (player)
            {
                health = player.GetComponent<PlayerHealthState>();
                viewmodel = player.GetComponentInChildren<DanielViewmodel>();
            }
            ResolveAction();
        }

        private void OnEnable()
        {
            if (interactAction == null) return;
            interactAction.started += RequestPress;
            interactAction.Enable();
        }

        void RequestPress(InputAction.CallbackContext context) => requestedPress = true;

        private void OnDisable()
        {
            FinishReach(false);
            restoreTorch = false;
            handsFreeAt = 0f;
            StopInteraction();
            requestedPress = false;
            if (interactAction != null)
            {
                interactAction.started -= RequestPress;
                interactAction.Disable();
            }
            interactionPrompt?.Hide();
            shownPrompt = null;
        }

        [SerializeField, Min(1)] float crankReach = 2.2f;
        string ladderPrompt;
        CrankStation crank;
        private void Update()
        {
            // The reader and world share Interact. Its close must not also
            // start a pickup after the reader releases its look lock.
            bool pressed = requestedPress && LogbookReaderUI.CloseFrame != Time.frameCount;
            if (interactAction == null || !interactAction.IsPressed() || (player && player.InteractionBlocked)) reachingForCrank = false;
            requestedPress = false;
            ladderPrompt = player && player.Escape && pendingReach==null && !restoreTorch && !isInteracting ? player.Escape.Prompt() : null;
            IInteractable nextInteractable = ladderPrompt!=null || (player && player.InteractionBlocked) || (health && health.IsCaught) ? null : FindFocusedInteractable();
            // With both hands on the crank he can look over his shoulder without losing it.
            if (isInteracting && focusedInteractable is CrankStation { CanUse: true } wheel && wheel && interactAction != null && interactAction.IsPressed() &&
                ladderPrompt == null && player && !player.InteractionBlocked && !(health && health.IsCaught) &&
                Vector3.ProjectOnPlane(wheel.transform.position - transform.position, Vector3.up).sqrMagnitude < crankReach * crankReach)
                nextInteractable = wheel;
            if (!ReferenceEquals(nextInteractable, focusedInteractable))
            {
                StopInteraction();
                focusedInteractable = nextInteractable;
            }

            UpdatePrompt();
            if(ladderPrompt!=null)
            {
                if(pressed)player.Escape.Mount();
                return;
            }
            if (pendingReach != null)
            {
                if (!ReferenceEquals(pendingReach, focusedInteractable) || !pendingReach.CanReach) FinishReach(false);
                else if (waitingForTorch)
                {
                    if (player.FpvHands is not { IsTransitioning: true }) StartReachPose();
                }
                else if (Time.time >= reachAt) FinishReach(true);
                return;
            }
            if (health && health.IsCaught) restoreTorch = false;
            if (OwnsAxePickupHands) return;
            if (restoreTorch && player && !player.InteractionBlocked &&
                player.FpvHands is { IsTransitioning: false } torch)
            {
                restoreTorch = false;
                torch.RestoreAfterPickup(restoreTorchLight);
                return;
            }
            if (NishiNight.Waiting && player && !player.InteractionBlocked && Controls.Get("Answer")?.WasPressedThisFrame() == true)
                NishiNight.Answer();
            if (focusedInteractable == null || interactAction == null)
            {
                return;
            }
            // Hands may still be busy, or the aim may slip, when E goes down at the crank.
            // A key that stays down takes hold as soon as it can.
            if (pressed) reachingForCrank = focusedInteractable is CrankStation;
            else if (reachingForCrank && !isInteracting && focusedInteractable is CrankStation { CanUse: true }) pressed = true;
            // A press that comes too soon waits. Taken now, it would hold the handle and never open the panel.
            if (pressed && focusedInteractable is CrankStation { CanUse: false } && !CrankStation.Broken) return;
            if (pressed && focusedInteractable is Door { IsLocked: true } or PhysicalControl { HasAction: false }
                or Radio { Available: false } or LanternInteract { NeedsCan: true }) IslandChart.Blocked();
            if (pressed && player && DevicePopup.TryOpen(this, player, focusedInteractable, interactAction))
            {
                interactionPrompt?.Hide();
                shownPrompt = null;
                return;
            }
            if (pressed && focusedInteractable is PhysicalControl { HasAction: false } or Generator { RestartAttempted: true })
                return;

            if (pressed && focusedInteractable is IReachInteraction reach)
            {
                if (!reach.CanReach) return;
                if (reach is Pickup { IsFireAxe: true } && player)
                {
                    if (player.TryGetComponent<CampaignAxeEquipment>(out var axe) && !axe.TryHolster())
                        return;
                    if (player.FpvHands is { IsEquipped: true, IsTransitioning: false } equippedTorch)
                    {
                        restoreTorch = true;
                        restoreTorchLight = equippedTorch.IsOn;
                        equippedTorch.Unequip();
                        waitingForTorch = true;
                    }
                    else if (player.FpvHands is { IsTransitioning: true }) return;
                }
                pendingReach = reach;
                if (!waitingForTorch) StartReachPose();
                return;
            }

            if (pressed && player && focusedInteractable is CrankStation { CanUse: true })
            {
                if (!crankEquipment && player.TryGetComponent<CampaignAxeEquipment>(out var equipment))
                {
                    if (!equipment.BeginHandling()) return;
                    crankEquipment = equipment;
                }
                player.FpvHands?.HolsterForHands();
            }

            if (pressed ||
                (isInteracting && focusedInteractable?.RequiresHold==true && interactAction.IsPressed()))
            {
                if (!isInteracting || pressed)
                    GameEvents.RaiseViewmodelInteractionChanged(this, focusedInteractable, true);
                isInteracting = true;
                var service = focusedInteractable as LanternInteract;
                int repairControl = service ? service.RepairControl : -1;
                if (focusedInteractable is Door door) door.InteractFrom(transform.position);
                else focusedInteractable.Interact();
                if (repairControl >= 0 && service.ServicingCircuit && service.RepairControl != repairControl)
                    GameEvents.RaiseViewmodelInteractionChanged(this, service, service.RepairControl >= 0);
                UpdatePrompt();
            }
            else if (isInteracting && !interactAction.IsPressed())
            {
                if (focusedInteractable is IInteractionRelease released) released.ReleaseInteract();
                StopInteraction();
            }
        }

        private void ResolveAction()
        {
            if (inputActions == null)
            {
                Debug.LogError("Interactor requires an InputActionAsset.", this);
                return;
            }

            InputActionMap actionMap = inputActions.FindActionMap(actionMapName, true);
            interactAction = actionMap.FindAction(interactActionName, true);
        }

        private IInteractable FindFocusedInteractable()
        {
            if (viewCamera == null)
            {
                return null;
            }

            return FocusFrom(new Ray(viewCamera.transform.position, viewCamera.transform.forward));
        }

        private IInteractable FocusFrom(Ray ray)
        {
            IInteractable direct = RayFocus(ray);
            if (direct is LanternInteract { ReceivingLamp: { AwaitingIgnition: true } }) return direct;
            // The lamp stands over the crank and would swallow every look that is a little too high.
            if (direct is LanternInteract { OnlyTheCrank: true })
            {
                if (!crank) crank = FindAnyObjectByType<CrankStation>();
                if (crank && crank.isActiveAndEnabled && (crank.CanUse || CrankStation.Broken) &&
                    Vector3.ProjectOnPlane(crank.transform.position - transform.position, Vector3.up).sqrMagnitude < crankReach * crankReach &&
                    Vector3.Angle(Vector3.ProjectOnPlane(ray.direction, Vector3.up), Vector3.ProjectOnPlane(crank.transform.position - ray.origin, Vector3.up)) < 50)
                    return crank;
            }
            if (direct is LanternInteract { ServicingCircuit: true } && ReferenceEquals(direct, focusedInteractable))
                return direct;
            if (fuseAimRadius > 0f && (direct == null || direct is LanternInteract) &&
                FindNearbyPhysicalControl(ray, direct is LanternInteract, direct == null ? controlAimRadius : fuseAimRadius) is { } control) return control;
            // The three tape buttons sit close together on one case, with room round them for a look that is a little off.
            if ((direct == null || direct is RecordedTransmitter) && FindNearbyPhysicalControl(ray, false, tapeAimRadius) is { DeviceOwner: RecordedTransmitter } button) return button;
            if (direct != null || pickupAimRadius <= 0f) return direct;

            int count = Physics.SphereCastNonAlloc(ray, pickupAimRadius, pickupHits, interactionDistance,
                interactionLayers, QueryTriggerInteraction.Collide);
            RaycastHit[] hits = pickupHits;
            if (count == hits.Length)
            {
                hits = Physics.SphereCastAll(ray, pickupAimRadius, interactionDistance,
                    interactionLayers, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }
            IWorldPickup best = null;
            Transform bestSurface = null;
            Vector3 bestPoint = default;
            float bestDistance = float.PositiveInfinity;
            for (int index = 0; index < count; index++)
            {
                var hit = hits[index];
                if (hit.distance >= bestDistance || hit.collider.transform.IsChildOf(transform) ||
                    hit.collider.GetComponentInParent<IWorldPickup>() is not { CanReach: true } pickup) continue;
                Vector3 direction = hit.point - ray.origin;
                if (direction.sqrMagnitude < .001f) direction = hit.collider.bounds.center - ray.origin;
                if (!ReferenceEquals(RayFocus(new Ray(ray.origin, direction.normalized)), pickup) &&
                    !ReferenceEquals(RayFocus(new Ray(ray.origin, (hit.collider.bounds.center - ray.origin).normalized)), pickup)) continue;
                best = pickup;
                bestDistance = hit.distance;
                bestSurface = contactSurface;
                bestPoint = localContact;
            }
            contactSurface = bestSurface;
            localContact = bestPoint;
            return best ?? (IInteractable)LowCover(ray);
        }

        // A standing man looks at the table and not at the dark under it, so the table answers for the place below.
        private HidingSpot LowCover(Ray ray)
        {
            if (!Physics.Raycast(ray, out var hit, interactionDistance, interactionLayers, QueryTriggerInteraction.Ignore) ||
                hit.collider.transform.IsChildOf(transform)) return null;
            covers ??= FindObjectsByType<HidingSpot>(FindObjectsInactive.Include);
            foreach (var spot in covers)
            {
                if (!spot || !spot.isActiveAndEnabled || !spot.TryGetComponent<Collider>(out var space) || !space.enabled) continue;
                var bounds = space.bounds;
                if (bounds.max.y > ray.origin.y - coverAimMargin) continue;
                bounds.Expand(new Vector3(coverAimMargin * 2, coverAimMargin * 4, coverAimMargin * 2));
                if (!bounds.Contains(hit.point)) continue;
                contactSurface = hit.collider.transform;
                localContact = contactSurface.InverseTransformPoint(hit.point);
                return spot;
            }
            return null;
        }

        private PhysicalControl FindNearbyPhysicalControl(Ray ray, bool fuseOnly, float radius)
        {
            int count = Physics.SphereCastNonAlloc(ray, radius, pickupHits, interactionDistance,
                interactionLayers, QueryTriggerInteraction.Collide);
            if (count == 0) return null;
            Transform previousSurface = contactSurface;
            Vector3 previousPoint = localContact;
            var hits = pickupHits;
            if (count == hits.Length)
            {
                hits = Physics.SphereCastAll(ray, radius, interactionDistance,
                    interactionLayers, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }

            PhysicalControl best = null;
            float bestAngle = float.PositiveInfinity;
            for (int index = 0; index < count; index++)
            {
                var hit = hits[index];
                if (!hit.collider.TryGetComponent<PhysicalControl>(out var control) ||
                    (fuseOnly && !control.IsFuseControl) || string.IsNullOrEmpty(control.Prompt)) continue;
                Vector3 direction = (hit.collider.bounds.center - ray.origin).normalized;
                float angle = 1f - Vector3.Dot(ray.direction, direction);
                if (angle >= bestAngle || !ReferenceEquals(RayFocus(new Ray(ray.origin, direction)), control))
                    continue;
                best = control;
                bestAngle = angle;
                previousSurface = contactSurface;
                previousPoint = localContact;
            }

            contactSurface = previousSurface;
            localContact = previousPoint;
            return best;
        }

        private IInteractable RayFocus(Ray ray)
        {
            int count = Physics.RaycastNonAlloc(ray, raycastHits, interactionDistance,
                interactionLayers, QueryTriggerInteraction.Collide);
            var hits = raycastHits;
            if (count == raycastHits.Length)
            {
                hits = Physics.RaycastAll(ray, interactionDistance, interactionLayers, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }
            Collider closest = null;
            Vector3 point = default;
            float distance = float.PositiveInfinity;
            for (int index = 0; index < count; index++)
            {
                var hit = hits[index];
                if (hit.collider.isTrigger &&
                    !hit.collider.TryGetComponent<DoorInteractionTarget>(out _) &&
                    !(hit.collider.GetComponentInParent<WetFootprints>() is { } trail && trail.OwnsFocus(hit.collider)) &&
                    !(hit.collider.GetComponent<PhysicalControl>() is { isActiveAndEnabled: true }) &&
                    !hit.collider.TryGetComponent<ITriggerFocus>(out _) &&
                    hit.collider.GetComponentInParent<IWorldPickup>() is not Behaviour { isActiveAndEnabled: true } &&
                    !(hit.collider.GetComponent<HidingSpot>() is { isActiveAndEnabled: true }) &&
                    !(hit.collider.GetComponentInParent<Door>() is { IsOpen: true })) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.distance >= distance) continue;
                closest = hit.collider;
                distance = hit.distance;
                point = hit.point;
            }
            if (closest == null || Screened(ray,distance)) return null;

            contactSurface = closest.transform;
            localContact = contactSurface.InverseTransformPoint(point);

            if (closest.TryGetComponent<DoorInteractionTarget>(out var target) &&
                target.Door && target.Door.isActiveAndEnabled) return target.Door.Ward ?? target.Door;
            closest.GetComponentsInParent(false, behaviours);
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (!behaviour || !behaviour.isActiveAndEnabled)
                {
                    continue;
                }
                if (behaviour is IInteractable interactable)
                {
                    if (interactable is IWorldPickup { CanReach: false }) return null;
                    if (interactable is Pickup pickup && pickup.AxeGrip &&
                        (pickup.AxeGrip.position - ray.origin).sqrMagnitude > axePickupDistance * axePickupDistance)
                        return null;
                    return interactable;
                }
            }

            return null;
        }

        private void UpdatePrompt()
        {
            string label = OwnsAxePickupHands ? null : focusedInteractable?.Prompt;
            if (label != null && focusedInteractable is Generator { RestartAttempted: true })
                label = "Starter flooded · climb to the lantern-room crank";
            bool service = focusedInteractable is LanternInteract { CanTransferFuel: true } or
                LanternInteract { RepairPanel: not null } or Generator { IsDead: true, RestartAttempted: false } or
                CrankStation { CanUse: true } or RadioSignalTracker { SignalLocated: false };
            if (service && label != null)
                label = focusedInteractable switch
                {
                    LanternInteract { CanTransferFuel: true } => "Connect fuel line",
                    LanternInteract => "Repair lamp circuit",
                    Generator => "Check starter gears",
                    CrankStation => label,
                    _ => "Trace signal"
                };
            string category = focusedInteractable switch
            {
                PhysicalControl control => control.InterfaceName,
                LanternInteract => "Lamp service",
                Generator => "Generator",
                CrankStation => null,
                Radio or RadioSignalTracker => "Radio",
                ReelToReelRecording => "Reel-to-reel",
                _ => null
            };
            if (label != null && focusedInteractable is LockedRoomDoor { IsLocked: true })
                label = player && player.TryGetComponent<Inventory>(out var bag) && bag.Contains("CraneRoomKey")
                    ? "Turn Crane’s key" : "Requires Crane’s room key";
            if (label != null && focusedInteractable is Door { IsLocked: true, DoorId: "cellar-door" })
                label = focusedInteractable is Door { UnlockBeat: "A2-B01" }
                    ? "Check the reserve cellar" : "Cellar locked · check the watch log";
            if (label != null && IslandChart.Focused(focusedInteractable)) category = "Current task";
            bool named = !isInteracting && player && !player.InteractionBlocked && NishiNight.Waiting && label == null && ladderPrompt == null;
            if (named)
            { label = "Answer"; category = "A voice calls your name"; }
            if(ladderPrompt!=null){ label=ladderPrompt; category="Emergency ladder"; }
            bool striking=keeper && keeper.isActiveAndEnabled && (keeper.Attacking || keeper.ReachWeight>0);
            bool escape=ladderPrompt!=null || focusedInteractable is HidingSpot or Door { IsLocked:false };
            if (striking && !escape || IslandChart.SuppressPrompt(focusedInteractable) || MiniGameScreen.IsOpen)
                label = category = null;
            bool held = DrownedGrasp.Current is { Holding: true };
            if (held) { label = "Shove it off"; category = null; }
            string path = interactAction != null && interactAction.bindings.Count > 0
                ? interactAction.bindings[0].effectivePath : null;
            if (Controls.Pad) path += "pad";
            if (label != shownPrompt || category != shownCategory || path != shownPath)
            {
                shownPrompt = label;
                shownCategory = category;
                shownPath = path;
                if (string.IsNullOrEmpty(label)) interactionPrompt?.Hide();
                else
                {
                    string binding = Controls.Label(interactAction);
                    if (held) binding = Controls.Label("Shove", "Right mouse");
                    else if (ladderPrompt!=null && player.Escape.Active) binding=null;
                    else if (named) binding = Controls.Label("Answer", "G");
                    else if (focusedInteractable is PhysicalControl { HasAction: false } or Generator { RestartAttempted: true } or LanternInteract { ServicingCircuit: true, RequiresHold: false })
                        binding = null;
                    else if (!string.IsNullOrEmpty(binding) && !service && focusedInteractable?.RequiresHold==true &&
                        focusedInteractable is not CrankStation)
                        binding = $"Hold {binding}";
                    interactionPrompt?.Show(label, binding, category);
                }
            }
            interactionPrompt?.SetProgress(string.IsNullOrEmpty(label) ? null : (focusedInteractable as IInteractionProgress)?.Progress);
        }

        private void StopInteraction()
        {
            if (isInteracting && focusedInteractable != null)
            {
                focusedInteractable.StopInteract();
                GameEvents.RaiseViewmodelInteractionChanged(this, focusedInteractable, false);
            }

            isInteracting = false;
            if (crankEquipment) crankEquipment.EndHandling();
            crankEquipment = null;
        }

        private void FinishReach(bool commit)
        {
            var target = pendingReach;
            pendingReach = null;
            if (target == null) return;
            bool started = !waitingForTorch;
            waitingForTorch = false;
            if (commit)
            {
                if (target is Pickup { IsFireAxe: true } axe && viewmodel && axe.AxeVisual && axe.AxeGrip)
                {
                    handsFreeAt = Time.time + axeReturnSeconds;
                    viewmodel.CollectAxeVisual(axe.AxeVisual.transform, axe.AxeGrip, axeReturnSeconds);
                }
                target.Interact();
                target.StopInteract();
            }
            if (started) GameEvents.RaiseViewmodelInteractionChanged(this, target, false);
        }

        private void StartReachPose()
        {
            waitingForTorch = false;
            reachAt = Time.time + reachSeconds;
            GameEvents.RaiseViewmodelInteractionChanged(this, pendingReach, true);
        }
    }
}
