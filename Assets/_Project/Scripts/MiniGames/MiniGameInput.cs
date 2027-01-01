using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    internal sealed class MiniGameInput : IDisposable
    {
        readonly InputAction move, interact;
        readonly InputActionAsset isolated;
        Vector2Int previous;
        bool armed;

        internal MiniGameInput(InputAction campaignMove, InputAction campaignInteract)
        {
            if (campaignMove != null)
            {
                move = campaignMove;
                interact = campaignInteract;
                return;
            }
            var source = Resources.Load<InputActionAsset>("InputSystem_Actions");
            if (!source) return;
            isolated = UnityEngine.Object.Instantiate(source);
            InputRebindManager.LoadOverrides(isolated);
            move = isolated.FindAction("Player/Move");
            interact = isolated.FindAction("Player/Interact");
            move?.Enable();
            interact?.Enable();
        }

        internal string InteractLabel => Controls.Label(interact, "Interact");
        internal bool HoldingInteract => armed && (interact?.IsPressed() ?? false);
        internal Vector2 Direction { get; private set; }
        internal Vector2Int Step { get; private set; }

        internal void Read()
        {
            if (interact?.IsPressed() != true) armed = true;
            Direction = move?.ReadValue<Vector2>() ?? Vector2.zero;
            var cardinal = Cardinal(Direction);
            Step = cardinal != previous ? cardinal : Vector2Int.zero;
            previous = cardinal;
        }

        internal void Commands(ArcadeChallenge game)
        {
            bool selected = EventSystem.current && EventSystem.current.currentSelectedGameObject;
            if (Gamepad.current is { } pad)
            {
                if (!selected && pad.buttonSouth.wasPressedThisFrame) game.Act(ChallengeAction.Select);
                if (pad.buttonWest.wasPressedThisFrame) game.Act(ChallengeAction.Rotate);
                if (pad.leftShoulder.wasPressedThisFrame) game.Act(ChallengeAction.Remove);
                if (pad.rightShoulder.wasPressedThisFrame) game.Act(ChallengeAction.Test);
                if (pad.rightStickButton.wasPressedThisFrame) game.Act(ChallengeAction.Inspect);
            }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (!selected && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame))
                game.Act(ChallengeAction.Select);
            if (!selected && keyboard.spaceKey.wasPressedThisFrame) game.Act(ChallengeAction.Test);
            if (keyboard.rKey.wasPressedThisFrame) game.Act(ChallengeAction.Rotate);
            if (keyboard.xKey.wasPressedThisFrame) game.Act(ChallengeAction.Remove);
            if (keyboard.iKey.wasPressedThisFrame) game.Act(ChallengeAction.Inspect);
        }

        internal static Vector2Int Cardinal(Vector2 input)
        {
            if (input.sqrMagnitude < .25f) return Vector2Int.zero;
            if (Mathf.Abs(input.x) > Mathf.Abs(input.y)) return input.x > 0 ? Vector2Int.right : Vector2Int.left;
            return input.y > 0 ? Vector2Int.up : Vector2Int.down;
        }

        public void Dispose()
        {
            if (!isolated) return;
            isolated.Disable();
            UnityEngine.Object.Destroy(isolated);
        }
    }
}
