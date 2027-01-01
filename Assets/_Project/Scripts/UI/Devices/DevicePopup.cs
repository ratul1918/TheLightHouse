using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    [DefaultExecutionOrder(-30)]
    internal sealed class DevicePopup : MonoBehaviour
    {
        static DevicePopup current;
        internal static bool IsOpen => current || MiniGameScreen.IsOpen;
        internal static bool AllowsPose(FirstPersonController controller) =>
            current && current.player == controller && controller.AllowsDevicePose(current);
#if UNITY_EDITOR
        internal static bool PhysicalFixture { get; set; }
#endif
        Interactor interactor;
        FirstPersonController player;
        LockedRoomDoor door;
        InputAction interact;
        MiniGameHold handle;
        Text status;
        Image gauge;
        CursorLockMode priorLock;
        bool priorCursor, holding, waitingForRelease = true, closed;
        float closeAt;

        internal static bool TryOpen(Interactor source, FirstPersonController controller, IInteractable target, InputAction binding)
        {
#if UNITY_EDITOR
            if (PhysicalFixture) return false;
#endif
            if (IsOpen || controller.InteractionBlocked || DeviceShowcase.Active) return false;
            // In the story the crank is turned by hand, with the room, the stairs and whoever is on them in plain sight.
            if (target is CrankStation) return false;
            var session = DeviceSession.From(target);
            if (session == null) return false;
            if (session.Kind != DeviceKind.Key)
                return MiniGameScreen.TryOpen(session, source, controller, target, binding);

            current = new GameObject("Physical key controls").AddComponent<DevicePopup>();
            current.Open(source,controller,(LockedRoomDoor)session.Owner,binding);
            return true;
        }

        internal static bool CancelActive()
        {
            if (MiniGameScreen.CancelCampaign()) return true;
            if (!current) return false;
            current.Close();
            return true;
        }

        void Open(Interactor source, FirstPersonController controller, LockedRoomDoor lockOwner, InputAction binding)
        {
            interactor = source;
            player = controller;
            door = lockOwner;
            interact = binding;
            priorLock = Cursor.lockState;
            priorCursor = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            player.LockControls(this, lockLook:true);
            GameEvents.PlayerDeath += Close;
            GameEvents.CatchRequested += Close;

            var canvas = DeviceSkin.Canvas(transform,"Physical key interface",80);
            var face = Panel(Rect(canvas,"Key frame",new(.97f,.5f),new(.97f,.5f),new(-456,-170),new(0,170)));
            Label(Rect(face,"Physical key title",new(.065f,.765f),new(.84f,.95f)),"Crane’s room",28,Bone,title:true);
            Action(Rect(face,"Cancel device",new(.85f,.80f),new(.95f,.94f)),"×",Close);
            var photo = Rect(face,"Key and lock",new(.065f,.405f),new(.95f,.765f)).gameObject.AddComponent<RawImage>();
            photo.texture = Preview(DeviceKind.Key);
            photo.raycastTarget = false;
            status = Label(Rect(face,"Device feedback",new(.065f,.285f),new(.95f,.40f)),"",19,Bone);
            var track = Rect(face,"Key turn",new(.065f,.251f),new(.95f,.272f));
            Plate(track,Slate);
            gauge = Plate(Rect(track,"Turn progress",Vector2.zero,new(0,1)),Brass);
            var control = Action(Rect(face,"Hold device control",new(.065f,.075f),new(.95f,.215f)),
                "Hold to turn key",null,20);
            handle = control.gameObject.AddComponent<MiniGameHold>();
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(control.gameObject);
        }

        void Update()
        {
            if (!door || !door.isActiveAndEnabled || Time.timeScale <= 0) { Close(); return; }
            if (!door.IsLocked)
            {
                ConfirmUnlock();
                return;
            }

            bool pressed = interact?.IsPressed() ?? false;
            if (!pressed) waitingForRelease = false;
            bool selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == handle.gameObject;
            bool alternate = selected && Keyboard.current is { } keyboard && (keyboard.enterKey.isPressed || keyboard.spaceKey.isPressed);
            if (door.CanStartKeyTurn && (handle.Held || alternate || pressed && !waitingForRelease))
            {
                if (!holding) GameEvents.RaiseViewmodelInteractionChanged(interactor,door,true);
                holding = true;
                door.InteractFrom(player.transform.position);
            }
            else Stop();
            if (!door.IsLocked) { ConfirmUnlock(); return; }
            gauge.rectTransform.anchorMax = new(((IInteractionProgress)door).Progress?.Fraction ?? 0,1);
            status.text = !door.CanStartKeyTurn ? "Find Crane’s room key" :
                holding ? (gauge.rectTransform.anchorMax.x < .5f ? "Inserting key…" : "Turning key…") : "Hold to insert and turn";
        }

        void ConfirmUnlock()
        {
            if (closeAt <= 0)
            {
                Stop();
                handle.gameObject.SetActive(false);
                gauge.rectTransform.anchorMax = Vector2.one;
                status.text = "Key turned · door unlocked";
                closeAt = Time.unscaledTime + 1.25f;
            }
            if (Time.unscaledTime >= closeAt) Close();
        }

        void Stop()
        {
            if (!holding) return;
            holding = false;
            if (door) door.StopInteract();
            if (interactor && door) GameEvents.RaiseViewmodelInteractionChanged(interactor,door,false);
        }

        void OnApplicationFocus(bool focus) { if (!focus) Close(); }

        void Close()
        {
            Cleanup();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy() => Cleanup();

        void Cleanup()
        {
            if (closed) return;
            closed = true;
            Stop();
            GameEvents.PlayerDeath -= Close;
            GameEvents.CatchRequested -= Close;
            if (player) player.UnlockControls(this);
            bool caught = player && player.GetComponent<PlayerHealthState>() is { IsCaught: true };
            Cursor.lockState = caught ? CursorLockMode.None : priorLock;
            Cursor.visible = caught || priorCursor;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (current == this) current = null;
        }
    }
}
