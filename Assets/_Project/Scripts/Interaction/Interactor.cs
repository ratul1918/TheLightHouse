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

        [Header("UI")]
        [SerializeField] private InteractionPrompt interactionPrompt;

        private readonly RaycastHit[] raycastHits = new RaycastHit[32];
        private InputAction interactAction;
        private IInteractable focusedInteractable;
        private bool isInteracting;
        private string shownPrompt;
        private FirstPersonController player;

        private void Awake()
        {
            player = GetComponentInParent<FirstPersonController>();
            ResolveAction();
        }

        private void OnEnable()
        {
            interactAction?.Enable();
        }

        private void OnDisable()
        {
            StopInteraction();
            interactAction?.Disable();
            interactionPrompt?.Hide();
            shownPrompt = null;
        }

        private void Update()
        {
            IInteractable nextInteractable = player && player.InteractionBlocked ? null : FindFocusedInteractable();
            if (!ReferenceEquals(nextInteractable, focusedInteractable))
            {
                StopInteraction();
                focusedInteractable = nextInteractable;
            }

            UpdatePrompt();
            if (focusedInteractable == null || interactAction == null)
            {
                return;
            }

            if (interactAction.WasPressedThisFrame() ||
                (focusedInteractable.RequiresHold && interactAction.IsPressed()))
            {
                isInteracting = true;
                if (focusedInteractable is Door door) door.InteractFrom(transform.position);
                else focusedInteractable.Interact();
                UpdatePrompt();
            }
            else if (isInteracting && !interactAction.IsPressed())
            {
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
            int count = Physics.RaycastNonAlloc(ray, raycastHits, interactionDistance,
                interactionLayers, QueryTriggerInteraction.Collide);
            var hits = raycastHits;
            if (count == raycastHits.Length)
            {
                hits = Physics.RaycastAll(ray, interactionDistance, interactionLayers, QueryTriggerInteraction.Collide);
                count = hits.Length;
            }
            Collider closest = null;
            float distance = float.PositiveInfinity;
            for (int index = 0; index < count; index++)
            {
                var hit = hits[index];
                if (hit.collider.isTrigger &&
                    !hit.collider.TryGetComponent<DoorInteractionTarget>(out _) &&
                    !(hit.collider.GetComponent<HidingSpot>() is { isActiveAndEnabled: true }) &&
                    !(hit.collider.GetComponentInParent<Door>() is { IsOpen: true })) continue;
                if (hit.collider.transform.IsChildOf(transform) || hit.distance >= distance) continue;
                closest = hit.collider;
                distance = hit.distance;
            }
            if (closest == null) return null;

            if (closest.TryGetComponent<DoorInteractionTarget>(out var target) &&
                target.Door && target.Door.isActiveAndEnabled) return target.Door;
            MonoBehaviour[] behaviours = closest.GetComponentsInParent<MonoBehaviour>();
            foreach (MonoBehaviour behaviour in behaviours)
            {
                if (!behaviour.isActiveAndEnabled)
                {
                    continue;
                }
                if (behaviour is IInteractable interactable)
                {
                    return interactable;
                }
            }

            return null;
        }

        private void UpdatePrompt()
        {
            string prompt = focusedInteractable?.Prompt;
            if (string.Equals(prompt, shownPrompt)) return;
            shownPrompt = prompt;
            if (string.IsNullOrEmpty(prompt)) interactionPrompt?.Hide();
            else interactionPrompt?.Show(prompt);
        }

        private void StopInteraction()
        {
            if (isInteracting && focusedInteractable != null)
            {
                focusedInteractable.StopInteract();
            }

            isInteracting = false;
        }
    }
}
