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
        internal static bool WatchVisible => current && current.instrument != null && !current.cutaway;
        string warning;
        bool timed;
        static readonly string[] directions = { "Ahead", "Behind you", "Left", "Right" };
        string leaveButton, releaseButton, watchCaption;
        int watchSeconds = -1;
        bool watchPaused;
        float dangerStart, nextWarningSound;
        Text closeKey;
        readonly string[] warnings = new string[4];
        void ReadCancelKey()
        {
            var back=Resources.Load<InputActionAsset>("InputSystem_Actions")?.FindAction("UI/Cancel");
            string key=Controls.Pad ? "B" : "Esc";
            if(back!=null && !Controls.Pad)
                for(int i=0;i<back.bindings.Count;i++)
                {
                    var path=back.bindings[i].effectivePath;
                    if (string.IsNullOrEmpty(path) || !path.StartsWith("<Keyboard>",StringComparison.OrdinalIgnoreCase)) continue;
                    key=back.GetBindingDisplayString(i,InputBinding.DisplayStringOptions.DontIncludeInteractions);
                    break;
                }
            leaveButton=$"[{key}] Leave";
            releaseButton=$"[{key}] Release crank";
            hideNow=$"[{key}] Release and hide";
            listenCue=$"[{key}] Release and face the stairs";
            if(closeKey && !showcase) closeKey.text=leaveButton;
            for(int i=0;i<warnings.Length;i++) warnings[i]=$"{directions[i]}   ·   [{key}] Step away";
        }
        string normalControls;
        float warningUntil;
        const string threatStatus = "Crane is within reach";
        string hideNow, listenCue;
        float stepsUntil;
        bool reserveCoasting;
        // A cue is leased by the live encounter. Charge reserve alone says nothing about Crane.
        internal static void StairApproach(Vector3 source, bool imminent)
        {
            if (!current || !current.stormWatch || !current.active || current.paused ||
                current.instrument == null || current.closing || current.showcase) return;
            if (imminent) WarnOfCrane(source);
            else current.stepsUntil = Time.time + .28f;
        }
        string previousStatus;
        bool escapeOnWarning;
        // Resolve after both AI and station updates, regardless of their script order.
        void LateUpdate()
        {
            // The watch owns both captions. Resolve after the AI so even the
            // first danger frame overrides the regular charge and rhythm cues.
            if (stormWatch && instrument != null && active && !closing && !paused &&
                !resultPublished && !technical && Session.Owner is CrankStation station)
            {
                bool danger=Time.time < warningUntil;
                bool approaching=danger || Time.time < stepsUntil;
                bool listen=NeedDip;
                bool rest=station.Winded || station.StaminaFraction < .2f;
                objective.text=watchCaption ?? "Watch the beam";
                status.text=danger ? hideNow : listen ? listenCue :
                    approaching ? "Crane approaching  ·  Hide if he climbs" :
                    stormWatch.Blocked ? BlockedCue : rest ? "Let go to rest" : "Hold to turn";
                status.color=danger ? Color.Lerp(Brass,new Color(1f,.52f,.32f),
                    Mathf.SmoothStep(0,1,(Time.time-dangerStart)/.18f)) : approaching ? Brass : Bone;
                if(danger)controls.text=warning;
                else if(approaching)controls.text="Hold to turn  ·  Let go to be quiet";
                else if(normalControls!=null)controls.text=normalControls;
                if(!danger)normalControls=null;
                return;
            }
            if (normalControls == null || closing || !controls || !status) return;
            bool expired = Time.time >= warningUntil || paused || resultPublished || technical;
            if (controls.text != warning) normalControls = controls.text;
            if (expired)
            {
                if (stormWatch && instrument != null) status.color = Brass;
                if (controls.text == warning) controls.text = normalControls;
                normalControls = null;
                if (status.text == threatStatus || status.text == hideNow)
                    status.text = instrument!=null && Session.Owner is CrankStation live ? DynamoStatus(live) : previousStatus;
                if (escapeOnWarning && active && !resultPublished && primary)
                    SetButton(primary,leaveButton);
                escapeOnWarning = false;
                previousStatus = null;
                return;
            }
            controls.text = warning;
            if (!escapeOnWarning && active && instrument != null && !stormWatch && primary)
            {
                escapeOnWarning=true;
                SetButton(primary,"Leave");
            }
            // Keep charge, stamina, accessibility buttons and timing marks available.
            string caption = stormWatch && instrument != null ? hideNow : threatStatus;
            if (stormWatch && instrument != null)
                status.color = Color.Lerp(Brass, new Color(1f,.52f,.32f), Mathf.SmoothStep(0,1,(Time.time-dangerStart)/.25f));
            if (status.text != caption) previousStatus = status.text;
            status.text = caption;
        }
        internal static bool WarnOfCrane(Vector3 source)
        {
            if (!current || current.showcase || current.resultPublished || current.closing || !current.controls) return false;
            if (!current.player) return false;
            bool crank = current.stormWatch && current.instrument != null;
            bool onset = Time.time >= current.warningUntil;
            current.warningUntil = Time.time + (crank ? .85f : .24f);
            if (crank && onset)
            {
                current.dangerStart = Time.time;
                if (Time.time >= current.nextWarningSound && SpatialAudio.Instance && SpatialAudio.Instance.HasClip("crane.drag"))
                {
                    current.nextWarningSound = Time.time + 6f;
                    GameEvents.RaiseAudioCue(new("crane.drag",source,.43f));
                }
            }
            var axis=current.player.transform.InverseTransformDirection(source-current.player.transform.position);
            int i=Mathf.Abs(axis.x)>Mathf.Abs(axis.z) ? (axis.x<0?2:3) : (axis.z<0?1:0);
            if(current.normalControls == null) current.normalControls = current.controls.text;
            current.warning=current.stormWatch && current.instrument != null
                ? directions[i] : current.warnings[i];
            current.controls.text=current.warning;
            return true;
        }
        internal static bool CoversHands => current && (current.cutaway || current.instrument==null && current.cover && current.cover.alpha > .8f);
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
        Text status, controls, resource, objective;
        StoryDirector stormStory;
        bool NeedDip => stormStory && stormWatch && !stormWatch.DarknessPassed && stormStory.HasCompleted("A3-B03");
        Button primary, contextual, powerSwitch;
        MiniGameHold assist;
        WatchInstrument instrument;
        bool reportedAssist;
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
        string fragmentText;

        // Allocate the inert cabinet during chapter loading. No controls, event
        // subscriptions, attempt, reward or session clock until the player uses it.
        internal static MiniGameScreen PrepareDynamo(CrankStation station)
        {
            var game = MiniGameDefinition.For(DeviceKind.Dynamo);
            var host = new GameObject(game.Title);
            host.SetActive(false);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, station.gameObject.scene);
            var view = host.AddComponent<MiniGameScreen>();
            view.definition = game;
            view.Session = new DeviceSession(DeviceKind.Dynamo, station);
            view.Build();
            view.canvas.gameObject.SetActive(false);
            return view;
        }

        internal static bool TryOpen(DeviceSession session, Interactor source, FirstPersonController player,
            IInteractable focus, InputAction interact)
        {
            var game = MiniGameDefinition.For(session.Kind);
            if (game == null || current || !session.Owner || !session.Owner.isActiveAndEnabled) return false;
            if (session.Owner is CrankStation { CanUse: false } or Generator { IsDead: false } or
                LanternInteract { CanTransferFuel: false }) return false;
            if (session.Owner is FusePanel { Ready: true } or FuelStorageLock { Unlocked: true } or
                Generator { RestartAttempted: true } or RadioSignalTracker { SignalLocated: true }) return false;
            if (session.Owner is RecordedTransmitter { CanReconstruct: false }) return false;
            var view = session.Owner is CrankStation station ? station.TakePreparedPanel() : null;
            if (!view) view = new GameObject(game.Title).AddComponent<MiniGameScreen>();
            else view.gameObject.SetActive(true);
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

        static int campaignClosedFrame = -1;

        internal static bool CancelCampaign(bool interrupted = false)
        {
            // A strike may release the device before PauseMenu reads the same Escape.
            if (!current) return !interrupted && campaignClosedFrame == Time.frameCount;
            if (current.showcase) return false;
            if (interrupted) current.Interrupted(); else current.Close();
            return true;
        }

        void Open(DeviceSession session, MiniGameDefinition game, IInteractable focus)
        {
            current = this;
            ReadCancelKey();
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
            if (!showcase && session.Kind == DeviceKind.Dynamo)
                GameEvents.StoryBeatTriggered += WatchEnded;
            if (!showcase && focus is PhysicalControl { Index: 5 } && session.Owner is FuelStorageLock storage)
            {
                storage.ReadTag();
            }
            GameEvents.CatchRequested += Interrupted;
            if (session.Owner is RecordedTransmitter tape) tape.BeginReconstruction();
            if (player && session.Owner is FusePanel { IsOpen: false }) session.Operate(0);
            ShowPose(focus);
            revealAt = Time.unscaledTime + (interactor ? Mathf.Max(MinimumReachSeconds, interactor.ReachDuration) : 0);
            if (!showcase) BuildPanel();
        }

        void BuildPanel()
        {
            if (!canvas) Build();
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
            // Reserve a fixed caption strip for the entire session. Moving the
            // case on dialogue edges can lose a wheel click between down and up.
            if (!showcase)
            {
                var housing=(RectTransform)frame.parent;
                housing.anchoredPosition=new(0,59);
                housing.localScale=Vector3.one*.895f;
            }
            int number = Array.IndexOf(MiniGameDefinition.All,definition)+1;
            Label(Rect(frame,"Station number",new(.037f,.914f),new(.09f,.985f)),number.ToString("00"),26,Brass,title:true);
            Plate(Rect(frame,"Separator",new(.082f,.927f),new(.082f,.974f),default,new(2,0)),Brass);
            Label(Rect(frame, "Challenge title",new(.099f,.908f),new(.61f,.985f)),showcase && showcase.Ranked && CoastClient.Current.State.game=="beacon-survival"?"Beacon Survival":definition.Title,30,Bone,title:true);
            if (!showcase && Session.Kind == DeviceKind.Dynamo)
            {
                // The finale scene inherits the storm controller from the tower.
                if (Session.Owner.gameObject.scene.name == "Act5")
                    finalWatch = FindAnyObjectByType<FinaleDirector>();
                else if (Session.Owner.gameObject.scene.name == "Act3")
                {
                    stormWatch = FindAnyObjectByType<StormEndCondition>();
                    if (stormWatch) stormStory = FindAnyObjectByType<StoryDirector>();
                }
            }
            Label(Rect(frame,"Station plate",new(.602f,.927f),new(.84f,.98f)),
                showcase && showcase.Ranked ? "ONLINE CHALLENGE" : showcase ? "HARROW ROCK   /   PRACTICE" : stormStory ? "LANTERN ROOM   /   MANUAL POWER" : definition.Summary,14,Brass,TextAnchor.MiddleRight);
            resource = Label(Rect(frame, "Device state",new(.66f,.859f),new(.968f,.919f)), "", 18,Brass,TextAnchor.MiddleRight);
            objective = Label(Rect(frame, "Objective",new(.035f,.858f),new(.64f,.918f)),showcase && showcase.Ranked ? RaceObjective(CoastClient.Current.State) : definition.Objective,20,Bone);
            objective.resizeTextForBestFit = true;
            objective.resizeTextMinSize = 16;
            objective.resizeTextMaxSize = 21;
            var closeChallenge=Action(Rect(frame,"Close challenge",new(.86f,.929f),new(.969f,.983f)),showcase && showcase.Ranked ? "Leave" : showcase ? "Showcase" : leaveButton ?? "Leave",
                () => { if (showcase) showcase.BackToLibrary(); else Close(); },16);
            closeKey=closeChallenge.GetComponentInChildren<Text>(true);
            var visual = Rect(frame, "Gameplay board", new(.035f,.217f), new(.965f,.851f));
            board = visual.gameObject.AddComponent<ArcadeBoard>();
            var ratio = visual.gameObject.AddComponent<AspectRatioFitter>();
            ratio.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            ratio.aspectRatio = ArcadeBoard.Size.x / ArcadeBoard.Size.y;
            // The holder keeps aspect fitting inside the instrument area at each output size.
            var holder = Rect(frame,"Board aperture",new(.035f,.219f),new(.965f,.85f));
            visual.SetParent(holder,false);
            visual.SetAsLastSibling();
            var glass = Rect(visual,"Worn glass",Vector2.zero,Vector2.one).gameObject.AddComponent<RawImage>();
            glass.texture = Resources.Load<Texture2D>("Interface/InstrumentGlass");
            glass.raycastTarget = false;
            glass.enabled = glass.texture;
            Plate(Rect(frame,"Readout",new(.035f,.157f),new(.965f,.208f)),new Color32(7,16,20,210));
            Plate(Rect(frame,"Readout index",new(.035f,.157f),new(.035f,.208f),default,new(4,0)),Brass);
            status = Label(Rect(frame,"Live feedback",new(.05f,.156f),new(.96f,.211f)), "", 17,Brass);
            status.resizeTextForBestFit = true;
            status.resizeTextMinSize = 13;
            status.resizeTextMaxSize = 19;
            controls = Label(Rect(frame,"Challenge controls",new(.036f,.093f),new(.966f,.155f)), "", 16,Bone);
            controls.supportRichText = true;
            controls.resizeTextForBestFit = true;
            controls.resizeTextMinSize = 13;
            controls.resizeTextMaxSize = 18;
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

        string StationBrief() => Session.Kind switch
        {
            DeviceKind.Fuse => "Restore the starter circuit. Fuel and manual ignition come next.",
            DeviceKind.Fuel => "Connect the can to the lamp tank. After transfer, ignite the burner at the lamp.",
            DeviceKind.Generator => "Test the starter gears. If the engine fails, the hand crank is beside the lamp upstairs.",
            DeviceKind.Dynamo when stormStory => "Three turns will carry the light through the storm. They can hear you turning.",
            DeviceKind.Dynamo => "Keep the beam lit until first light. Rest between strokes to recover stamina.",
            DeviceKind.Radio => "Trace the signal to its source. Follow the receiver reading after the sweep.",
            DeviceKind.Tape => "Rebuild the original message. Play it through and press Stop to log the evidence.",
            _ => "Select Start when ready. The world stays active."
        };

        void Prepare()
        {
            ClearNotice();
            reward?.Interrupt();
            if (fragmentSource) fragmentSource.Stop();
            if (attempt > 0) ClearPose();
            attempt++;
            timed = active = paused = started = resultPublished = false;
            valveReady = false;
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
            // A race is run on the board the server drew for the room. Everything else is new each time.
            bool race = showcase && showcase.Ranked;
            challenge = definition.Create(!race && Session.Owner is CrankStation crank ? crank.Cadence : .85f,
                race ? CoastClient.Current.State.seed : UnityEngine.Random.Range(1, int.MaxValue));
            if (!bench) bench = gameObject.AddComponent<Workbench>();
            bench.Hush();
            bench.Attach(Session.Owner, player, board, !race && !stormWatch && !finalWatch);
            challenge.Bench = bench;
            if (!showcase)
            {
                if (challenge is SignalEscape receiver) receiver.ReceiverDial = (RadioSignalTracker)Session.Owner;
                if (challenge is MechanicalLabyrinth pad) pad.Cabinet = (FuelStorageLock)Session.Owner;
                objective.text = Session.Kind switch
                {
                    DeviceKind.Padlock => "Set the wheels, test the code and lift the shackle.",
                    DeviceKind.Radio => "Find her voice under the static. Something else is on the band.",
                    DeviceKind.Fuse when Session.Owner is FusePanel fuse => FuseTask(fuse),
                    DeviceKind.Generator => "Link the shafts to test the stalled engine. Any train that turns the output will do.",
                    DeviceKind.Fuel => "Seal the hose, pressure test it and open the valve.",
                    DeviceKind.Tape => "Archive reel   ·   Repair the tape before playback.",
                    _ => definition.Objective
                };
            }
            previousContact = challenge.Contact;
            if (challenge is LostMemories memories) memories.Inspect = InspectFragment;
            board.gameObject.SetActive(true);
            board.Game = challenge;
            board.AcceptInput = false;
            board.SetVerticesDirty();
            controls.text = Session.Kind switch
            {
                DeviceKind.Fuse => "Move along the copper. Sparks burn along your trail and hunt you. A red ring shows where one steps next.",
                DeviceKind.Fuel => "Drag a pipe or use Move + Enter   ·   [R] Rotate   ·   [X] Remove   ·   [Space] Test flow",
                DeviceKind.Generator => "Drag a gear to a bearing or use Move + Enter   ·   [X] Remove   ·   [Space] Engage drive",
                DeviceKind.Dynamo when stormStory => $"Hold [{input.InteractLabel}] to turn   ·   Let go to rest   ·   Or match the arrows at the gold line",
                DeviceKind.Dynamo => $"Match the arrow at the gold line   ·   Hold [{input.InteractLabel}] or Assist to crank continuously",
                DeviceKind.Radio when !showcase => "Hold left or right to turn the dial, tap for a fine move, or drag the needle   ·   Short bursts are speech",
                DeviceKind.Padlock when !showcase => "Turn each wheel and test the combination   ·   Then hold up, drag up, or keep selecting Pull shackle",
                DeviceKind.Radio => "Hold left or right to turn the dial, tap for a fine move, or drag the needle   ·   Short bursts are speech, slow swells are not",
                DeviceKind.Padlock => "Drag the dial or hold left or right   ·   The ball coasts, so turn early   ·   Red wells swallow it",
                DeviceKind.Tape => "Drag strips up or use Move + Enter   ·   [R] Turn round   ·   [I] Listen   ·   [Space] Join strips",
                _ => definition.Controls
            };
            if (Controls.Pad)
                controls.text = controls.text.Replace("Enter","[A]").Replace("[X]","[LB]").Replace("[R]","[X]").Replace("[Space]","[RB]").Replace("[I]","[R3]");
            controls.text = controls.text.Replace("[","<color=#F3C981>[").Replace("]","]</color>");
            SetButton(primary,Session.Owner is FusePanel panel ? CartridgeAction(panel) : "Start");
            ContextLabel();
            status.text = Session.Owner is FuelStorageLock storage ? (storage.TagRead ? "Set the wheels, then test the shackle." : storage.TagText) :
                Session.Owner is FusePanel { Cartridge: 2 } ? "Cartridge seated. Select Test circuit to start." :
                showcase && showcase.Ranked ? "One attempt   ·   Server clock running" : showcase ? "Practice   ·   No campaign supplies used" : StationBrief();
            RefreshResource();
            if (canvas.gameObject.activeSelf) Focus(primary);
        }

        static string FuseTask(FusePanel panel) => panel.Cartridge switch
        {
            0 when !panel.HasSpare => "Collect the spare from the lid and remove burnt C.",
            0 => "Remove the burnt cartridge from slot C.",
            1 when !panel.HasSpare => "Collect the spare from the open lid.",
            1 => "Fit the spare into the empty slot C.",
            _ => "Connect all three contacts, then reach the square on the right."
        };

        string CartridgeAction(FusePanel panel) => panel.Cartridge < 2 && !panel.HasSpare ? "Take spare fuse" :
            showcase ? "Start" : panel.Cartridge switch { 0 => "Remove burnt C", 1 => "Fit spare C", _ => "Test circuit" };

        // The test only starts with a spare in hand, so until then the button reaches for it.
        bool TakeSpare()
        {
            if (started || Session.Owner is not FusePanel { HasSpare: false, Cartridge: < 2 } fuse || !fuse.CanOperate(8)) return false;
            ShowPose(Session.PoseFor(8));
            Session.Operate(8);
            if (!showcase) objective.text = FuseTask(fuse);
            status.text = fuse.HasSpare ? "Replacement fuse in hand." : "The replacement fuse is unavailable.";
            SetButton(primary, CartridgeAction(fuse));
            ContextLabel();
            return true;
        }

        bool valveReady;
        void Primary()
        {
            if (closing || paused || technical || reward.Status == MiniGameRewards.State.Repairing) return;
            if (TakeSpare()) return;
            if (!started && !showcase && Session.Owner is FusePanel { Cartridge: < 2 } panel)
            {
                if (panel.Cartridge == 1 && !panel.HasSpare) { status.text = "Collect the spare from the open lid."; return; }
                ShowPose(Session.PoseFor(3));
                Session.Operate(3);
                objective.text = FuseTask(panel);
                status.text = panel.Cartridge == 2 ? "Cartridge seated. Select Test circuit to start." : panel.RepairProgress.Caption;
                SetButton(primary, CartridgeAction(panel));
                ContextLabel();
                return;
            }
            if (!started) { StartChallenge(); return; }
            if (valveReady)
            {
                valveReady = false;
                reward.Authorize();
                return;
            }
            if (reward.Status == MiniGameRewards.State.Committed) { LeaveResult(); return; }
            if (Session.Phase == DevicePhase.Failure) { if(showcase && showcase.Ranked) showcase.BackToLibrary(); else Prepare(); return; }
            if (reward.Status == MiniGameRewards.State.Pouring) { reward.StopPour(); return; }
            if (reward.Status == MiniGameRewards.State.Playback) { reward.StopTape(true); return; }
            if (challenge is PowerRush) { if(!showcase || !showcase.Ranked) reward.FinishPower(); return; }
            challenge.Act(ChallengeAction.Test);
            Focus(null);
        }

        void BeginAttempt()
        {
            if(timed)return;
            timed=true;
            attemptAt=Time.unscaledTime;
            Publish("started");
        }

        void StartChallenge()
        {
            if (Session.Owner is FuelStorageLock { MatchesCombination: false })
            {
                status.text = "Align the wheels with the keeper’s service tag first.";
                return;
            }
            if (!showcase && Session.Owner is FusePanel { Cartridge: < 2 }) return;
            if (Session.Owner is FusePanel { HasSpare: false, Cartridge: < 2 })
            {
                status.text = "Collect the spare cartridge from the opened cover first.";
                return;
            }
            if ((stormStory || finalWatch) && challenge is PowerRush)
            {
                instrument=new WatchInstrument(canvas,frame,backdrop,board,objective,resource,status,controls,commandArea);
                leaveButton = releaseButton;
            }
            started = active = true;
            Session.Phase = DevicePhase.Playing;
            if(instrument!=null) ShowPose(Session.Owner as CrankStation);
            reserveCoasting = false;
            nextRefresh=0;
            BeginAttempt();
            fragmentText = null;
            status.text = challenge.Status ?? definition.Summary;
            board.AcceptInput = true;
            SetButton(primary, challenge is PowerRush ? (showcase && showcase.Ranked ? null : stormStory || finalWatch ? leaveButton : "Finish") : challenge.PrimaryAction);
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
            if (active && challenge is LostMemories) challenge.Act(ChallengeAction.Inspect);
            Focus(null);
        }

        void ContextLabel()
        {
            string label = null;
            if (active && challenge is PowerRush) label = instrument!=null ? $"Hold [{input.InteractLabel}] · Turn" : "Hold Assist";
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
            if (storage.TagRead || showcase)
                Label(Rect(notice,"Combination prompt",new(.05f,.76f),new(.95f,.95f)),
                    showcase ? $"Service tag {storage.Tag}   ·   Set the wheels left to right" : "Service tag read   ·   Enter left to right",23,Bone,TextAnchor.MiddleCenter);
            else
                Action(Rect(notice,"Read service tag",new(.18f,.76f),new(.82f,.95f)), "Inspect attached service tag", () =>
                {
                    if(!showcase) BeginAttempt();
                    ShowPose(Session.PoseFor(5));
                    storage.ReadTag();
                    status.text = "Match the wheels from left to right. Then test the shackle.";
                    BuildWheels();
                },19);
            for (int i=0;i<4;i++)
            {
                int wheel = i;
                float left = .10f + i*.205f;
                Button toggle = null;
                toggle = Action(Rect(notice,$"Reserve wheel {i+1}",new(left,.32f),new(left+.18f,.70f)),storage.Digit(i).ToString(), () =>
                {
                    ShowPose(Session.PoseFor(wheel));
                    if(!showcase) BeginAttempt();
                    Session.Operate(wheel);
                    SetButton(toggle,storage.Digit(wheel).ToString());
                },34);
            }
            Action(Rect(notice,"Authorize labyrinth",new(.33f,.085f),new(.67f,.25f)), "Test combination", () =>
            {
                if(!showcase) BeginAttempt();
                if (!storage.MatchesCombination)
                {
                    Session.Operate(4);
                    status.text = storage.TagRead ? "Shackle held. Check the wheels from left to right." : "Shackle held. Inspect the service tag.";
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

        Workbench bench;
        bool cutaway;
        internal static void SetWatchView(bool suspend)
        {
            var screen=current;
            if (!screen || !screen.cover || !screen.finalWatch || screen.showcase ||
                screen.Session.Kind!=DeviceKind.Dynamo || screen.cutaway==suspend || screen.closing) return;
            screen.cutaway=suspend;
            screen.cover.interactable=screen.cover.blocksRaycasts=!suspend;
            screen.cover.alpha=0;
            if (!suspend) { screen.shownAt=Time.unscaledTime; screen.nextRefresh=0; }
        }

        static readonly Unity.Profiling.ProfilerMarker DeviceTick=new("Keeper.DeviceTick");
        static readonly Unity.Profiling.ProfilerMarker DeviceClose=new("Keeper.DeviceClose");
        void Update()
        {
            using var tick=DeviceTick.Auto();
            if (closing || !opened) return;
            if (notice && resultPublished && notice.parent.localScale.x < 1f)
                notice.parent.localScale = Vector3.one * Mathf.SmoothStep(.965f,1f,(Time.unscaledTime-resultTime)/resultEase);
            if(showcase && showcase.Ranked && !resultPublished){
                var client=CoastClient.Current;
                if(!client || client.State==null || !client.Signed || client.ServerNow>=client.State.deadline){
                    showcase.BackToLibrary();return;
                }
            }
            if (!Session.Owner || !Session.Owner.isActiveAndEnabled || player && Time.timeScale <= 0 ||
                !showcase && Session.Owner is CrankStation { CanUse: false })
            { Interrupted(); return; }
            // Keep station instantiation and canvas layout on separate frames.
            if (!canvas) { BuildPanel(); return; }
            if (!showcase && finalWatch && Session.Kind==DeviceKind.Dynamo)
            {
                bool suspend=CourtyardIntervention.Showing;
                SetWatchView(suspend);
                if (suspend) return;
            }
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
            if (instrument==null && clearPoseAt > 0 && Time.unscaledTime >= clearPoseAt && reward.Status != MiniGameRewards.State.Pouring &&
                !(assist && assist.Held) && !(active && challenge is PowerRush && input.HoldingInteract)) ClearPose();
            input.Read();
            if (!paused && active) RunChallenge();
            if (Keyboard.current?.tabKey.wasPressedThisFrame == true) CycleControl(Keyboard.current.shiftKey.isPressed);
            // With nothing chosen the stick belongs to the board. The cross walks the buttons round it.
            if (Gamepad.current is { } pad && EventSystem.current && !EventSystem.current.currentSelectedGameObject)
                if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) CycleControl(false);
                else if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) CycleControl(true);
            if (fragmentSource && fragmentSource.isPlaying && challenge is LostMemories reel) reel.Playing = Heard(fragmentSource.time);
            else if (challenge is LostMemories idle) idle.Playing = -1;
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
                        reward.CanFinishTape ? "Recording played. Press Stop to confirm the evidence." :
                        // The subtitle already carries the words. Twice on one screen read as a mistake.
                        GameSettingsManager.ActiveAudioOptions.subtitlesEnabled ? "The whole line is playing." : tape.ReconstructionText;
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
        string BlockedCue => stormWatch.Trouble && stormWatch.Trouble.Trouble == 2 ? "Light the landing lamp first" : "Bar the balcony door first";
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
                if (stormStory && stormWatch) power.WatchProgress = stormWatch.Progress;
                power.Healthy = Session.Owner is CrankStation source && source.HealthyLight;
                power.Assisted = input.HoldingInteract || assist && assist.Held;
                if (!showcase && power.Assisted && !reportedAssist)
                {
                    reportedAssist=true;
                    FindAnyObjectByType<RunTracker>()?.RecordAssist();
                }
                power.Update(dt, input.Direction, input.Step);
                // Keep an assisted hold latched, but stop driving a full flywheel.
                // Hysteresis allows real decay and prevents per-frame stop/start noise.
                if (!showcase && finalWatch && Session.Owner is CrankStation station)
                    reserveCoasting = power.Assisted && (reserveCoasting ? station.Charge >= .91f : station.ReachedCapacity);
                reward.RunCrank(power, power.Assisted && !reserveCoasting);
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
                string message;
                if (instrument!=null && Session.Owner is CrankStation live)
                    message = NeedDip ? (stormWatch.Counting ? "Let go, the wheel runs on" : "Step away and face the stairs") :
                        stormWatch && !stormWatch.DarknessPassed ? "Turn once, then let go" : DynamoStatus(live);
                else if (NeedDip)
                    message = listenCue;
                else if (!showcase && challenge is PowerRush turn && Session.Owner is CrankStation station)
                {
                    if (finalWatch && (finalWatch.Breaching || station.Winded)) message = DynamoStatus(station);
                    else if (turn.Assisted) message = "Assist held   ·   " + DynamoStatus(station);
                    else if (turn.ManualAttempts == 0) message = turn.UsedAssist
                        ? "Assist released   ·   " + DynamoStatus(station)
                        : "Stored charge   ·   Match an arrow or hold Assist to turn";
                    else message = turn.Status + "   ·   " + DynamoStatus(station);
                }
                else message=fragmentSource && fragmentSource.isPlaying ? fragmentText : challenge.Status;
                if (!(stormWatch && instrument!=null) && normalControls == null && !string.IsNullOrEmpty(message) && status.text != message) status.text = message;
            }
            if (challenge.Contact != previousContact)
            {
                previousContact = challenge.Contact;
                string contact = Session.Kind switch
                {
                    DeviceKind.Fuse => "device.fuse.switch",
                    DeviceKind.Fuel => (previousContact&1)==0 ? "device.ratchet" : "device.dial",
                    DeviceKind.Padlock => "device.lock.wheel",
                    DeviceKind.Tape => "device.tape.button",
                    DeviceKind.Generator => "device.ratchet",
                    DeviceKind.Radio => "device.dial",
                    _ => null
                };
                if (contact != null) PlayCue(contact, Session.Kind==DeviceKind.Fuel ? handlingGain*.65f : handlingGain);
            }
            if (challenge.Outcome == ChallengeOutcome.Failed && reward.Status == MiniGameRewards.State.Running)
                ShowResult(false, challenge.Status);
            else if (challenge.Outcome == ChallengeOutcome.Won)
            {
                active = board.AcceptInput = false;
                if (fragmentSource) fragmentSource.Stop();
                if (!showcase && Session.Kind == DeviceKind.Fuel)
                {
                    valveReady = true;
                    SetButton(primary,"Open valve");
                    status.text = "Hose sealed. Open the valve to transfer fuel. Stop to conserve the rest.";
                    Focus(primary);
                    return;
                }
                reward.Authorize();
                if (reward.Status == MiniGameRewards.State.Repairing)
                {
                    nextRepair = Time.time + repairStepSeconds;
                    SetButton(primary,null);
                    objective.text = "Circuit tested. The contacts are closing.";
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
                    // Prepare() reactivates the board on every new attempt.
                    if (board.gameObject.activeSelf)
                    {
                        board.AcceptInput = false;
                        board.gameObject.SetActive(false);
                        frame.GetComponent<Image>().color = new(.041f,.061f,.071f,.34f);
                        frame.parent.GetComponent<Image>().color = new(.18f,.14f,.09f,.25f);
                        backdrop.color = new(0,0,0,.23f);
                        status.text = "Fuel route open. Fuel is pouring into the beacon tank.";
                        SetButton(primary,"Stop pour");
                    }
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

        [SerializeField, Range(.05f,.4f)] float resultEase = .18f;
        float resultTime;

        void ShowResult(bool success, string text)
        {
            if (resultPublished) return;
            if(instrument!=null) ClearPose();
            instrument?.Restore();
            instrument=null;
            active = board.AcceptInput = false;
            bench.Hush();
            resultPublished = true;
            reward.StopCrank();
            Session.Phase = success ? DevicePhase.Success : DevicePhase.Failure;
            Publish(success ? "completed" : "failed");
            if (success) Publish("reward_committed");
            if (!success && Session.Kind is DeviceKind.Padlock or DeviceKind.Fuse)
                PlayCue(Session.Kind == DeviceKind.Padlock ? "device.lock.denied" : "device.fuse.fault", handlingGain);
            frame.GetComponent<Image>().color = Midnight;
            frame.parent.GetComponent<Image>().color = Color.Lerp(Midnight,Brass,.35f);
            backdrop.color = new(0,0,0,.63f);
            ClearNotice();
            notice = Panel(Rect(frame,"Challenge result",new(.235f,.326f),new(.765f,.744f)));
            string heading = showcase && showcase.Ranked && CoastClient.Current.State?.game == "beacon-survival"
                ? "Beacon Survival" : definition.Title;
            notice.parent.localScale = Vector3.one * .965f;
            resultTime = Time.unscaledTime;
            Label(Rect(notice,"Result heading",new(.025f,.66f),new(.975f,.91f)),
                heading + (success ? !showcase && challenge is PowerRush ? "   /   Turn finished" : "   /   Complete" : "   /   Failed"),22,success ? Success : Error,TextAnchor.MiddleCenter,true);
            var detail = Label(Rect(notice,"Device reward",new(.08f,.36f),new(.92f,.67f)),text,24,Bone,TextAnchor.MiddleCenter);
            detail.resizeTextForBestFit = true;
            detail.resizeTextMinSize = 15;
            detail.resizeTextMaxSize = 22;
            bool ranked = showcase && showcase.Ranked;
            controls.text = ranked ? "Return to the room for server standings." : success ? (showcase ? "Continue returns to the station list." : "Continue to return to the island.") :
                definition.Recovery;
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

        string DynamoStatus(CrankStation station)
        {
            if (finalWatch && finalWatch.Breaching) return "Crank now · "+finalWatch.BreachWarning;
            if (finalWatch && finalWatch.CurrentPhase==FinalePhase.Escape) return "Leave for the pier";
            if (stormWatch && stormWatch.Blocked) return BlockedCue;
            if (reserveCoasting) return "Resting, the wheel runs on";
            if (station.Winded || station.StaminaFraction < .2f) return "Let go to rest";
            if (stormWatch || !station.HealthyLight) return "Hold to turn";
            if (finalWatch && finalWatch.CurrentPhase==FinalePhase.CraneIntervenes) return "Crane is drawing them away";
            if (station.Charge >= .88f) return "Let go, the wheel runs on";
            if (finalWatch) return station.PulseCue;
            return "Keep the rhythm";
        }

        void RefreshResource()
        {
            if (stormStory && stormWatch)
            {
                int seconds = stormWatch.TurnsDone * 100 + stormWatch.Percent;
                bool stopped = stormWatch.Blocked;
                if (watchSeconds != seconds || watchPaused != stopped)
                {
                    watchSeconds = seconds;
                    watchPaused = stopped;
                    watchCaption = stopped ? $"{stormWatch.TurnLabel}  ·  Interrupted" : $"{stormWatch.TurnLabel}  ·  {stormWatch.Percent}%";
                }
                if(instrument==null) objective.text=watchCaption;
            }
            if (!showcase && Session.Kind == DeviceKind.Dynamo && finalWatch)
                objective.text = finalWatch.CurrentPhase switch
                {
                    FinalePhase.Hold => finalWatch.HoldTime + (finalWatch.HoldingLight ? "" : "   ·   Paused"),
                    FinalePhase.CraneIntervenes => "Beacon on reserve",
                    FinalePhase.DawnCountdown => finalWatch.SunriseTime + (finalWatch.HoldingLight ? "" : "   ·   Paused"),
                    FinalePhase.Escape => "First light",
                    _ => "Emergency dynamo"
                };
            if (instrument!=null && Session.Owner is CrankStation live && challenge is PowerRush meter)
            {
                resource.alignment=TextAnchor.MiddleLeft;
                instrument.Refresh(live,stormWatch ? stormWatch.MinimumCharge : live.MinimumCharge,resource);
                bool rest=NeedDip || live.Winded || live.StaminaFraction<.2f || !stormWatch && live.Charge>=.88f;
                string timing = Time.time < stepsUntil ? "Hold to turn  ·  Let go to be quiet" :
                    rest ? "Timing line" : meter.TimingCue;
                if (normalControls == null) controls.text = timing;
                else normalControls = timing;
                return;
            }
            resource.alignment=TextAnchor.MiddleRight;
            if (!showcase && active && challenge is PowerRush turn && !NeedDip)
                controls.text = $"{turn.Source}   ·   Arrows on the line   ·   Hold [{input.InteractLabel}] to assist   ·   {leaveButton}";
            string state = Session.Owner switch
            {
                CrankStation crank when stormStory => $"Charge {Mathf.FloorToInt(crank.Charge*100)}%   ·   Stamina {crank.StaminaFraction:P0}",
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

        // Cut in the silences between words, as fractions of the take.
        static readonly float[] SegmentStarts = { 0, .0854f, .2165f, .4056f, .6374f, .8463f, 1 };
        AudioClip splice;
        float[] take;
        int[] heard;

        // Splices the chosen strips into one take. A strip sent as its complement lies backward and plays backward.
        void InspectFragment(int[] strips)
        {
            if (Session.Owner is not RecordedTransmitter tape || !tape.ReconstructionClip) return;
            var source = Resources.Load<AudioClip>("Audio/A1_MARTA_001");
            if (!source) return;
            if (!fragmentSource)
            {
                fragmentSource = gameObject.AddComponent<AudioSource>();
                fragmentSource.playOnAwake = false;
                SpatialAudio.Route(fragmentSource,"Radio","World");
                fragmentSource.spatialBlend = 0;
            }
            int channels = source.channels, total = 0;
            if (take == null)
            {
                take = new float[source.samples * channels];
                if (!source.GetData(take, 0)) { take = null; return; }
            }
            foreach (int strip in strips) { int i = strip < 0 ? ~strip : strip; total += Cut(i + 1) - Cut(i); }
            var joined = new float[total * channels];
            int at = 0;
            foreach (int strip in strips)
            {
                int i = strip < 0 ? ~strip : strip, from = Cut(i), length = Cut(i + 1) - from;
                for (int n = 0; n < length; n++, at++)
                    for (int c = 0; c < channels; c++)
                        joined[at * channels + c] = take[(from + (strip < 0 ? length - 1 - n : n)) * channels + c];
            }
            fragmentSource.Stop();
            if (splice) Destroy(splice);
            splice = AudioClip.Create("Spliced strips", total, channels, source.frequency, false);
            splice.SetData(joined, 0);
            fragmentSource.clip = splice;
            fragmentSource.time = 0;
            fragmentSource.Play();
            heard = strips;
            fragmentText = strips.Length > 1 ? "Playing across the joins. Does she say it in one breath?" : "Playing one strip.";

            int Cut(int i) => Mathf.RoundToInt(SegmentStarts[i] * source.samples);
        }

        int Heard(float seconds)
        {
            if (heard == null || !splice) return -1;
            var source = Resources.Load<AudioClip>("Audio/A1_MARTA_001");
            foreach (int strip in heard)
            {
                int i = strip < 0 ? ~strip : strip;
                seconds -= (SegmentStarts[i + 1] - SegmentStarts[i]) * source.length;
                if (seconds < 0) return i;
            }
            return -1;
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
                bench.Hush();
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
                durationSeconds = timed ? Mathf.Max(0,Time.unscaledTime - attemptAt) : 0
            });
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus || closing || !opened) return;
            if (showcase) { if (!paused) TogglePause(); }
            else Interrupted();
        }

        string watchEnd;
        void WatchEnded(StoryBeatTriggeredEvent beat)
        {
            if (beat.Id is not ("A3-B09" or "A5-B04")) return;
            using var closingWatch=DeviceClose.Auto();
            watchEnd = beat.Id == "A5-B04" ? "Dawn · return to the pier" : "Storm passed · light secured";
            Close();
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
            if (cutaway) CourtyardIntervention.EndView();
            GameEvents.PlayerDeath -= Interrupted;
            GameEvents.StoryBeatTriggered -= WatchEnded;
            GameEvents.CatchRequested -= Interrupted;
            if (paused && showcase) Time.timeScale = 1;
            reward?.Interrupt();
            if (!resultPublished && (timed || showcase && showcase.Ranked))
            {
                bool committed = reward.Status == MiniGameRewards.State.Committed;
                if (committed)
                {
                    Publish("completed");
                    Publish("reward_committed");
                }
                else
                {
                    bool partial = reward.ChargeGenerated > .001f || reward.Delivered > 0;
                    Publish(showcase ? "cancelled" : interrupted ? "interrupted" :
                        watchEnd != null ? "watch_closed" : partial ? "partial" : "cancelled");
                }
                if (!showcase)
                {
                    string note = interrupted ? "Interrupted" : "Cancelled";
                    if (committed) note = reward.Detail;
                    else if (watchEnd != null) note = watchEnd;
                    else if (reward.ChargeGenerated > .001f && challenge is PowerRush turn)
                        note = (interrupted ? "Interrupted" : turn.Source + " turn ended") +
                            $" · Output {MiniGameRewards.OutputReading(reward.ChargeGenerated)}";
                    else if (reward.Delivered > 0)
                        note = (interrupted ? "Interrupted" : "Valve closed") + $" · {reward.Delivered:0.0} L retained";
                    else if (challenge is PowerRush) note += " · No new charge";
                    IslandChart.Report(note, interrupted);
                }
            }
            if (!showcase && Session.Owner is RadioSignalTracker radio && radio && radio.PopupTuning) radio.StopPanelTuning();
            if (Session.Owner is RecordedTransmitter tape && tape) tape.ExitReconstruction();
            if (fragmentSource) fragmentSource.Stop();
            if (splice) Destroy(splice);
            if (bench) bench.Hush();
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
            if (current == this)
            {
                if (!showcase) campaignClosedFrame = Time.frameCount;
                current = null;
            }
            if (!showcase && reward.Status == MiniGameRewards.State.Committed &&
                Session.Owner is LanternInteract fuel && fuel && fuel.isActiveAndEnabled && player && !caught)
                fuel.RemindAfterTransfer();
        }
    }
}
