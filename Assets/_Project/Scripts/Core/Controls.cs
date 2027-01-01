using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    /// <summary>The one place that knows which device is in the player's hands and what its buttons are called.</summary>
    internal static class Controls
    {
        static InputActionAsset map;
        internal static bool Pad { get; private set; }
        internal static event System.Action Switched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Begin()
        {
            map = null;
            Pad = false;
            Switched = null;
        }

        // The Input System clears its listeners at the step above, so this one waits until it is up.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Listen()
        {
            InputSystem.onActionChange -= Used;
            InputSystem.onActionChange += Used;
        }

        static void Used(object source, InputActionChange change)
        {
            if (change != InputActionChange.ActionPerformed || source is not InputAction action || action.activeControl is not { } control) return;
            bool pad = control.device is Gamepad;
            if (!pad && control.device is not (Keyboard or Mouse) || pad == Pad) return;
            Pad = pad;
            Switched?.Invoke();
        }

        /// <summary>An action of the player map, switched on and ready to read.</summary>
        internal static InputAction Get(string name)
        {
            if (!map) map = Resources.Load<InputActionAsset>("InputSystem_Actions");
            var action = map ? map.FindAction("Player/" + name) : null;
            if (action is { enabled: false }) action.Enable();
            return action;
        }

        /// <summary>The key or button that leaves whatever is open.</summary>
        internal static bool Back => Keyboard.current?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.buttonEast.wasPressedThisFrame == true;

        /// <summary>The name of the button on the device that was used last.</summary>
        internal static string Label(InputAction action, string fallback = "")
        {
            string text = action?.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions, group: Pad ? "Gamepad" : "Keyboard&Mouse");
            return string.IsNullOrEmpty(text) ? fallback : text == "RMB" ? "Right mouse" : text;
        }

        internal static string Label(string name, string fallback = "") => Label(Get(name), fallback);
    }
}
