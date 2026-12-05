using System;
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
        internal static bool IsOpen => current;
#if UNITY_EDITOR
        internal static bool PhysicalFixture { get; set; }
#endif
        internal DeviceSession Session { get; private set; }
        Interactor interactor;
        FirstPersonController player;
        CampaignAxeEquipment equipment;
        bool torchWasDrawn, torchWasLit, restoreCursor, waitingForRelease;
        CursorLockMode priorLock;
        bool priorCursor;
        InputAction interact;
        DeviceShowcase showcase;
        Action<DeviceSession> completed;
        Transform stationView;
        SubtitleUI captions;
        IInteractable pose;
        CanvasGroup layer;
        RectTransform face, meter, secondaryMeter;
        Text status, resources, paletteLabel;
        readonly Button[] actions = new Button[9];
        Button heldAction;
        RectTransform dial;
        float openingAt, closeAt, poseUntil, nextRefresh, lastPointerAngle, wheelTravel;
        bool pointerDown, holding, ended, signalAtOpen;
        bool reducedMotion;
        int activeWheel;
        float fuelAtOpen;
        string feedback;
        float feedbackUntil;

        internal static bool TryOpen(Interactor source, FirstPersonController controller, IInteractable focus, InputAction binding)
        {
#if UNITY_EDITOR
            if (PhysicalFixture) return false;
#endif
            if (current || controller.InteractionBlocked || DeviceShowcase.Active) return false;
            var session = DeviceSession.From(focus);
            if (session == null) return false;
            var popup = new GameObject("Device popup").AddComponent<DevicePopup>();
            popup.interactor = source;
            popup.player = controller;
            popup.interact = binding;
            popup.waitingForRelease = true;
            popup.Initialize(session);
            return true;
        }

        internal static DevicePopup OpenDemo(DeviceSession session, DeviceShowcase host, Transform view, Action<DeviceSession> result)
        {
            var popup = new GameObject("Demonstration device popup").AddComponent<DevicePopup>();
            popup.showcase = host;
            popup.stationView = view;
            popup.completed = result;
            popup.Initialize(session);
            return popup;
        }

        internal static bool CancelActive()
        {
            if (!current || current.showcase) return false;
            current.Close(false, immediate: true);
            return true;
        }

        void Initialize(DeviceSession session)
        {
            current = this;
            Session = session;
            Session.Phase = DevicePhase.Opening;
            openingAt = Time.unscaledTime;
            reducedMotion = GameSettingsManager.Instance &&
                GameSettingsManager.Instance.CurrentOptions.motionSicknessReduction;
            priorLock = Cursor.lockState;
            priorCursor = Cursor.visible;
            restoreCursor = true;
            if (player)
            {
                player.LockControls(this, lockLook: true);
                captions = SubtitleUI.Instance;
                if (captions) captions.SetDeviceSpace(true);
                if (session.Kind is DeviceKind.Dynamo or DeviceKind.Fuel && player.FpvHands is { } torch)
                {
                    torchWasDrawn = torch.IsEquipped;
                    torchWasLit = torch.IsOn;
                    torch.HolsterForHands();
                }
                if (session.Kind == DeviceKind.Dynamo && player.TryGetComponent<CampaignAxeEquipment>(out var axe) &&
                    axe.BeginHandling()) equipment = axe;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameEvents.PlayerDeath += Interrupted;
            Build();
            switch (session.Owner)
            {
                case LanternInteract fuel:
                    fuelAtOpen = fuel.ReceivingLamp.CurrentFuel;
                    break;
                case RadioSignalTracker radio:
                    signalAtOpen = radio.SignalLocated;
                    radio.PopupTuning = true;
                    if (!radio.IsTuning) radio.Interact();
                    radio.StopInteract();
                    ShowPose(radio, persistent: true);
                    break;
            }
            Refresh();
        }

        void Build()
        {
            int index = (int)Session.Kind;
            var canvas = DeviceSkin.Canvas(transform, "Mini-game interface", 80);
            layer = canvas.gameObject.AddComponent<CanvasGroup>();
            Plate(Rect(canvas, "Dim world", Vector2.zero, Vector2.one), new Color(0,0,0,.28f), true);
            var panel = Rect(canvas, "Device frame", new(.98f,.5f), new(.98f,.5f), new(-592,-313), new(0,313));
            face = Panel(panel);
            Label(Rect(face, "Location", new(.05f,.9f), new(.84f,.96f)), DeviceCatalog.Locations[index], 17, Brass);
            Label(Rect(face, "Device title", new(.05f,.817f), new(.88f,.903f)), DeviceCatalog.Titles[index], 31, Bone, title:true);
            Action(Rect(face, "Cancel device", new(.89f,.9f), new(.96f,.962f)), "×", () => Close(false), 24);
            Plate(Rect(face, "Divider", new(.05f,.803f), new(.95f,.805f)), Brass);
            var artwork = Rect(face, "Device detail", new(.06f,.565f), new(.94f,.786f));
            Plate(artwork, new Color32(20,28,34,255), rounded:true);
            var preview = Preview(Session.Kind);
            if (preview)
            {
                var photo = Rect(artwork, "Production device preview", new(.004f,.009f), new(.996f,.991f)).gameObject.AddComponent<RawImage>();
                photo.texture = preview;
                photo.raycastTarget = false;
            }
            if (Session.Kind is DeviceKind.Dynamo or DeviceKind.Radio)
            {
                var control = Rect(artwork, "Interactive dial", new(.67f,.5f), new(.67f,.5f), new(-49,-49), new(49,49));
                var ring = Plate(control, Slate, true, true);
                ring.color = new Color32(32,42,48,248);
                dial = Rect(control, "Angle indicator", new(.5f,.5f), new(.5f,.5f), new(-6,-6), new(6,6));
                Plate(Rect(dial, "Brass pointer", new(.5f,.5f), new(.5f,.5f), new(-4,15), new(4,46)), Brass, rounded:true);
                Label(Rect(control, "Dial legend", new(.04f,.02f), new(.96f,.31f)),
                    Session.Kind == DeviceKind.Dynamo ? "CRANK" : "TUNE", 13, Bone, TextAnchor.MiddleCenter);
                control.gameObject.AddComponent<DeviceGesture>().Popup = this;
            }
            paletteLabel = Label(Rect(artwork, "Instrument state", new(.035f,.06f), new(.56f,.37f)), "", 19, Bone);
            Label(Rect(face, "Instructions", new(.06f,.481f), new(.94f,.554f)), DeviceCatalog.Instructions[index], 19, Bone);
            resources = Label(Rect(face, "Resources", new(.06f,.43f), new(.94f,.48f)), "", 17, Brass);
            meter = Bar(.411f);
            secondaryMeter = Bar(.388f);
            var work = Rect(face, "Device controls", new(.06f,.166f), new(.94f,.363f));
            BuildControls(work);
            status = Label(Rect(face, "Device feedback", new(.06f,.078f), new(.94f,.164f)), "", 21, Bone);
            string binding = interact?.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions, group:"Keyboard&Mouse");
            Label(Rect(face, "Inputs", new(.06f,.021f), new(.94f,.078f)),
                Session.HoldDevice && !string.IsNullOrEmpty(binding) ? $"[{binding}] Operate  ·  [Esc] Close" :
                "Tab or arrows to select  ·  Enter to use  ·  Esc to close", 15, Bone);
            if (showcase) showcase.AttachNavigation(canvas, face);
            SelectFirst();
        }

        RectTransform Bar(float y)
        {
            var track = Rect(face, "Gauge", new(.06f,y), new(.94f,y+.011f));
            Plate(track, Slate, rounded:true);
            var fill = Rect(track, "Gauge fill", Vector2.zero, new(0,1));
            Plate(fill, Brass, rounded:true);
            return fill;
        }

        void BuildControls(RectTransform work)
        {
            switch (Session.Kind)
            {
                case DeviceKind.Fuse:
                    Row(work, 0, 3, 1, new[] {"Slot A", "Slot B", "Slot C"}, 1);
                    Row(work, 1, 3, 1, new[] {"Switch A", "Switch B", "Switch C"}, 4);
                    Row(work, 2, 3, 1, new[] {"Collect the spare"}, 8);
                    break;
                case DeviceKind.Padlock:
                    Row(work, 0, 2, 1, new[] {"0", "0", "0", "0"}, 0);
                    for (int i = 0; i < 4; i++)
                    {
                        var selector = actions[i].gameObject.AddComponent<DeviceGesture>();
                        selector.Popup = this;
                        selector.Wheel = i;
                    }
                    Row(work, 1, 2, 1, new[] {"Test shackle", "Read service tag"}, 4);
                    break;
                case DeviceKind.Tape:
                    Row(work, 0, 2, 1, new[] {"Power", "Play", "Stop"}, 0);
                    break;
                case DeviceKind.Radio:
                    Row(work, 0, 2, 1, new[] {"Tune left", "Tune right"}, 0);
                    break;
                case DeviceKind.Generator:
                    Row(work, 0, 2, 1, new[] {"Operate starter"}, 0);
                    break;
                default:
                    var button = Rect(work, "Hold device control", new(0,.48f), new(1,.98f));
                    var label = Session.Kind == DeviceKind.Fuel ? "Hold to transfer" :
                        Session.Kind == DeviceKind.Key ? "Hold to turn key" : "Tap or hold crank";
                    heldAction = Action(button, label, null, 22);
                    var gesture = button.gameObject.AddComponent<DeviceGesture>();
                    gesture.Popup = this;
                    break;
            }
        }

        void Row(Transform root, int row, int rows, float width, string[] labels, int start)
        {
            float upper = 1f - (float)row / rows;
            float lower = upper - 1f / rows;
            for (int column = 0; column < labels.Length; column++)
            {
                int id = start + column;
                var area = Rect(root, labels[column], new((float)column / labels.Length,lower),
                    new(width * (column+1) / labels.Length,upper), new(2,3), new(-2,-3));
                actions[id] = Action(area, labels[column], () => Operate(id), labels.Length == 4 ? 23 : 18);
            }
        }

        void SelectFirst()
        {
            if (!EventSystem.current) return;
            foreach (var button in actions)
                if (button)
                {
                    EventSystem.current.SetSelectedGameObject(button.gameObject);
                    return;
                }
            if (heldAction) EventSystem.current.SetSelectedGameObject(heldAction.gameObject);
        }

        void Update()
        {
            if (ended) return;
            if (!Session.Owner || !Session.Owner.isActiveAndEnabled || Time.timeScale <= 0f)
            {
                Interrupted();
                return;
            }
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true && EventSystem.current)
                CycleSelection(Keyboard.current.shiftKey.isPressed ? -1 : 1);
            if (Session.Phase == DevicePhase.Opening)
            {
                float t = reducedMotion ? 1 : Mathf.Clamp01((Time.unscaledTime - openingAt) / .16f);
                layer.alpha = t;
                face.localScale = Vector3.one * Mathf.Lerp(.985f, 1f, t);
                if (t >= 1)
                {
                    Session.Phase = DevicePhase.Ready;
                    if (Session.Owner is FusePanel { IsOpen: false }) Operate(0);
                }
            }
            if (closeAt > 0 && Time.unscaledTime >= closeAt)
            {
                Close(true);
                return;
            }
            if (Session.HoldDevice && !Session.Finished)
            {
                bool pressed = interact?.IsPressed() ?? false;
                if (!pressed) waitingForRelease = false;
                bool focusedHold = EventSystem.current && heldAction &&
                    EventSystem.current.currentSelectedGameObject == heldAction.gameObject &&
                    (Keyboard.current?.enterKey.isPressed == true || Keyboard.current?.spaceKey.isPressed == true);
                bool request = pointerDown || focusedHold || (pressed && !waitingForRelease);
                if (request) Hold();
                else if (holding) Release(true);
            }
            if (dial && !reducedMotion)
            {
                float angle = Session.Owner is CrankStation crank ? crank.PresentationAngle :
                    Mathf.Lerp(-135, 135, ((RadioSignalTracker)Session.Owner).Frequency);
                dial.localRotation = Quaternion.Euler(0,0,-angle);
            }
            if (poseUntil > 0 && Time.unscaledTime >= poseUntil) ClearPose();
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .10f;
                Refresh();
                if (showcase) showcase.ExplainState(Session.Phase);
            }
        }

        void CycleSelection(int direction)
        {
            if (heldAction)
            {
                EventSystem.current.SetSelectedGameObject(heldAction.gameObject);
                return;
            }
            int prior = Array.FindIndex(actions, button => button &&
                button.gameObject == EventSystem.current.currentSelectedGameObject);
            if (prior < 0) prior = direction > 0 ? actions.Length - 1 : 0;
            for (int step = 1; step <= actions.Length; step++)
            {
                int index = (prior + direction * step + actions.Length) % actions.Length;
                if (!actions[index] || !actions[index].IsInteractable()) continue;
                EventSystem.current.SetSelectedGameObject(actions[index].gameObject);
                break;
            }
        }

        void ShowPose(IInteractable target, bool persistent = false)
        {
            if (!interactor || target == null) return;
            if (!ReferenceEquals(pose, target))
            {
                ClearPose();
                pose = target;
                GameEvents.RaiseViewmodelInteractionChanged(interactor, target, true);
            }
            poseUntil = persistent ? 0 : Time.unscaledTime + .35f;
        }

        void ClearPose()
        {
            if (interactor && pose != null)
                GameEvents.RaiseViewmodelInteractionChanged(interactor, pose, false);
            pose = null;
            poseUntil = 0f;
        }

        void Operate(int id)
        {
            if (ended || Session.Finished) return;
            Session.Phase = DevicePhase.Playing;
            Session.Actions++;
            switch (Session.Owner)
            {
                case FusePanel panel:
                    bool denied = id is 1 or 2 || id is 4 or 5 or 6 && panel.Cartridge != 2 ||
                        id == 3 && panel.Cartridge == 1 && !panel.HasSpare;
                    if (panel.CanOperate(id)) ShowPose(Session.PoseFor(id));
                    Session.Operate(id);
                    if (denied) Wrong(panel.Describe(id));
                    else feedbackUntil = 0;
                    break;
                case FuelStorageLock padlock:
                    if (id == 5) Message(padlock.Describe(5));
                    else
                    {
                        if (id < 4) activeWheel = id;
                        ShowPose(Session.PoseFor(id));
                        Session.Operate(id);
                        if (id == 4 && !padlock.Unlocked) Wrong(padlock.Describe(4));
                    }
                    break;
                case Generator generator:
                    generator.Interact();
                    generator.StopInteract();
                    ShowPose(generator);
                    Succeed("Restart attempted · generator flooded");
                    break;
                case RadioSignalTracker radio:
                    radio.MoveDial(id == 0 ? -1 : 1);
                    break;
                case RecordedTransmitter tape:
                    if (!tape.CanOperate(id)) Wrong(tape.Describe(id));
                    else
                    {
                        feedbackUntil = 0;
                        ShowPose(Session.PoseFor(id));
                        Session.Operate(id);
                        if (id == 2 && tape.HasDiscovered && !tape.IsPlaying)
                            Succeed("Recording confirmed · tape stopped");
                    }
                    break;
            }
            Refresh();
        }

        void Hold()
        {
            if (!holding)
            {
                holding = true;
                Session.Actions++;
                Session.Phase = DevicePhase.Playing;
                if (Session.Owner is not LockedRoomDoor { CanStartKeyTurn: false })
                    ShowPose(Session.Owner as IInteractable, persistent: true);
            }
            if (Session.Owner is LockedRoomDoor door)
            {
                if (door.CanStartKeyTurn) door.InteractFrom(player ? player.transform.position : stationView.position);
            }
            else if (Session.Owner is IInteractable operation) operation.Interact();
        }

        void Release(bool submit)
        {
            if (!holding) return;
            holding = false;
            if (submit && Session.Owner is IInteractionRelease release) release.ReleaseInteract();
            if (Session.Owner is IInteractable operation) operation.StopInteract();
            ClearPose();
        }

        internal void PointerDown(RectTransform area, PointerEventData data, int wheel)
        {
            if (ended || Session.Finished) return;
            if (wheel >= 0) { activeWheel = wheel; return; }
            if (Session.HoldDevice)
            {
                pointerDown = true;
                wheelTravel = 0;
                lastPointerAngle = Angle(area, data);
                Hold();
            }
            else lastPointerAngle = Angle(area, data);
        }

        internal void PointerUp()
        {
            pointerDown = false;
        }

        internal void Drag(RectTransform area, PointerEventData data)
        {
            if (ended || Session.Finished) return;
            float angle = Angle(area, data);
            float turn = Mathf.DeltaAngle(lastPointerAngle, angle);
            lastPointerAngle = angle;
            if (Session.Owner is RadioSignalTracker) wheelTravel += turn;
            else if (Session.Owner is CrankStation && pointerDown) wheelTravel += Mathf.Min(turn, 0f);
            else return;
            if (Mathf.Abs(wheelTravel) < 24f) return;
            if (Session.Owner is RadioSignalTracker)
                Operate(wheelTravel < 0 ? 1 : 0);
            else
            {
                Release(true);
                Hold();
            }
            wheelTravel = 0f;
        }

        static float Angle(RectTransform area, PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, data.position, data.pressEventCamera, out var point);
            return Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg;
        }

        internal void Scroll(float delta, int wheel)
        {
            if (Mathf.Abs(delta) < .01f) return;
            if (Session.Owner is FuelStorageLock) Operate(wheel >= 0 ? wheel : activeWheel);
            else if (Session.Owner is RadioSignalTracker radio && !radio.PopupTuning) Operate(delta < 0 ? 0 : 1);
        }

        void Refresh()
        {
            if (!Session.Owner || Session.Finished) return;
            status.color = Time.unscaledTime < feedbackUntil && Session.Phase == DevicePhase.Failure ? Error : Bone;
            string shown = Time.unscaledTime < feedbackUntil ? feedback : null;
            switch (Session.Owner)
            {
                case FusePanel panel:
                    for (int i=0;i<3;i++) ButtonText(i+4,$"Switch {(char)('A'+i)} · {(panel.SwitchOn(i) ? "On" : "Off")}");
                    ButtonText(3, panel.Cartridge switch { 0 => "Remove C", 1 => "Fit spare in C", _ => "C installed" });
                    ButtonText(8, panel.HasSpare ? "Spare in inventory" : "Collect the spare");
                    resources.text = panel.HasSpare ? "Replacement cartridges · 1" : "Replacement cartridges · 0";
                    paletteLabel.text = panel.Cartridge switch { 0 => "C BURNED", 1 => "C EMPTY", _ => "C FITTED" };
                    Gauge(meter, panel.RepairProgress.Fraction);
                    if (panel.Ready) Succeed("Circuit restored · all switches live");
                    else status.text = shown ?? panel.RepairProgress.Caption;
                    break;
                case FuelStorageLock padlock:
                    for (int i=0;i<4;i++) ButtonText(i, padlock.Digit(i).ToString());
                    paletteLabel.text = padlock.Unlocked ? "SHACKLE RELEASED" : "SHACKLE LOCKED";
                    resources.text = $"Wheel {activeWheel+1} selected";
                    status.text = shown ?? "Align four digits, then test the shackle.";
                    if (padlock.Unlocked) Succeed("Correct combination · reserve unlocked");
                    break;
                case LanternInteract fuel:
                    var lamp = fuel.ReceivingLamp;
                    resources.text = $"Can {fuel.FuelRemaining:0.0} L    Tank {lamp.CurrentFuel:0.0} / {lamp.FuelCapacity:0} L";
                    paletteLabel.text = fuel.Pouring ? "PORT OPEN" : "PORT CLOSED";
                    status.text = fuel.Pouring ? "Transfer active · release any time" : "Hold to transfer";
                    Gauge(meter, lamp.CurrentFuel/Mathf.Max(.01f,lamp.FuelCapacity));
                    if (!fuel.Pouring && lamp.CurrentFuel > fuelAtOpen && !fuel.CanTransferFuel)
                        Succeed("Fuel transfer complete");
                    break;
                case Generator generator:
                    paletteLabel.text = "POWER OFFLINE";
                    resources.text = "Flooded generator · starter available";
                    status.text = generator.RestartAttempted ? "Restart attempted · generator flooded" : "Ready to check the starter";
                    break;
                case CrankStation crank:
                    paletteLabel.text = $"BEACON {crank.Charge:P0}";
                    resources.text = $"Charge {crank.Charge:P0}    Stamina {crank.StaminaFraction:P0}";
                    status.text = crank.Prompt;
                    Gauge(meter, crank.Charge);
                    Gauge(secondaryMeter, crank.StaminaFraction);
                    if (showcase && crank.Charge >= .82f) Succeed("Beacon charged · demonstration complete");
                    break;
                case RadioSignalTracker radio:
                    paletteLabel.text = $"DIAL {radio.Frequency:P0}";
                    resources.text = $"Signal strength {radio.Strength:P0}";
                    status.text = radio.SignalLocated ? "Signal located" : "Search the band for Marta's signal";
                    Gauge(meter, radio.Strength);
                    if (radio.SignalLocated && !signalAtOpen) Succeed("Signal located · receiver tuned");
                    break;
                case RecordedTransmitter tape:
                    paletteLabel.text = tape.IsPlaying ? "TAPE RUNNING" : "TAPE STOPPED";
                    resources.text = tape.IsPowered ? "Transport powered" : "Transport off";
                    status.text = shown ?? (tape.IsPlaying ? "Listen to the recording before stopping." : "Ready to play");
                    Gauge(meter, tape.PlaybackFraction);

                    break;
                case LockedRoomDoor door:
                    paletteLabel.text = door.IsLocked ? "LOCK ENGAGED" : "DOOR UNLOCKED";
                    resources.text = door.CanStartKeyTurn ? "Crane's room key available" : "Crane's room key required";
                    status.text = door.CanStartKeyTurn ? "Hold to insert and turn" : "The room key is missing";
                    Gauge(meter, ((IInteractionProgress)door).Progress?.Fraction ?? 0f);
                    if (!door.IsLocked) Succeed("Key turned · door unlocked");
                    break;
            }
        }

        void ButtonText(int id, string value)
        {
            var label = actions[id].GetComponentInChildren<Text>();
            if (label.text != value) label.text = value;
        }

        static void Gauge(RectTransform fill, float value) => fill.anchorMax = new(Mathf.Clamp01(value),1);
        void Message(string value) { feedback = value; feedbackUntil = Time.unscaledTime + 2.7f; }
        void Wrong(string value)
        {
            Session.Incorrect++;
            Session.Phase = DevicePhase.Failure;
            Message(value);
        }

        void Succeed(string text)
        {
            if (Session.Finished) return;
            Session.Finished = true;
            Session.Phase = DevicePhase.Success;
            status.color = Success;
            status.text = text;
            Release(false);
            if (showcase)
            {
                showcase.ExplainState(Session.Phase);
                completed?.Invoke(Session);
            }
            else closeAt = Time.unscaledTime + (Session.Kind == DeviceKind.Generator ? 2.1f : 1.25f);
        }

        internal void Close(bool successful, bool immediate = false)
        {
            if (ended) return;
            Session.Phase = successful ? DevicePhase.Closing : DevicePhase.Cancelled;
            Cleanup();
            if (showcase && !successful) completed?.Invoke(Session);
            if (immediate || reducedMotion || !isActiveAndEnabled) Destroy(gameObject);
            else StartCoroutine(Fade());
        }

        System.Collections.IEnumerator Fade()
        {
            float start = Time.unscaledTime;
            layer.blocksRaycasts = false;
            while (Time.unscaledTime < start + .14f)
            {
                layer.alpha = 1f - (Time.unscaledTime - start) / .14f;
                yield return null;
            }
            Destroy(gameObject);
        }

        void Interrupted() => Close(false, immediate:true);

        void OnDestroy() => Cleanup();

        void Cleanup()
        {
            if (ended) return;
            ended = true;
            GameEvents.PlayerDeath -= Interrupted;
            Release(false);
            ClearPose();
            if (Session?.Owner is RadioSignalTracker radio && radio) radio.StopPanelTuning();
            if (equipment) equipment.EndHandling();
            if (captions) captions.SetDeviceSpace(false);
            if (player)
            {
                player.UnlockControls(this);
                if (torchWasDrawn && player.GetComponent<PlayerHealthState>() is not { IsCaught: true })
                    player.FpvHands?.RestoreAfterPickup(torchWasLit);
            }
            if (restoreCursor)
            {
                bool caught = player && player.GetComponent<PlayerHealthState>() is { IsCaught: true };
                Cursor.lockState = caught ? CursorLockMode.None : priorLock;
                Cursor.visible = caught || priorCursor;
            }
            if (current == this) current = null;
        }
    }
}
