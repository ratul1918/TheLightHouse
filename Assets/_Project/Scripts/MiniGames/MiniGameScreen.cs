using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static TheLightHouse.DeviceSkin;

namespace TheLightHouse
{
    [DefaultExecutionOrder(-31)]
    internal sealed class MiniGameScreen : MonoBehaviour
    {
        static MiniGameScreen current;
        internal static bool IsOpen => current;
        internal bool ReadyForNavigation => canvas && canvas.gameObject.activeSelf;
        internal static bool AllowsPose(FirstPersonController controller) =>
            current && current.player == controller && controller.AllowsDevicePose(current);
        const float ShowcaseChargeTarget = .82f;
        const float MinimumReachSeconds = .32f;
        internal DeviceSession Session { get; private set; }
        MiniGameDefinition definition;
        DeviceShowcase showcase;
        Interactor interactor;
        IInteractable pose;
        FirstPersonController player;
        CampaignAxeEquipment equipment;
        MiniGameInput input;
        MiniGameRewards reward;
        ArcadeChallenge challenge;
        ArcadeBoard board;
        RectTransform canvas, frame, commandArea, notice, technical;
        Image backdrop;
        Text status, controls, resource;
        Button primary, contextual, powerSwitch;
        MiniGameHold assist;
        GameObject priorSelection;
        CursorLockMode priorLock;
        bool priorCursor, torchDrawn, torchOn, active, paused, started, resultPublished, closing, opened;
        float revealAt, attemptAt, playedSeconds, nextRefresh, clearPoseAt;
        [SerializeField, Min(.01f)] float fadeSeconds = .18f;
        [SerializeField, Min(.12f)] float repairStepSeconds = .34f;
        float nextRepair;
        CanvasGroup cover;
        float shownAt;
        int attempt;
        string sessionId;
        bool resumeAfterTechnical;
        AudioSource fragmentSource;
        float fragmentEnd;
        string fragmentText;

        internal static bool TryOpen(DeviceSession session, Interactor source, FirstPersonController player,
            IInteractable focus, InputAction interact)
        {
            var game = MiniGameDefinition.For(session.Kind);
            if (game == null || current) return false;
            if (session.Owner is FusePanel { Ready: true } or FuelStorageLock { Unlocked: true } or
                Generator { RestartAttempted: true } or RadioSignalTracker { SignalLocated: true }) return false;
            if (session.Owner is RecordedTransmitter { CanReconstruct: false }) return false;
            var view = new GameObject(game.Title).AddComponent<MiniGameScreen>();
            view.interactor = source;
            view.player = player;
            view.input = new(player.MiniGameMoveInput, interact);
            view.Open(session, game, focus);
            return true;
        }

        internal static MiniGameScreen OpenDemo(DeviceSession session, DeviceShowcase showcase)
        {
            if (current) return null;
            var game = MiniGameDefinition.For(session.Kind);
            var view = new GameObject(game.Title).AddComponent<MiniGameScreen>();
            view.showcase = showcase;
            view.input = new(null, null);
            view.Open(session, game, null);
            return view;
        }

        internal static bool CancelCampaign()
        {
            if (!current || current.showcase) return false;
            current.Close();
            return true;
        }

        void Open(DeviceSession session, MiniGameDefinition game, IInteractable focus)
        {
            current = this;
            Session = session;
            definition = game;
            sessionId = Guid.NewGuid().ToString("D");
            opened = true;
            priorLock = Cursor.lockState;
            priorCursor = Cursor.visible;
            priorSelection = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            if (player)
            {
                player.LockControls(this, lockLook: true);
                if (session.Kind is DeviceKind.Dynamo or DeviceKind.Fuel && player.FpvHands is { } torch)
                {
                    torchDrawn = torch.IsEquipped;
                    torchOn = torch.IsOn;
                    torch.HolsterForHands();
                }
                if (session.Kind == DeviceKind.Dynamo && player.TryGetComponent<CampaignAxeEquipment>(out var axe) &&
                    axe.BeginHandling()) equipment = axe;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameEvents.PlayerDeath += Interrupted;
            GameEvents.CatchRequested += Interrupted;
            if (session.Owner is RecordedTransmitter tape) tape.BeginReconstruction();
            if (player && session.Owner is FusePanel { IsOpen: false }) session.Operate(0);
            ShowPose(focus);
            revealAt = Time.unscaledTime + (interactor ? Mathf.Max(MinimumReachSeconds, interactor.ReachDuration) : 0);
            if (!showcase) BuildPanel();
        }

        void BuildPanel()
        {
            Build();
            canvas.gameObject.SetActive(false);
            Prepare();
        }

        void Build()
        {
            canvas = DeviceSkin.Canvas(transform, "Standalone mini-game", 80);
            cover = canvas.gameObject.AddComponent<CanvasGroup>();
            cover.alpha = 0;
            backdrop = Plate(Rect(canvas, "World scrim", Vector2.zero, Vector2.one), new(0,0,0,.63f), true);
            frame = Panel(Rect(canvas, "Instrument case", new(.5f,.5f), new(.5f,.5f), new(-610,-320), new(610,320)));
            var preview = Rect(frame,"Equipment plate",new(.039f,.914f),new(.106f,.989f)).gameObject.AddComponent<RawImage>();
            preview.texture = showcase && showcase.CurrentPreview ? showcase.CurrentPreview : Preview(Session.Kind);
            preview.raycastTarget = false;
            int number = Array.IndexOf(MiniGameDefinition.All,definition)+1;
            Label(Rect(frame,"Station number",new(.122f,.914f),new(.175f,.99f)),number.ToString("00"),26,Brass,title:true);
            Plate(Rect(frame,"Separator",new(.167f,.927f),new(.167f,.974f),default,new(2,0)),Brass);
            Label(Rect(frame, "Challenge title",new(.184f,.908f),new(.61f,.99f)),showcase && showcase.Ranked && CoastClient.Current.State.game=="beacon-survival"?"Beacon Survival":definition.Title,30,Bone,title:true);
            Label(Rect(frame,"Station plate",new(.602f,.927f),new(.84f,.98f)),
                showcase && showcase.Ranked ? "ONLINE CHALLENGE" : showcase ? "HARROW ROCK   /   PRACTICE" : definition.Summary,14,Brass,TextAnchor.MiddleRight);
            resource = Label(Rect(frame, "Device state",new(.66f,.859f),new(.968f,.919f)), "", 18,Brass,TextAnchor.MiddleRight);
            Label(Rect(frame, "Objective",new(.035f,.858f),new(.64f,.918f)),showcase && showcase.Ranked ? RaceObjective(CoastClient.Current.State) : definition.Objective,18,Bone);
            Action(Rect(frame,"Close challenge",new(.86f,.929f),new(.969f,.983f)),showcase && showcase.Ranked ? "Leave" : showcase ? "Showcase" : "Exit  [Esc]",
                () => { if (showcase) showcase.BackToLibrary(); else Close(); },16);
            var visual = Rect(frame, "Gameplay board", new(.035f,.217f), new(.965f,.851f));
            board = visual.gameObject.AddComponent<ArcadeBoard>();
            var ratio = visual.gameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            ratio.aspectRatio = ArcadeBoard.Size.x / ArcadeBoard.Size.y;
            // The holder keeps aspect fitting inside the instrument area at each output size.
            var holder = Rect(frame,"Board aperture",new(.035f,.219f),new(.965f,.85f));
            visual.SetParent(holder,false);
            visual.SetAsLastSibling();
            Plate(Rect(frame,"Readout",new(.035f,.157f),new(.965f,.208f)),new Color32(7,16,20,210));
            Plate(Rect(frame,"Readout index",new(.035f,.157f),new(.035f,.208f),default,new(4,0)),Brass);
            status = Label(Rect(frame,"Live feedback",new(.05f,.156f),new(.96f,.211f)), "", 17,Brass);
            status.resizeTextForBestFit = true;
            status.resizeTextMinSize = 13;
            status.resizeTextMaxSize = 17;
            controls = Label(Rect(frame,"Challenge controls",new(.036f,.093f),new(.966f,.155f)), "", 16,Bone);
            controls.supportRichText = true;
            controls.resizeTextForBestFit = true;
            controls.resizeTextMinSize = 13;
            controls.resizeTextMaxSize = 16;
            commandArea = Rect(frame,"Challenge actions",new(.035f,.022f),new(.965f,.09f));
            primary = Action(Rect(commandArea,"Primary action",new(.817f,0),Vector2.one),"Start",Primary,19);
            contextual = Action(Rect(commandArea,"Context action",new(.666f,0),new(.802f,1)),"",Context,17);
            if (Session.Kind == DeviceKind.Tape)
            {
                powerSwitch = Action(Rect(commandArea,"Recorder power",new(.667f,0),new(.735f,1)),
                    "Power", () => { if (!paused) reward.ToggleTapePower(); },15);
                powerSwitch.gameObject.SetActive(false);
            }
            if (showcase) showcase.AttachArcadeNavigation(this, commandArea);
        }

        void Prepare()
        {
            ClearNotice();
            reward?.Interrupt();
            if (fragmentSource) fragmentSource.Stop();
            if (attempt > 0) ClearPose();
            attempt++;
            active = paused = started = resultPublished = false;
            playedSeconds = 0;
            Session.Phase = DevicePhase.Ready;
            reward = new(Session, definition, ShowPose);
            if(showcase && showcase.Ranked && Session.Kind==DeviceKind.Fuel)
                reward.RequiredLitres=CoastClient.Current.State.target;
            if (powerSwitch)
            {
                contextual.GetComponent<RectTransform>().anchorMin = new(.666f,0);
                SetButton(powerSwitch,null);
            }
            if (Session.Kind is DeviceKind.Fuel or DeviceKind.Tape) Voice.VoiceDatabase.Preload();
            challenge = definition.Create(showcase && showcase.Ranked ? .85f : Session.Owner is CrankStation crank ? crank.Cadence : .85f);
            previousContact = challenge.Contact;
            if (challenge is LostMemories memories) memories.Inspect = InspectFragment;
            board.gameObject.SetActive(true);
            board.Game = challenge;
            board.AcceptInput = false;
            board.SetVerticesDirty();
            controls.text = Session.Kind switch
            {
                DeviceKind.Fuse => "Move along copper wires. Red diamonds trip the circuit. A red ring warns where the short moves next.",
                DeviceKind.Fuel => "Drag a pipe or use Move + Enter   ·   [R] Rotate   ·   [X] Remove   ·   [Space] Test flow",
                DeviceKind.Generator => "Drag a gear to a bearing or use Move + Enter   ·   [X] Remove   ·   [Space] Engage drive",
                DeviceKind.Dynamo => $"Match the arrow at the gold line   ·   Hold [{input.InteractLabel}] or Assist to crank continuously",
                DeviceKind.Radio => "Move up or down one channel at a time. Avoid red interference. Missing a signal requires a new sweep.",
                DeviceKind.Padlock => "Drag the dial or hold left or right. Let the ball settle at each junction. Avoid red wells.",
                DeviceKind.Tape => "Drag strips to the upper row or use Move + Enter   ·   [I] Listen   ·   [Space] Join strips",
                _ => definition.Controls
            };
            controls.text = controls.text.Replace("[","<color=#F3C981>[").Replace("]","]</color>");
            SetButton(primary,"Start");
            ContextLabel();
            status.text = Session.Owner is FuelStorageLock storage ? storage.Describe(5) :
                Session.Owner is FusePanel { HasSpare: false, Cartridge: < 2 } ? "Take the spare cartridge from the cover, then select Start." :
                showcase && showcase.Ranked ? "One attempt   ·   Server clock running" : showcase ? "Practice   ·   No campaign supplies used" : "Select Start when ready. The world stays active.";
            RefreshResource();
            if (canvas.gameObject.activeSelf) Focus(primary);
        }

        void Primary()
        {
            if (closing || paused || technical || reward.Status == MiniGameRewards.State.Repairing) return;
            if (!started) { StartChallenge(); return; }
            if (reward.Status == MiniGameRewards.State.Committed) { LeaveResult(); return; }
            if (Session.Phase == DevicePhase.Failure) { if(showcase && showcase.Ranked) showcase.BackToLibrary(); else Prepare(); return; }
            if (reward.Status == MiniGameRewards.State.Pouring) { reward.StopPour(); return; }
            if (reward.Status == MiniGameRewards.State.Playback) { reward.StopTape(true); return; }
            if (challenge is PowerRush) { if(!showcase || !showcase.Ranked) reward.FinishPower(); return; }
            challenge.Act(ChallengeAction.Test);
            Focus(null);
        }

        void StartChallenge()
        {
            if (Session.Owner is FuelStorageLock { MatchesCombination: false })
            {
                status.text = "Align the wheels with the keeper’s service tag first.";
                return;
            }
            if (Session.Owner is FusePanel { HasSpare: false, Cartridge: < 2 })
            {
                status.text = "Collect the spare cartridge from the opened cover first.";
                return;
            }
            started = active = true;
            Session.Phase = DevicePhase.Playing;
            attemptAt = Time.unscaledTime;
            fragmentText = null;
            status.text = challenge.Status ?? definition.Summary;
            if (!showcase && challenge is PowerRush)
            {
                stormWatch = FindAnyObjectByType<StormEndCondition>();
                finalWatch = FindAnyObjectByType<FinaleDirector>();
            }
            Publish("started");
            board.AcceptInput = true;
            SetButton(primary, challenge is PowerRush ? (showcase && showcase.Ranked ? null : "Finish") : challenge.PrimaryAction);
            ContextLabel();
            Focus(null);
        }

        void Context()
        {
            if (closing || paused || technical || reward.Status == MiniGameRewards.State.Repairing) return;
            if (reward.Status == MiniGameRewards.State.Playback)
            {
                reward.PlayTape();
                return;
            }
            if (!started && Session.Owner is FusePanel { HasSpare: false } fuse && fuse.CanOperate(8))
            {
                ShowPose(Session.PoseFor(8));
                Session.Operate(8);
                status.text = fuse.HasSpare ? "Replacement cartridge in inventory." : "The replacement cartridge is unavailable.";
                ContextLabel();
                return;
            }
            if (active && challenge is LostMemories) challenge.Act(ChallengeAction.Inspect);
            Focus(null);
        }

        void ContextLabel()
        {
            string label = null;
            if (!started && Session.Owner is FusePanel { HasSpare: false, Cartridge: < 2 }) label = "Collect spare";
            if (active && challenge is PowerRush) label = "Hold Assist";
            if (active && challenge is LostMemories) label = challenge.InspectAction;
            SetButton(contextual,label);
            if (active && challenge is PowerRush && !assist) assist = contextual.gameObject.AddComponent<MiniGameHold>();
            if (!started && Session.Owner is FuelStorageLock { MatchesCombination: false }) BuildWheels();
        }

        void BuildWheels()
        {
            ClearNotice();
            var storage = (FuelStorageLock)Session.Owner;
            notice = Panel(Rect(frame,"Combination wheels",new(.20f,.276f),new(.80f,.78f)));
            Label(Rect(notice,"Combination prompt",new(.05f,.76f),new(.95f,.95f)),storage.Describe(5),23,Bone,TextAnchor.MiddleCenter);
            for (int i=0;i<4;i++)
            {
                int wheel = i;
                float left = .10f + i*.205f;
                Button toggle = null;
                toggle = Action(Rect(notice,$"Reserve wheel {i+1}",new(left,.32f),new(left+.18f,.70f)),storage.Digit(i).ToString(), () =>
                {
                    ShowPose(Session.PoseFor(wheel));
                    Session.Operate(wheel);
                    SetButton(toggle,storage.Digit(wheel).ToString());
                },34);
            }
            Action(Rect(notice,"Authorize labyrinth",new(.33f,.085f),new(.67f,.25f)), "Test combination", () =>
            {
                if (!storage.MatchesCombination)
                {
                    status.text = "The wheels do not match the service tag.";
                    return;
                }
                ClearNotice();
                StartChallenge();
            },18);
            primary.gameObject.SetActive(false);
        }

        void ClearNotice()
        {
            if (!notice) return;
            var panel = notice.parent.gameObject;
            panel.SetActive(false);
            Destroy(panel);
            notice = null;
        }

        static void SetButton(Button button, string text)
        {
            button.gameObject.SetActive(text != null);
            if (text == null) return;
            var label = button.GetComponentInChildren<Text>();
            if (label.text != text) label.text = text;
        }

        static void Focus(Button button)
        {
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(button && button.gameObject.activeInHierarchy ? button.gameObject : null);
        }

        void Update()
        {
            if (closing || !opened) return;
            if(showcase && showcase.Ranked && !resultPublished){
                var client=CoastClient.Current;
                if(!client || client.State==null || !client.Signed || client.ServerNow>=client.State.deadline){
                    showcase.BackToLibrary();return;
                }
            }
            if (!Session.Owner || !Session.Owner.isActiveAndEnabled || player && Time.timeScale <= 0)
            { Close(); return; }
            // Keep station instantiation and canvas layout on separate frames.
            if (!canvas) { BuildPanel(); return; }
            if (!canvas.gameObject.activeSelf)
            {
                if (Time.unscaledTime < revealAt) return;
                shownAt = Time.unscaledTime;
                if (Session.Owner is FusePanel { IsOpen: false }) Session.Operate(0);
                canvas.gameObject.SetActive(true);
                Focus(primary);
                if(showcase && showcase.Ranked && Session.Kind is not (DeviceKind.Fuse or DeviceKind.Padlock)) StartChallenge();
            }
            if (cover.interactable && cover.alpha < 1f)
                cover.alpha = Mathf.SmoothStep(0, 1, (Time.unscaledTime - shownAt) / fadeSeconds);
            if (clearPoseAt > 0 && Time.unscaledTime >= clearPoseAt && reward.Status != MiniGameRewards.State.Pouring &&
                !(assist && assist.Held) && !(active && challenge is PowerRush && input.HoldingInteract)) ClearPose();
            input.Read();
            if (!paused && active) RunChallenge();
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true) CycleControl(Keyboard.current.shiftKey.isPressed);
            if (fragmentSource && fragmentSource.isPlaying && fragmentSource.time >= fragmentEnd) fragmentSource.Stop();
            if (!paused) UpdateReward();
            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + .10f;
                RefreshResource();
                if (!paused && reward.Status == MiniGameRewards.State.Playback)
                {
                    var tape = (RecordedTransmitter)Session.Owner;
                    status.text = !tape.IsPowered ? "Transport off. Press Power to resume." :
                        !reward.TapePlaying ? "Transport stopped. Press Play to hear the complete line." :
                        reward.CanFinishTape ? "Recording played. Press Stop to confirm the evidence." : tape.ReconstructionText;
                }
            }
        }

        void CycleControl(bool backward)
        {
            if (!EventSystem.current) return;
            var buttons = canvas.GetComponentsInChildren<Button>();
            var selected = EventSystem.current.currentSelectedGameObject;
            int prior = Array.FindIndex(buttons, button => button.gameObject == selected);
            int direction = backward ? -1 : 1;
            if (prior < 0 && backward) prior = buttons.Length;
            for (int step = 1; step <= buttons.Length; step++)
            {
                int index = (prior + direction * step + buttons.Length + 2) % (buttons.Length + 1);
                if (index == buttons.Length) { Focus(null); return; }
                var next = buttons[index];
                if (next && next.IsInteractable()) { Focus(next); return; }
            }
            Focus(null);
        }

        StormEndCondition stormWatch;
        FinaleDirector finalWatch;
        int previousContact;
        [SerializeField,Range(0,1)] float handlingGain = .26f;
        string RaceObjective(CoastClient.Room r)=>r.rule switch{
            "charge"=>"Sustain the highest average charge for "+r.seconds+" seconds",
            "survival"=>"Hold "+r.target+"% charge for 75% of "+r.seconds+" seconds",
            "transfer"=>"Connect the pipes and transfer "+r.target+" L",
            _=>definition.Objective
        };
        void RunChallenge()
        {
            float dt = Mathf.Min(Time.deltaTime, .1f);
            playedSeconds += dt;
            CoastClient.Current?.Monitor(challenge.Score,challenge.Mistakes);
            if(showcase && showcase.Ranked)
                CoastClient.Current?.Progress(challenge is PowerRush crankRace
                    ? Mathf.RoundToInt(100f * Mathf.Clamp01(crankRace.Charge))
                    : challenge.Score,challenge is PowerRush && (input.HoldingInteract || assist && assist.Held));
            if (challenge is PowerRush power)
            {
                power.Campaign = !showcase;
                power.Healthy = Session.Owner is CrankStation source && source.HealthyLight;
                power.Assisted = input.HoldingInteract || assist && assist.Held;
                power.Update(dt, input.Direction, input.Step);
                reward.RunCrank(power, power.Assisted);
                if (showcase && (showcase.Ranked ? CoastClient.Current.ServerNow>=CoastClient.Current.State.end : power.Charge >= ShowcaseChargeTarget))
                    reward.FinishPower();
            }
            else
            {
                challenge.Update(dt, input.Direction, input.Step);
                input.Commands(challenge);
            }
            if (challenge is not FuelFlow pipes || pipes.ConsumeRedraw()) board.SetVerticesDirty();
            if (Time.unscaledTime >= nextRefresh)
            {
                string message = fragmentSource && fragmentSource.isPlaying ? fragmentText : challenge.Status;
                if (!showcase && challenge is PowerRush { Assisted: true } && Session.Owner is CrankStation station)
                    message = DynamoStatus(station);
                if (!string.IsNullOrEmpty(message) && status.text != message) status.text = message;
            }
            if (challenge.Contact != previousContact)
            {
                previousContact = challenge.Contact;
                string contact = Session.Kind switch
                {
                    DeviceKind.Fuse => "device.fuse.switch",
                    DeviceKind.Fuel => "device.pour.cap",
                    DeviceKind.Padlock => "device.lock.wheel",
                    DeviceKind.Tape => "device.tape.button",
                    DeviceKind.Generator => "device.ratchet",
                    DeviceKind.Radio => "device.dial",
                    _ => null
                };
                if (contact != null) PlayCue(contact, handlingGain);
            }
            if (challenge.Outcome == ChallengeOutcome.Failed && reward.Status == MiniGameRewards.State.Running)
                ShowResult(false, challenge.Status);
            else if (challenge.Outcome == ChallengeOutcome.Won)
            {
                active = board.AcceptInput = false;
                if (fragmentSource) fragmentSource.Stop();
                reward.Authorize();
                if (reward.Status == MiniGameRewards.State.Repairing)
                {
                    nextRepair = Time.time + repairStepSeconds;
                    SetButton(primary,null);
                    controls.text = "Keep the cover open while the contacts close.";
                }
            }
        }

        void UpdateReward()
        {
            switch (reward.Status)
            {
                case MiniGameRewards.State.Repairing:
                    status.text = reward.Detail;
                    if (Time.time >= nextRepair)
                    {
                        reward.AdvanceRepair();
                        nextRepair = Time.time + repairStepSeconds;
                    }
                    break;
                case MiniGameRewards.State.Pouring:
                    board.AcceptInput = false;
                    board.gameObject.SetActive(false);
                    frame.GetComponent<Image>().color = new(.041f,.061f,.071f,.34f);
                    frame.parent.GetComponent<Image>().color = new(.18f,.14f,.09f,.25f);
                    backdrop.color = new(0,0,0,.23f);
                    status.text = "Fuel route open. Fuel is pouring into the beacon tank.";
                    SetButton(primary,"Stop pour");
                    reward.RunPour();
                    break;
                case MiniGameRewards.State.Playback:
                    SetButton(primary,"Stop");
                    contextual.GetComponent<RectTransform>().anchorMin = new(.742f,0);
                    SetButton(contextual,"Play");
                    SetButton(powerSwitch,"Power");
                    break;
                case MiniGameRewards.State.Committed:
                    if (!resultPublished) ShowResult(true, reward.Detail);
                    break;
                case MiniGameRewards.State.Rejected:
                    if (!resultPublished) ShowResult(false, reward.Detail);
                    break;
            }
        }

        void ShowResult(bool success, string text)
        {
            if (resultPublished) return;
            active = board.AcceptInput = false;
            resultPublished = true;
            reward.StopCrank();
            Session.Phase = success ? DevicePhase.Success : DevicePhase.Failure;
            Publish(success ? "completed" : "failed");
            if (success) Publish("reward_committed");
            if (!success && Session.Kind is DeviceKind.Padlock or DeviceKind.Fuse)
                PlayCue(Session.Kind == DeviceKind.Padlock ? "device.lock.denied" : "device.fuse.fault", handlingGain);
            frame.GetComponent<Image>().color = Midnight;
            frame.parent.GetComponent<Image>().color = Brass;
            backdrop.color = new(0,0,0,.63f);
            ClearNotice();
            notice = Panel(Rect(frame,"Challenge result",new(.235f,.326f),new(.765f,.744f)));
            Label(Rect(notice,"Result heading",new(.05f,.66f),new(.95f,.91f)),
                success ? "Task complete" : "Task incomplete",25,success ? Success : Error,TextAnchor.MiddleCenter,true);
            var detail = Label(Rect(notice,"Device reward",new(.08f,.36f),new(.92f,.67f)),text,24,Bone,TextAnchor.MiddleCenter);
            detail.resizeTextForBestFit = true;
            detail.resizeTextMinSize = 15;
            detail.resizeTextMaxSize = 22;
            bool ranked = showcase && showcase.Ranked;
            controls.text = ranked ? "Return to the room for server standings." : success ? (showcase ? "Continue returns to the station list." : "Continue to return to the island.") :
                Session.Kind is DeviceKind.Fuel or DeviceKind.Dynamo
                    ? "Retry keeps fuel and charge already delivered."
                    : "Retry this task or exit the station.";
            Label(Rect(notice,"Elapsed time",new(.08f,.09f),new(.92f,.34f)),
                ranked ? $"Challenge   ·   {playedSeconds:0.0} s" : showcase ? $"Practice   ·   {playedSeconds:0.0} s" :
                !success ? "Retry when ready" : IslandChart.NextTask is string task ? "Next   ·   " + task : "Return to the island",
                18,Brass,TextAnchor.MiddleCenter);
            status.text = ranked ? (success ? "Attempt complete" : "Attempt ended") : success ? (showcase ? "Practice complete" : "Service recorded") : "Retry when ready";
            SetButton(contextual,null);
            if (powerSwitch) SetButton(powerSwitch,null);
            SetButton(primary, ranked ? "Standings" : success ? "Continue" : "Retry");
            Focus(primary);
        }

        void LeaveResult()
        {
            if (showcase) showcase.BackToLibrary();
            else
            {
                cover.interactable = false;
                StartCoroutine(FinishService());
            }
        }

        System.Collections.IEnumerator FinishService()
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < fadeSeconds)
            {
                cover.alpha = 1 - Mathf.SmoothStep(0,1,(Time.unscaledTime-start)/fadeSeconds);
                yield return null;
            }
            Close();
        }

        int lastHold = -1;
        string holdMessage;
        string DynamoStatus(CrankStation station)
        {
            if (finalWatch && finalWatch.CurrentPhase == FinalePhase.Escape)
                return "First light   ·   Leave the crank and return to the pier";
            if (station.Winded) return "Crank slipping   ·   Release and catch your breath";
            if (station.StaminaFraction < .2f) return "Arms tiring   ·   Ease off between strokes";
            if (!station.HealthyLight) return "Lamp below working charge   ·   Keep turning";
            if (finalWatch && finalWatch.CurrentPhase == FinalePhase.CraneIntervenes)
                return "The light is holding   ·   Listen to the courtyard";
            if (finalWatch && finalWatch.CurrentPhase == FinalePhase.DawnCountdown)
                return "Crane is drawing them away   ·   Hold until dawn";
            float held = finalWatch && finalWatch.CurrentPhase == FinalePhase.Hold ? finalWatch.HoldProgress :
                stormWatch ? stormWatch.Progress : -1;
            if (held >= 1) return "Light steady   ·   Listen for a change in the storm";
            if (held < 0) return "Lamp steady   ·   Release to listen";
            int percent = Mathf.FloorToInt(held * 100);
            if (percent != lastHold)
            {
                lastHold = percent;
                holdMessage = finalWatch && finalWatch.CurrentPhase == FinalePhase.Hold
                    ? $"Light held   {percent}%   ·   Keep the needle up until relief"
                    : $"Light held   {percent}%   ·   The crank carries down the stairs";
            }
            return holdMessage;
        }

        void RefreshResource()
        {
            string state = Session.Owner switch
            {
                CrankStation crank => $"Beacon {crank.Charge:P0}   ·   Stamina {crank.StaminaFraction:P0}",
                LanternInteract fuel => $"Can {fuel.FuelRemaining:0.0} L   ·   Tank {fuel.ReceivingLamp.CurrentFuel:0.0} / {fuel.ReceivingLamp.FuelCapacity:0} L",
                FusePanel fuse => fuse.Ready ? "Circuit live" : fuse.Cartridge == 2 ? "Cartridge seated" : fuse.HasSpare ? "Spare cartridge ready" : "Auxiliary fault",
                RecordedTransmitter tape => tape.IsPlaying ? "Transport playing" : "Transport stopped",
                _ => showcase ? "Showcase" : DeviceCatalog.Locations[(int)Session.Kind]
            };
            if (resource.text != state) resource.text = state;
        }

        void PlayCue(string id, float gain)
        {
            Vector3 location = Session.Owner ? Session.Owner.transform.position : player.transform.position;
            GameEvents.RaiseAudioCue(new(id,location,gain));
        }

        void ShowPose(IInteractable target)
        {
            if (!interactor || target == null) return;
            if (!ReferenceEquals(pose,target))
            {
                ClearPose();
                pose = target;
                GameEvents.RaiseViewmodelInteractionChanged(interactor,target,true);
            }
            clearPoseAt = Time.unscaledTime + Mathf.Max(MinimumReachSeconds, interactor.ReachDuration);
        }

        void ClearPose()
        {
            if (interactor && pose != null) GameEvents.RaiseViewmodelInteractionChanged(interactor,pose,false);
            pose = null;
            clearPoseAt = 0;
        }

        static readonly float[] SegmentStarts = { 0, 1.4f, 2.94f, 4.15f, 6.50f };

        void InspectFragment(int index)
        {
            if (Session.Owner is not RecordedTransmitter tape || !tape.ReconstructionClip) return;
            if (!fragmentSource)
            {
                fragmentSource = gameObject.AddComponent<AudioSource>();
                fragmentSource.playOnAwake = false;
                SpatialAudio.Route(fragmentSource,"Radio","World");
            }
            var clip = tape.ReconstructionClip;
            float start = SegmentStarts[index] / SegmentStarts[4] * clip.length;
            fragmentEnd = SegmentStarts[index+1] / SegmentStarts[4] * clip.length;
            if (fragmentEnd <= start) return;
            fragmentSource.Stop();
            fragmentSource.clip = clip;
            fragmentSource.time = start;
            fragmentSource.Play();
            fragmentText = $"Listening to fragment {index+1}. Match its waveform seam to the adjoining strip.";
        }

        internal void TogglePause()
        {
            if (!showcase || closing || resultPublished) return;
            if (technical) { ToggleExplanation(); return; }
            paused = !paused;
            board.AcceptInput = active && !paused;
            if (paused)
            {
                reward.StopCrank();
                if (fragmentSource) fragmentSource.Pause();
                if (reward.Status == MiniGameRewards.State.Playback) reward.StopTape(false);
                Time.timeScale = 0;
                status.text = "Paused";
            }
            else
            {
                Time.timeScale = 1;
                if (fragmentSource) fragmentSource.UnPause();
                status.text = started ? (challenge.Status ?? "Resumed") : "Ready";
            }
        }

        internal void ToggleExplanation()
        {
            if (!showcase || closing) return;
            if (technical)
            {
                var panel = technical.parent.gameObject;
                panel.SetActive(false);
                Destroy(panel);
                technical = null;
                if (resumeAfterTechnical && paused) TogglePause();
                return;
            }
            resumeAfterTechnical = !paused && !resultPublished;
            if (resumeAfterTechnical) TogglePause();
            technical = Panel(Rect(frame,"Technical explanation",new(.19f,.34f),new(.81f,.72f)));
            Label(Rect(technical,"Technical heading",new(.06f,.66f),new(.94f,.92f)),"How it works",29,Brass,title:true);
            Label(Rect(technical,"Technical details",new(.06f,.14f),new(.94f,.64f)),definition.Implementation,23,Bone);
        }

        void Publish(string outcome)
        {
            if (showcase && showcase.Ranked && challenge != null)
                CoastClient.Current?.Monitor(challenge.Score, challenge.Mistakes);
            GameEvents.RaiseMiniGameLifecycle(new MiniGameResult
            {
                sessionId = sessionId, gameId = definition.Id, mode = showcase ? "showcase" : "campaign",
                outcome = outcome, attempt = attempt, score = challenge?.Score ?? 0,
                durationSeconds = started ? Mathf.Max(0,Time.unscaledTime - attemptAt) : 0
            });
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus || closing || !opened) return;
            if (showcase) { if (!paused) TogglePause(); }
            else Close();
        }

        bool interrupted;
        void Interrupted() { interrupted = true; Close(); }

        internal void Close()
        {
            if (closing) return;
            Cleanup();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy() => Cleanup();

        void Cleanup()
        {
            if (closing || !opened) return;
            closing = true;
            GameEvents.PlayerDeath -= Interrupted;
            GameEvents.CatchRequested -= Interrupted;
            if (paused && showcase) Time.timeScale = 1;
            reward?.Interrupt();
            if (!resultPublished && (started || showcase && showcase.Ranked))
            {
                if (reward.Status == MiniGameRewards.State.Committed || reward.ChargeGenerated > .001f) Publish("reward_committed");
                if (!showcase)
                {
                    string note = interrupted ? "Interrupted" : "Cancelled";
                    if (Session.Kind == DeviceKind.Fuel && reward.Status == MiniGameRewards.State.Committed)
                        note = reward.Detail;
                    else if (reward.ChargeGenerated > .001f) note += " · Charge delivered";
                    IslandChart.Report(note, interrupted);
                }
                Publish("cancelled");
            }
            if (Session.Owner is RecordedTransmitter tape && tape) tape.ExitReconstruction();
            if (fragmentSource) fragmentSource.Stop();
            ClearPose();
            input.Dispose();
            if (equipment) equipment.EndHandling();
            if (player)
            {
                player.UnlockControls(this);
                if (torchDrawn && player.GetComponent<PlayerHealthState>() is not { IsCaught: true })
                    player.FpvHands?.RestoreAfterPickup(torchOn);
            }
            bool caught = player && player.GetComponent<PlayerHealthState>() is { IsCaught: true };
            Cursor.lockState = caught ? CursorLockMode.None : priorLock;
            Cursor.visible = caught || priorCursor;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(priorSelection);
            if (current == this) current = null;
            if (!showcase && reward.Status == MiniGameRewards.State.Committed &&
                Session.Owner is LanternInteract fuel && fuel && fuel.isActiveAndEnabled && player && !caught)
                fuel.RemindAfterTransfer();
        }
    }
}
