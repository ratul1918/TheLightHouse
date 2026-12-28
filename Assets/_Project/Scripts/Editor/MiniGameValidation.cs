using System;
using System.Reflection;
using System.IO;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.AI;
using UnityEngine.Audio;
using System.Linq;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class MiniGameValidation
    {
        const string Session = "TheLightHouse.PhysicalMiniGames";
        const string BatchExit = Session + ".BatchExit";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static bool GripAudit => Environment.GetEnvironmentVariable("LIGHTHOUSE_MINIGAME_CHECK") is
            "close-up alignment" or "dynamo alignment" or "diary alignment" or "pickup alignment" or "axe alignment";

        public static void Stage()
        {
            MiniGameScenePass.ApplyAll();
            Regression();
        }

        public static void Rebuild()
        {
            BuildFullGameScenes.Build();
            Regression();
        }

        static void Regression()
        {
            foreach (var (scene, control) in new[]
            {
                ("Act1", "Fuse box latch"), ("Act2", "Test shackle"), ("Act4", "STOP control")
            })
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{scene}.unity");
                Check(GameObject.Find(control)?.GetComponent<PhysicalControl>(), $"{scene} control authored: {control}");
            }
            foreach (string scene in new[] { "Act3", "Act5" })
            {
                EditorSceneManager.OpenScene($"Assets/_Project/Scenes/{scene}.unity");
                var crank = Object.FindAnyObjectByType<CrankStation>();
                Check(crank && new SerializedObject(crank).FindProperty("rhythmEnabled").boolValue,
                    $"{scene} rhythm enabled on the existing crank");
            }
            GameplayPropValidation.Run();
            Check(TheLightHouse.EditorTests.MovementAndAIBehaviourTest.RunAllTests().AllPassed, "movement and enemy regression");
            InteriorValidation.RunRoutes();
            Debug.Log("MINIGAME REGRESSION PASS");
        }

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += PlayMode;

        [MenuItem("TheLightHouse/QA/Physical Mini-games Play Mode")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void PlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                int exitCode = SessionState.GetInt(BatchExit, -1);
                SessionState.EraseInt(BatchExit);
                if (exitCode >= 0)
                    EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
                return;
            }

            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            var settings = InputSystem.settings;
            var previousBackground = settings.backgroundBehavior;
            var previousInput = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int failures = 0;
            Interactor.PhysicalValidationMode = true;
            try
            {
                if(Environment.GetEnvironmentVariable("CINEMA_PASS")=="ignition") CinematicTake.PrepareMixer();
                await Awaitable.NextFrameAsync();
                var campaign = Object.FindAnyObjectByType<ActFlowController>();
                Check(campaign, "Main Menu campaign host");
                campaign.StartNew();
                float timeout = Time.realtimeSinceStartup + 20f;
                while (SceneManager.GetActiveScene().name != "Act1" && Time.realtimeSinceStartup < timeout)
                    await Awaitable.NextFrameAsync();
                Check(SceneManager.GetActiveScene().name == "Act1" && Object.FindAnyObjectByType<SaveSystem>(),
                    "New Game loads Act 1 with its persistent save host");
                await Awaitable.NextFrameAsync();
                var torch = Object.FindAnyObjectByType<FPVFlashlightHandsController>();
                Check(torch && !torch.IsEquipped && !torch.IsOn, "New Game starts empty-handed with the beam off");
                var cases = new (string name, Func<Awaitable> action)[]
                {
                    ("fuse and fuel", () => FuseAndFuel(keyboard)),
                    ("reserve lock", () => Storage(keyboard)),
                    ("torch and axe grips", () => TorchWithoutAxe(keyboard)),
                    ("generator failure and restart", () => GeneratorRestart(keyboard)),
                    ("rhythm and accessible crank", () => Crank(keyboard)),
                    ("finale dynamo", () => FinaleCrank(keyboard)),
                    ("radio tuning", () => RadioTuning(keyboard)),
                    ("master audio routing", MasterAudio),
                    ("Crane pursuit, catch and Retry", () => LiveCrankCatch(keyboard)),
                    ("Act 2 refuel under pursuit", () => LiveRefuel(keyboard)),
                    ("Drowned under weak beacon", () => LiveFinalePressure(keyboard)),
                    ("photo framing", () => PhotoFraming(keyboard)),
                    ("investigation through credits", () => Investigation(keyboard))
                };
                var selection = Environment.GetEnvironmentVariable("LIGHTHOUSE_MINIGAME_CHECK");
                if (selection == "starter and radio reload")
                    cases = new (string, Func<Awaitable>)[] { ("starter and radio reload", () => ReloadDevices(keyboard)) };
                if (selection == "station recovery")
                {
                    cases = new (string, Func<Awaitable>)[]
                    {
                        ("fuse and fuel", () => FuseAndFuel(keyboard)),
                        ("reserve lock", () => Storage(keyboard)),
                        ("starter and radio reload", () => ReloadDevices(keyboard)),
                        ("popup catch and Retry", () => LiveCrankCatch(keyboard, usePopup: true))
                    };
                    selection = null;
                }
                if (GripAudit)
                {
                    cases = new (string, Func<Awaitable>)[]
                    {
                        ("fuse and fuel", () => FuseAndFuel(keyboard)),
                        ("reserve lock", () => Storage(keyboard)),
                        ("torch and axe grips", () => TorchWithoutAxe(keyboard)),
                        ("rhythm and accessible crank", () => Crank(keyboard)),
                        ("finale dynamo", () => FinaleCrank(keyboard)),
                        ("diary after photo checkpoint", () => Investigation(keyboard, false))
                    };
                    if (selection == "dynamo alignment")
                        cases = cases.Where(test => test.name is "rhythm and accessible crank" or "finale dynamo").ToArray();
                    else if (selection == "diary alignment")
                        cases = cases.Where(test => test.name == "diary after photo checkpoint").ToArray();
                    else if (selection == "axe alignment")
                        cases = cases.Where(test => test.name == "torch and axe grips").ToArray();
                    else if (selection == "pickup alignment")
                        cases = new (string, Func<Awaitable>)[]
                        {
                            ("starter fuel pickup", () => StarterFuelPickup(keyboard)),
                            ("axe pickup motion", () => TorchWithoutAxe(keyboard, false))
                        };
                    selection = null;
                }
                if (string.Equals(selection, "arrival through first light", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("arrival through first light", () => ArrivalThroughFirstLight(keyboard)) };
                if (string.Equals(selection, "dock approach", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("dock approach", () => DockApproach(keyboard)) };
                if (string.Equals(selection, "diary after photo checkpoint", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("diary after photo checkpoint", () => Investigation(keyboard, false)) };
                if (string.Equals(selection, "storm timed objective", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("storm timed objective", () => StormTimer(keyboard)) };
                if (string.Equals(selection, "task progress", StringComparison.OrdinalIgnoreCase))
                {
                    cases = new (string, Func<Awaitable>)[]
                    {
                        ("fuse and fuel", () => FuseAndFuel(keyboard)),
                        ("rhythm and accessible crank", () => Crank(keyboard))
                    };
                    selection = null;
                }
                if (string.Equals(selection, "popup catch", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("popup catch", () => LiveCrankCatch(keyboard, usePopup: true)) };
                if (string.Equals(selection, "sealed recorder", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("sealed recorder", VerifySealedRecorder) };
                if (string.Equals(selection, "rebound beacon", StringComparison.OrdinalIgnoreCase))
                    cases = new (string, Func<Awaitable>)[] { ("rebound beacon", () => VerifyReboundBeacon(keyboard)) };
                if (string.Equals(selection, "menu continue and audio", StringComparison.OrdinalIgnoreCase))
                {
                    cases = new (string, Func<Awaitable>)[]
                    {
                        ("master audio routing", MasterAudio),
                        ("diary after photo checkpoint", () => Investigation(keyboard, false))
                    };
                    selection = null;
                }
                if (string.Equals(selection, "campaign stabilization", StringComparison.OrdinalIgnoreCase))
                {
                    cases = new (string, Func<Awaitable>)[]
                    {
                        ("generator failure and restart", () => GeneratorRestart(keyboard)),
                        ("rhythm and accessible crank", () => Crank(keyboard)),
                        ("diary after photo checkpoint", () => Investigation(keyboard, false))
                    };
                    selection = null;
                }
                foreach (var test in cases.Where(test => string.IsNullOrEmpty(selection) ||
                    test.name.Contains(selection, StringComparison.OrdinalIgnoreCase)))
                {
                    try
                    {
                        await test.action();
                        Debug.Log("MINIGAME LIVE PASS " + test.name);
                    }
                    catch (Exception failure)
                    {
                        failures++;
                        Debug.LogException(new InvalidOperationException("MINIGAME LIVE " + test.name, failure));
                    }
                    InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                }
            }
            catch (Exception setupFailure)
            {
                failures++;
                Debug.LogException(setupFailure);
            }
            finally
            {
                Interactor.PhysicalValidationMode = false;
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = previousBackground;
                settings.editorInputBehaviorInPlayMode = previousInput;
                Debug.Log($"MINIGAME FIXTURE FINISHED {failures} failure(s)");
                if (Application.isBatchMode) SessionState.SetInt(BatchExit, failures == 0 ? 0 : 1);
                EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable ArrivalThroughFirstLight(Keyboard keyboard)
        {
            var beats = new System.Collections.Generic.List<string>();
            string currentObjective = null;
            DialogueLine greeting = null;
            void Beat(StoryBeatTriggeredEvent e) => beats.Add(e.Id);
            void Objective(string message) => currentObjective = message;
            void Dialogue(DialogueLine line)
            {
                if (line.speaker == "Marta" && line.text.Contains("You made it before dark")) greeting = line;
            }
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.ObjectiveChanged += Objective;
            GameEvents.DialogueRequested += Dialogue;
            try
            {
                var player = Object.FindAnyObjectByType<FirstPersonController>();
                var boatman = Object.FindAnyObjectByType<Boatman>();
                Check(boatman && Object.FindAnyObjectByType<BoatmanPresentation>(), "production Boatman is present on arrival");
                float deadline = Time.time + 65f;
                while (!beats.Contains("A1-B02") && Time.time < deadline) await Awaitable.NextFrameAsync();
                Check(beats.Contains("A1-B02"), "the live ferry warning reaches the dock handoff");
                Capture("Act1-dock-handoff");
                var door = Object.FindObjectsByType<Door>().Single(item => item.DoorId == "tower-front-door");
                await Press(keyboard, door);
                if (!beats.Contains("A1-B03"))
                {
                    var gate = Object.FindObjectsByType<Door>().Single(item => item.DoorId == "keeper-tower-gate");
                    await Press(keyboard, gate);
                }
                Check(beats.Contains("A1-B03"), "the physical door opens the tower objective");
                await Press(keyboard, Object.FindAnyObjectByType<MealTable>());
                Check(beats.Contains("A1-B04"), "the warm meal advances the authored clue");
                Check(greeting != null && greeting.clip && greeting.clip.length < 7f && !greeting.text.Contains("cellar"),
                    "Marta's shared greeting directs Daniel to the lamp without the obsolete cellar location");
                await Press(keyboard, Object.FindAnyObjectByType<Radio>());
                Check(beats.Contains("A1-B05"), "the existing Marta exchange opens the lamp objective");
                var lamp = Object.FindAnyObjectByType<LanternInteract>();
                var panel = Object.FindAnyObjectByType<FusePanel>();
                await Press(keyboard, lamp, measureHold: async () =>
                {
                    await Awaitable.WaitForSecondsAsync(.25f);
                    var fill = GameObject.Find("Progress fill").GetComponent<RectTransform>();
                    Check(fill.anchorMax.x > 0f && fill.anchorMax.x < .2f, "holding repair fills the visible bar before the first cartridge step");
                    var corners = new Vector3[4];
                    fill.GetWorldCorners(corners);
                    var canvas = fill.GetComponentInParent<Canvas>().rootCanvas;
                    var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                    var bounds = new Rect(0, 0, Screen.width, Screen.height);
                    Check(corners.All(point => bounds.Contains(RectTransformUtility.WorldToScreenPoint(camera, point))),
                        "repair progress is inside the game viewport");
                    float deadline = Time.time + 2f;
                    while (panel.Describe(3)?.Contains("fit spare") != true && Time.time < deadline)
                        await Awaitable.NextFrameAsync();
                    Check(panel.Describe(3)?.Contains("fit spare") == true, "holding at the lamp opens the box and extracts the burned fuse");
                });
                await Awaitable.WaitForSecondsAsync(1f);
                CheckTaskProgress(.2f, "Take the spare");
                await Press(keyboard, lamp, measureHold: async () =>
                {
                    float deadline = Time.time + 6f;
                    while (!panel.Ready && Time.time < deadline) await Awaitable.NextFrameAsync();
                    Check(panel.Ready && !player.GetComponent<Inventory>().Contains(FusePanel.SpareId),
                        "resuming the hold seats the spare and closes all three switches");
                    CheckTaskProgress(1f, "Circuit restored");
                });
                Check(currentObjective == "Find fuel in the boat shed", "the repaired lamp names the physical fuel location");
                await Press(keyboard, Object.FindObjectsByType<FuelCan>().Single(can => can.name == "Fuel Can"));
                Check(player.GetComponent<Inventory>().Contains("FuelCan"), "the actual Act 1 fuel pickup supplies the can");
                await Press(keyboard, lamp, 3.4f);
                Check(!beats.Contains("A1-B06") && lamp.Prompt == "Light lamp" && !lamp.RequiresHold,
                    "the completed pour leaves a distinct ignition action");
                bool record = Environment.GetEnvironmentVariable("CINEMA_PASS")=="ignition";
                if (record)
                {
                    float drain = Time.realtimeSinceStartup + 30;
                    while (SubtitleUI.Instance && SubtitleUI.Instance.Busy && Time.realtimeSinceStartup<drain)
                        await Awaitable.NextFrameAsync();
                    using var take = new CinematicTake("ignition",player.GetComponentInChildren<Camera>());
                    for (int frame=0;frame<12;frame++) await take.Next();
                    await Press(keyboard,lamp,measureHold:async ()=> { await take.Next(); await take.Next(); },record:take);
                    for (int frame=0;frame<108;frame++) await take.Next();
                }
                else await Press(keyboard, lamp);
                Check(beats.FindAll(id => id == "A1-B06").Count == 1, "actual fuel and switch input commit first light once");
                if (FinalUiPlaybackCapture.Enabled)
                {
                    await Awaitable.WaitForSecondsAsync(.93f);
                    var sequence = player.GetComponent<CinematicView>();
                    Check(sequence && (bool)typeof(CinematicView).GetProperty("FirstLight",Private).GetValue(sequence),
                        "first light owns the eye after the real ignition");
                    FinalUiPlaybackCapture.Save("first-light-hands",camera:player.GetComponentInChildren<Camera>());
                    var lens = Object.FindObjectsByType<GameplayPropVisual>()
                        .Select(prop => prop.Anchor("RotatingLensAssembly")).FirstOrDefault(anchor => anchor);
                    if (lens) CaptureOverlook("first-beacon", player, lens.position, 2.1f);
                    else FinalUiPlaybackCapture.Save("first-beacon");
                }
                await ReachScene("Act2", 40f);
                Debug.Log("CAMPAIGN ACT 1 INPUT PASS ferry to first light and normal Act 2 transition");
            }
            finally
            {
                GameEvents.StoryBeatTriggered -= Beat;
                GameEvents.ObjectiveChanged -= Objective;
                GameEvents.DialogueRequested -= Dialogue;
            }
        }

        static async Awaitable DockApproach(Keyboard keyboard)
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var timer = Object.FindAnyObjectByType<DuskTimer>();
            float deadline = Time.time + 65f;
            while (!player.MovementEnabled && Time.time < deadline) await Awaitable.NextFrameAsync();
            Check(player.MovementEnabled && timer.IsActive, "the arrival hands movement back to the player");
            var gate = Object.FindObjectsByType<Door>().Single(item => item.DoorId == "tower-front-door");
            bool startFound = NavMesh.SamplePosition(player.transform.position, out var start, 2f, NavMesh.AllAreas);
            bool endFound = NavMesh.SamplePosition(gate.transform.position + Vector3.back * 1.8f,
                out var end, 2f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            Check(startFound && endFound && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete, "dock to tower approach has a complete baked route");
            Vector3 entry = player.transform.position;
            InputState.Change(keyboard, new KeyboardState(Key.W), InputUpdateType.Dynamic);
            try
            {
                deadline = Time.time + 42f;
                foreach (Vector3 corner in path.corners)
                {
                    Vector3 offset = Vector3.ProjectOnPlane(corner - player.transform.position, Vector3.up);
                    while (offset.magnitude > .35f && Time.time < deadline)
                    {
                        player.transform.rotation = Quaternion.LookRotation(offset);
                        await Awaitable.NextFrameAsync();
                        offset = Vector3.ProjectOnPlane(corner - player.transform.position, Vector3.up);
                    }
                    Check(offset.magnitude <= .35f, $"normal walk reached baked corner {corner:F2} from {player.transform.position:F2}");
                }
            }
            finally { InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic); }
            Check(Vector3.Distance(entry, player.transform.position) > 5f &&
                Vector3.Distance(end.position, player.transform.position) < 1.2f,
                "Daniel walked from the dock to the approach under normal collision and movement");
            Capture("Act1-walked-tower-approach");
        }

        static async Awaitable FuseAndFuel(Keyboard keyboard)
        {
            var boatman = Object.FindAnyObjectByType<Boatman>();
            if (boatman) boatman.gameObject.SetActive(false);
            var panel = Object.FindAnyObjectByType<FusePanel>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            var inventory = Object.FindAnyObjectByType<Inventory>();
            Check(panel && lamp && !lamp.CircuitReady, "Act 1 fuse gates ignition");
            float loadingDeadline = Time.realtimeSinceStartup + 5f;
            while (GameObject.Find("Loading overlay") && Time.realtimeSinceStartup < loadingDeadline)
                await Awaitable.NextFrameAsync();
            var inlet = Object.FindAnyObjectByType<LanternInteract>();
            Aim(inlet);
            await Awaitable.NextFrameAsync();
            Check(inlet.Prompt == "Repair the auxiliary circuit" && inlet.RequiresHold,
                "blocked lamp offers a held repair");
            CheckTaskProgress(0, "Open the fuse box");
            if (FinalUiPlaybackCapture.Enabled) Capture("task-progress-lamp-hint");
            await Press(keyboard, Target("Fuse box latch"));
            await Awaitable.WaitForSecondsAsync(.3f);
            CheckTaskProgress(0, "Remove the burned C cartridge");
            await SampleControl(keyboard, Target("Set switch A"), "Grip-Act1-switch");
            Check(panel.Describe(4).Contains("fault"), "unsafe switch feedback");
            await SampleControl(keyboard, Target("Select fuse C"), "Grip-Act1-fuse");
            CheckTaskProgress(.2f, "Take the spare");
            await Press(keyboard, Target("Select fuse C"));
            Check(panel.Describe(3).Contains("missing"), "missing replacement feedback");
            await Press(keyboard, Target("Spare cartridge holder"));
            Check(inventory.Contains(FusePanel.SpareId), "spare entered inventory");
            await Press(keyboard, Target("Select fuse A"));
            Check(inventory.Contains(FusePanel.SpareId), "wrong slot retained spare");
            await Press(keyboard, Target("Select fuse C"));
            Check(!inventory.Contains(FusePanel.SpareId), "only C consumed the spare");
            await Press(keyboard, Target("Set switch A"));
            CheckTaskProgress(.6f, "Switch on B and C");

            await Load("Act1");
            boatman = Object.FindAnyObjectByType<Boatman>();
            if (boatman) boatman.gameObject.SetActive(false);
            panel = Object.FindAnyObjectByType<FusePanel>();
            lamp = Object.FindAnyObjectByType<LampController>();
            inventory = Object.FindAnyObjectByType<Inventory>();
            await Press(keyboard, Target("Fuse box latch"));
            await Awaitable.WaitForSecondsAsync(.3f);
            Check(panel.Describe(4).Contains("On") && !inventory.Contains(FusePanel.SpareId),
                "checkpoint restored fitted fuse and switch");
            Capture("Act1-fuse-service");
            await Press(keyboard, Target("Set switch B"));
            await Press(keyboard, Target("Set switch C"));
            Check(panel.Ready && lamp.CircuitReady, "all circuits restored after checkpoint");
            CheckTaskProgress(1f, "Circuit restored");
            var view = Object.FindAnyObjectByType<Interactor>().GetComponentInChildren<Camera>();
            if (!view) view = Camera.main;
            view.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            await Awaitable.NextFrameAsync();
            Check(!GameObject.Find("Task progress"), "task progress hides when focus leaves the equipment");

            await Load("Act1");
            boatman = Object.FindAnyObjectByType<Boatman>();
            if (boatman) boatman.gameObject.SetActive(false);
            lamp = Object.FindAnyObjectByType<LampController>();
            inventory = Object.FindAnyObjectByType<Inventory>();
            var data = Object.FindAnyObjectByType<SaveSystem>().Data;
            var mission = typeof(GameSaveData).GetField("mission", Private).GetValue(data);
            var objective = (string)mission.GetType().GetField("objective").GetValue(mission);
            Check(lamp.CircuitReady && objective == "Restore the lighthouse lamp",
                "completed circuit and repair objective survive a real scene reload");
            await StarterFuelPickup(keyboard);
            inlet = Object.FindAnyObjectByType<LanternInteract>();
            var torch = Object.FindAnyObjectByType<FPVFlashlightHandsController>();
            await EquipmentButton(keyboard, Key.F);
            Check(torch.IsOn, "the torch is drawn before taking the can");
            float before = lamp.CurrentFuel;
            await Press(keyboard, inlet, .25f, "Act1-fuel-cap", () =>
            {
                var caption = GameObject.Find("Next step")?.GetComponent<Text>();
                Check(caption && caption.text == "Preparing fuel can", "fuel preparation is labeled while held");
                var daniel = Object.FindAnyObjectByType<DanielViewmodel>();
                var capContact = (Transform)typeof(DanielViewmodel).GetField("heldSupportContact", Private).GetValue(daniel);
                Check(capContact && capContact.name == "FuelCap", "the support hand targets the moving can cap");
                if (GripAudit) SampleGrip(capContact.position, "fuel cap");
            });
            Check(Mathf.Approximately(before, lamp.CurrentFuel), "releasing during cap preparation transfers no fuel");
            await Press(keyboard, inlet, .95f, "Act1-fuel-pour", () =>
            {
                CheckTaskProgress(lamp.CurrentFuel / lamp.FuelCapacity, "Lamp fuel");
                var heldCan = typeof(LanternInteract).GetField("can", Private).GetValue(inlet) as GameplayPropVisual;
                Check(heldCan && heldCan.Anchor("CarryGrip") && heldCan.Anchor("PourAnchor"),
                    "a live pour equips the production can and grip anchors");
                var daniel = Object.FindAnyObjectByType<DanielViewmodel>();
                Check(!torch.IsOn && Vector3.Distance(heldCan.Anchor("CarryGrip").position,
                    daniel.RightHandSocket.position) < .002f, "the can replaces the torch at the right palm");
                if (GripAudit) SampleGrip(heldCan.Anchor("CarrySupportGrip").position, "pour support");
            });
            float partial = lamp.CurrentFuel - before;
            Check(partial > 1f && partial < 35f && inventory.Contains("FuelCan"), "release saved a partial transfer");
            await Load("Act1");
            boatman = Object.FindAnyObjectByType<Boatman>();
            if (boatman) boatman.gameObject.SetActive(false);
            lamp = Object.FindAnyObjectByType<LampController>();
            inventory = Object.FindAnyObjectByType<Inventory>();
            Check(Mathf.Abs(lamp.CurrentFuel - before - partial) < 1f && inventory.Contains("FuelCan"),
                "fuel and remainder restored together");
            inlet = Object.FindAnyObjectByType<LanternInteract>();
            await Press(keyboard, inlet, 3.4f);
            Check(!inventory.Contains("FuelCan") && Mathf.Abs(lamp.CurrentFuel - before - 60f) < .01f &&
                lamp.CurrentState == LampState.Unlit && inlet.Prompt == "Light lamp",
                "resumed pour consumed exactly one can and left ignition available");
            await Press(keyboard, inlet);
            Check(lamp.CurrentState == LampState.FuelLit, "the next input ignites the repaired lamp");
        }

        static async Awaitable Storage(Keyboard keyboard)
        {
            await Load("Act2");
            var storage = Object.FindAnyObjectByType<FuelStorageLock>();
            var can = Object.FindObjectsByType<FuelCan>(FindObjectsInactive.Include);
            var reserve = Array.Find(can, item => item.name == "Reserve Fuel Can");
            Check(storage && reserve && !reserve.gameObject.activeSelf, "reserved fuel stays locked");
            await Press(keyboard, Target("Test shackle"));
            Check(!storage.Unlocked && storage.Describe(4).Contains("sticks"), "wrong combination refused");
            int[] digits = { 1, 7, 4, 6 };
            for (int wheel = 0; wheel < 4; wheel++)
            {
                var dial = Target($"Dial {wheel + 1}");
                for (int i = 0; i < digits[wheel]; i++)
                {
                    if (wheel == 0 && i == 0) await SampleControl(keyboard, dial, "Grip-Act2-dial");
                    else await Press(keyboard, dial);
                }
            }
            await Press(keyboard, Target("Test shackle"));
            Check(storage.Unlocked && !reserve.gameObject.activeSelf, "valid code still respects the low-fuel gate");
            Capture("Act2-reserve-padlock");
            await Load("Act2");
            storage = Object.FindAnyObjectByType<FuelStorageLock>();
            Check(storage.Unlocked, "open shackle survives checkpoint");
            GameEvents.RaiseStoryBeatTriggered(new("A2-B01"));
            reserve = GameObject.Find("Reserve Fuel Can")?.GetComponent<FuelCan>();
            Check(reserve && reserve.gameObject.activeSelf, "committed low fuel releases the unlocked can");
            if (GripAudit)
            {
                await Press(keyboard, reserve);
                Check(Object.FindAnyObjectByType<Inventory>().Contains("FuelCan") && !reserve.gameObject.activeSelf,
                    "the authorized reserve can is collected once from the world");
            }
        }

        static async Awaitable Crank(Keyboard keyboard)
        {
            await Load("Act3");
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            var generator = Object.FindAnyObjectByType<Generator>();
            float deadline = Time.time + 14f;
            while (!generator.IsDead && Time.time < deadline)
                await Awaitable.NextFrameAsync();
            Check(generator.IsDead && lamp.ChargeMode, "live or restored generator failure enables the dynamo");
            foreach (var stalker in Object.FindObjectsByType<StalkerAI>(FindObjectsInactive.Include))
                stalker.enabled = false;
            lamp.SetCharge(.25f);
            var torch = Object.FindAnyObjectByType<FPVFlashlightHandsController>();
            await EquipmentButton(keyboard, Key.F);
            Check(torch.IsOn, "torch can be drawn before the dynamo");
            await Press(keyboard, crank);
            Check(!torch.IsEquipped && !torch.IsOn, "the first crank stroke frees both hands");
            float first = lamp.Charge;
            await Awaitable.WaitForSecondsAsync(.67f);
            await Press(keyboard, crank);
            float steady = lamp.Charge - first;
            Check(steady > .07f, "steady tap charges the lamp");
            float higher = lamp.Charge;
            await Press(keyboard, crank);
            Check(lamp.Charge - higher < steady && crank.Prompt.Contains("Too fast"), "rushed input gives less power");
            higher = lamp.Charge;
            await Press(keyboard, crank, 2.4f, GripAudit ? null : "Act3-dynamo");
            Check(lamp.Charge > higher + .08f && crank.PresentationAngle > 0f, "accessible hold shares the live lamp charge");
            CheckTaskProgress(lamp.Charge, "Beacon charge");
            await Awaitable.WaitForSecondsAsync(1.15f);
            float beforeSlow = lamp.Charge;
            await Press(keyboard, crank);
            Check(lamp.Charge > beforeSlow && crank.Prompt.Contains("Crank turns"),
                $"slow stroke grants partial charge ({beforeSlow:F3} to {lamp.Charge:F3}, prompt {crank.Prompt})");

            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var stamina = player.GetComponent<PlayerStamina>();
            var health = player.GetComponent<PlayerHealthState>();
            stamina.Spend(stamina.Current, 3f);
            float beforeExhausted = lamp.Charge;
            await Press(keyboard, crank);
            Check(stamina.Current <= .01f && lamp.Charge - beforeExhausted < steady,
                "exhaustion reduces stroke efficiency");

            Aim(crank);
            await Awaitable.NextFrameAsync();
            var pressing = typeof(CrankStation).GetField("pressing", Private);
            var stroke = typeof(CrankStation).GetField("lastStroke", Private);
            var heldCrank = typeof(CrankStation).GetField("isCranking", Private);
            float lastStroke = (float)stroke.GetValue(crank);
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            for (int frame = 0; frame < 4 && !(bool)pressing.GetValue(crank); frame++)
                await Awaitable.NextFrameAsync();
            Check((bool)pressing.GetValue(crank) && !(bool)heldCrank.GetValue(crank),
                $"a fresh crank press awaits tap or hold (player caught {health.IsCaught}, crank speed {crank.Speed:F2})");
            float beforeCatch = lamp.Charge;
            health.IsCaught = true;
            await Awaitable.NextFrameAsync();
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.1f);
            Check((float)stroke.GetValue(crank) == lastStroke && lamp.Charge <= beforeCatch + .001f,
                $"catch cancels the pending tap ({beforeCatch:F3} to {lamp.Charge:F3}, prompt {crank.Prompt})");
            health.Respawn();
            float angle = crank.PresentationAngle;
            await Press(keyboard, crank, 1.4f);
            Check(Mathf.Abs(Mathf.DeltaAngle(angle, crank.PresentationAngle)) > 2f && !health.IsCaught,
                "the normal respawn releases the interaction for reuse");
            if (GripAudit) await Press(keyboard, crank, 6.0f, "Grip-Act3-dynamo", fullCrankView: true);
        }

        static void CheckTaskProgress(float expected, string next)
        {
            var progress = GameObject.Find("Task progress");
            var fill = progress ? progress.transform.Find("Progress track/Progress fill") as RectTransform : null;
            var caption = progress ? progress.transform.Find("Next step").GetComponent<Text>() : null;
            Check(fill && caption && Mathf.Abs(fill.anchorMax.x - expected) < .025f && caption.text.Contains(next),
                $"task displays {expected:P0} and {next} (showing {fill?.anchorMax.x:P0}, {caption?.text})");
            Check(progress.GetComponentsInChildren<Graphic>().All(graphic => !graphic.raycastTarget),
                "task progress graphics leave pointer input available");
        }

        static async Awaitable StarterFuelPickup(Keyboard keyboard)
        {
            var boatman = Object.FindAnyObjectByType<Boatman>();
            if (boatman) boatman.gameObject.SetActive(false);
            var starterCan = Object.FindObjectsByType<FuelCan>().Single(can => can.name == "Fuel Can");
            await Press(keyboard, starterCan);
            Check(Object.FindAnyObjectByType<Inventory>().Contains("FuelCan") && !starterCan.gameObject.activeSelf,
                "physical starter can pickup commits to inventory");
        }

        static async Awaitable TorchWithoutAxe(Keyboard keyboard, bool checkEquipment = true)
        {
            await Load("Act2");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var torch = player.FpvHands;
            var daniel = player.GetComponentInChildren<DanielViewmodel>();
            var pickup = Array.Find(Object.FindObjectsByType<Pickup>(), item => item.ItemId == CampaignAxeEquipment.ItemId);
            Check(torch && daniel && !pickup && !torch.IsEquipped && !torch.IsOn,
                "Act 2 loads with the production rig and the torch pocketed");
            Vector3 entry = player.transform.position;
            Quaternion entryFacing = player.transform.rotation;
            var skin = ArmSkin(daniel, false);
            var rightArm = ArmSkin(daniel, true);
            Check(skin && rightArm && skin.sharedMesh && rightArm.sharedMesh && skin.sharedMesh != rightArm.sharedMesh,
                "the left and right arms have independent meshes");
            foreach (var arm in new[] { skin, rightArm })
            {
                var bones = arm.bones;
                Check(bones.Length == 20 && bones.All(bone => bone) && bones.Distinct().Count() == 20 &&
                    arm.sharedMesh.bindposes.Length == bones.Length && arm.sharedMesh.subMeshCount == 2,
                    "each arm binds a sleeve, forearm, wrist, palm, guide and fifteen finger joints");
            }
            Check(!skin.enabled && !rightArm.enabled, "the empty idle viewmodel stays hidden");
            Check(!player.GetComponent<Inventory>().Contains(CampaignAxeEquipment.ItemId),"no retired tool in inventory");
            if (!checkEquipment) return;
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.SetPositionAndRotation(entry, entryFacing);
            capsule.enabled = true;
            daniel.GetComponentInParent<Camera>().transform.localRotation = Quaternion.identity;
            await EquipmentButton(keyboard, Key.F);
            Check(torch.IsEquipped && torch.IsOn, "F draws the production torch and turns on its beam");
            var casing = torch.GetComponentInChildren<TorchViewmodel>().transform.Find("RightHand_Torch_Grip/DanielTorch(Clone)");
            Check(!rightArm.enabled && casing && casing.gameObject.activeInHierarchy,
                "the posed torch replaces the articulated right arm");
            Check(!daniel.RightHandSocket.Find("MaritimeTorch(Clone)"), "no duplicate independent torch");
            var lens = casing.Find("Lens");
            var renderer = casing.GetComponent<MeshRenderer>();
            Check(lens && renderer && renderer.enabled && renderer.bounds.size.magnitude is > .28f and < .65f,
                "fused torch and sleeve are at player scale");
            var spot = Array.Find(torch.GetComponentsInChildren<Light>(true), light => light.type == LightType.Spot && light.enabled);
            Check(spot && Vector3.Dot(spot.transform.forward, lens.forward) > .9999f && Vector3.Distance(spot.transform.position, lens.position) < .002f,
                "the player spotlight originates at the visible lens");
            var old = Array.Find(torch.GetComponentsInChildren<Transform>(true), part => part.name == "Flashlight_1940s_Ribbed_Mesh");
            Check(!old || !old.gameObject.activeInHierarchy, "legacy torch casing is hidden");
            Capture("Act2-production-torch");
            await EquipmentButton(keyboard, Key.Digit2);
            var axe = player.GetComponent<AxeCombat>();
            Check(torch.IsOn && (!axe || !axe.isActiveAndEnabled), "2 leaves the only equipped tool unchanged");
            await EquipmentButton(keyboard, Key.F);
            Check(!torch.IsEquipped && !torch.IsOn && !casing.gameObject.activeInHierarchy,
                "F switches off and pockets the torch");
        }

        static async Awaitable EquipmentButton(Keyboard keyboard, Key key)
        {
            Cursor.lockState = CursorLockMode.Locked;
            InputState.Change(keyboard, new KeyboardState(key), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.12f);
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.58f);
        }

        static async Awaitable FinaleCrank(Keyboard keyboard)
        {
            await Load("Act5");
            var lamp = Object.FindAnyObjectByType<LampController>();
            var crank = Object.FindAnyObjectByType<CrankStation>();
            if (!lamp.ChargeMode) GameEvents.RaiseGameStateChanged(new(GameState.Storm, GameState.Finale));
            lamp.SetCharge(.25f);
            await Press(keyboard, crank);
            Check(lamp.Charge > .25f, "Act 5 taps recharge the finale lamp");
            float before = lamp.Charge;
            float heldCharge = float.NaN;
            await Press(keyboard, crank, GripAudit ? 4.0f : 1.8f, GripAudit ? "Grip-Act5-dynamo" : null,
                inspect: () => heldCharge = lamp.Charge, fullCrankView: GripAudit,
                measureHold: GripAudit ? null : () => MeasureFinaleHold(crank));
            if (FinalUiPlaybackCapture.Enabled) FinalUiPlaybackCapture.Save("Act5-dynamo");
            Debug.Log($"FINALE HOLD charge before={before:F5}, held={heldCharge:F5}, released={lamp.Charge:F5}");
            Check(heldCharge > before, "Act 5 accessible hold recharges the finale lamp");
        }

        static async Awaitable MeasureFinaleHold(CrankStation crank)
        {
            var pressing = typeof(CrankStation).GetField("pressing", Private);
            float deadline = Time.realtimeSinceStartup + 2f;
            while (!(bool)pressing.GetValue(crank) && Time.realtimeSinceStartup < deadline)
                await Awaitable.NextFrameAsync();
            Check((bool)pressing.GetValue(crank), "Act 5 dynamo accepts the held Interact input");

            float start = Time.time;
            float largestStep = 0f;
            while (Time.time - start < 1.8f)
            {
                await Awaitable.NextFrameAsync();
                Check((bool)pressing.GetValue(crank), "Act 5 dynamo retains the held Interact input");
                largestStep = Mathf.Max(largestStep, Time.deltaTime);
            }

            Debug.Log($"FINALE HOLD sampled {Time.time - start:F3}s, largest step={largestStep:F3}s, speed={crank.Speed:F3}");
            Check(crank.Speed > 0f, "Act 5 accessible hold turns the dynamo");
        }

        static async Awaitable VerifyReboundBeacon(Keyboard keyboard)
        {
            var boatman = Object.FindAnyObjectByType<Boatman>();
            if (boatman) boatman.gameObject.SetActive(false);
            var target = Object.FindAnyObjectByType<BeaconKnifeSwitch>();
            var interactor = Object.FindAnyObjectByType<Interactor>();
            var action = (InputAction)typeof(Interactor).GetField("interactAction", Private).GetValue(interactor);
            int index = Array.FindIndex(action.bindings.ToArray(), binding => binding.path == "<Keyboard>/e");
            Check(target && index >= 0, "the live beacon and its keyboard binding exist");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            bool playerWasEnabled = player.enabled;
            string previous = action.bindings[index].overridePath;
            try
            {
                action.ApplyBindingOverride(index, "<Keyboard>/g");
                player.enabled = false;
                Aim(target);
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                var prompt = GameObject.Find("Styled Prompt")?.GetComponent<TMPro.TMP_Text>();
                var binding = prompt ? prompt.GetComponentInParent<InteractionPrompt>().transform
                    .Find("Binding/Key")?.GetComponent<TMPro.TMP_Text>() : null;
                Check(binding && binding.text == "G" && !prompt.text.Contains("[E]"),
                    $"beacon shows only the rebound key (displayed {binding?.text})");
                bool previousState = target.IsClosed;
                Check(action.enabled, "the live interact action remains enabled after the rebind");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
                float deadline = Time.unscaledTime + .6f;
                while (target.IsClosed == previousState && Time.unscaledTime < deadline)
                    await Awaitable.NextFrameAsync();
                Check(target.IsClosed != previousState,
                    $"the rebound key operates the actual switch (key {keyboard.gKey.isPressed}, action {action.phase})");
            }
            finally
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                if (previous == null) action.RemoveBindingOverride(index);
                else action.ApplyBindingOverride(index, previous);
                player.enabled = playerWasEnabled;
            }
        }

        static async Awaitable VerifySealedRecorder()
        {
            await Load("Act4");
            var tape = Object.FindAnyObjectByType<RecordedTransmitter>();
            Check(tape && tape.Describe(2) == null, "the recorder begins behind the sealed shelf");
            int noiseEvents = 0;
            void Noise(NoiseEmittedEvent noise) { if (noise.Source == tape.gameObject) noiseEvents++; }
            GameEvents.NoiseEmitted += Noise;
            try
            {
                float interval = (float)typeof(RecordedTransmitter).GetField("repeatInterval", Private).GetValue(tape);
                await Awaitable.WaitForSecondsAsync(interval + .5f);
            }
            finally { GameEvents.NoiseEmitted -= Noise; }
            Check(noiseEvents == 0, $"sealed recorder emits no gameplay noise (observed {noiseEvents})");
        }

        static async Awaitable RestoreArchive(Keyboard keyboard, RecordedTransmitter tape)
        {
            var mouse = InputSystem.AddDevice<Mouse>();
            bool previous = Interactor.PhysicalValidationMode;
            async Awaitable WaitFor(Func<bool> ready, string label, float limit=8)
            {
                float deadline = Time.realtimeSinceStartup+limit;
                while (!ready() && Time.realtimeSinceStartup<deadline) await Awaitable.NextFrameAsync();
                Check(ready(), label);
            }
            async Awaitable Point(Vector2 position, bool held)
            {
                var state = new MouseState { position=position };
                InputSystem.QueueStateEvent(mouse,held ? state.WithButton(MouseButton.Left) : state);
                await Awaitable.WaitForSecondsAsync(.055f);
            }
            async Awaitable Click(string action)
            {
                await WaitFor(()=>GameObject.Find(action),action);
                Canvas.ForceUpdateCanvases();
                var rect = (RectTransform)GameObject.Find(action).transform;
                var center = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                await Point(center,false);
                await Point(center,true);
                await Point(center,false);
            }
            try
            {
                Interactor.PhysicalValidationMode=false;
                await Press(keyboard,Target("STOP control"));
                await WaitFor(()=>MiniGameScreen.IsOpen,"archive opens");
                for(int i=0;i<3 && Object.FindAnyObjectByType<MiniGameScreen>().Session.Phase==DevicePhase.Ready;i++)
                    await Click("Primary action");
                await WaitFor(()=>GameObject.Find("Gameplay board"),"archive controls");
                var board = GameObject.Find("Gameplay board").GetComponent<ArcadeBoard>().rectTransform;
                Vector2 Project(float x,float y) => RectTransformUtility.WorldToScreenPoint(null,
                    board.TransformPoint(board.rect.min+board.rect.size*(new Vector2(x,y)/ArcadeBoard.Size)));
                var film = Project(384,112);
                await Point(film,false);await Point(film,true);await Point(film,false);
                await Click("Context action");
                int slot=0;
                foreach(int strip in new[]{1,3,0,2})
                {
                    var from=Project(192+192*strip,112);
                    var to=Project(192+192*slot++,253);
                    await Point(from,false);await Point(from,true);
                    await Point(Vector2.Lerp(from,to,.4f),true);
                    await Point(to,true);await Point(to,false);
                }
                await Click("Primary action");
                await WaitFor(()=>tape.IsPlaying,"archive playback");
                await WaitFor(()=>GameObject.Find("Live feedback")?.GetComponent<Text>()?.text.Contains("Press Stop")==true,
                    "recording authorizes Stop",45);
                await Click("Primary action");
                await WaitFor(()=>GameObject.Find("Result heading")?.GetComponent<Text>()?.text.Length>0,"archive result");
                await Click("Primary action");
                await WaitFor(()=>!MiniGameScreen.IsOpen && !Object.FindAnyObjectByType<FirstPersonController>().InteractionBlocked,"archive releases hands");
            }
            finally
            {
                Interactor.PhysicalValidationMode=previous;
                InputSystem.RemoveDevice(mouse);
            }
        }

        internal static async Awaitable Investigation(Keyboard keyboard, bool followFinale = true,
            Func<Awaitable> whileTapePlays = null, Func<Awaitable> afterLedger = null)
        {
            await Load("Act4");
            var tape = Object.FindAnyObjectByType<RecordedTransmitter>();
            var cover = Object.FindAnyObjectByType<HiddenCellarRoom>();
            Check(tape && cover && tape.Describe(2) == null, "sealed cellar prevents early playback discovery");
            var reader = Object.FindAnyObjectByType<LogbookReaderUI>();
            var journal = Object.FindAnyObjectByType<LogbookJournal>();
            var diary = PagePickup("crane-final-entry");
            Check(diary.Prompt.Contains("sealed"), "diary is sealed before the family photo");
            await TuneRadio(keyboard);
            await ReadPage(keyboard, reader, "marguerite-wreck");
            await ReadPage(keyboard, reader, "marguerite-wreck");
            Check(journal.Pages.Count == 1, "rereading does not duplicate evidence");
            await ReadPage(keyboard, reader, "lighthouse-leash");
            Check(journal.Pages.Count == 2, "journal owns the two distinct required clues");
            var cellar = Object.FindObjectsByType<Door>().Single(door => door.DoorId == "cellar-door");
            Check(!cellar.IsLocked, "the actual evidence gate releases the cellar door");
            foreach (string id in new[] { "wrecker-tally", "keeper-selection", "crane-observation" })
                await ReadPage(keyboard, reader, id);
            Check(journal.Pages.Count == 5, "all five available logbook entries are unique");
            var journalUi = Object.FindAnyObjectByType<JournalUI>();
            await EquipmentButton(keyboard, Key.J);
            Check(journalUi.IsOpen, "J opens the in-game journal");
            await EquipmentButton(keyboard, Key.J);
            Check(!journalUi.IsOpen, "J returns control to the player");
            await Press(keyboard, cover);
            Check(cover.IsRevealed, "E physically opens the false shelf");
            await Awaitable.WaitForSecondsAsync(1.8f);
            if (whileTapePlays != null) await whileTapePlays();
            await RestoreArchive(keyboard, tape);
            Check(tape.HasDiscovered && !tape.IsPlaying, "authorized stop discovers the recording");
            await SampleControl(keyboard, Target("PLAY control"), "Grip-Act4-tape");
            Check(tape.IsPlaying, "replay runs after discovery");
            Capture("Act4-tape");
            await Press(keyboard, Target("POWER control"));
            Check(!tape.IsPlaying, "power stops replay");
            var door = Object.FindAnyObjectByType<LockedRoomDoor>();
            var key = Object.FindAnyObjectByType<KeyItem>(FindObjectsInactive.Include);
            Check(door && key && door.IsLocked, "private room begins locked");
            var ledger = Object.FindAnyObjectByType<Ledger>();
            Check(ledger && reader, "ledger and reader are authored");
            await Press(keyboard, ledger);
            Check(reader.IsOpen && key.isActiveAndEnabled, "ledger opens the reader and authorizes the original key");
            Check(ReaderBody(reader).Contains("03 October 1911") && ReaderBody(reader).Contains("Daniel Hale"),
                "the ledger names Daniel before his arrival");
            // Let the ledger flashback finish before sending Escape to the reader.
            await Awaitable.WaitForSecondsAsync(4f);
            await CloseReader(keyboard, reader);
            if (afterLedger != null) await afterLedger();
            await Press(keyboard, key);
            Check(Object.FindAnyObjectByType<Inventory>().Contains("CraneRoomKey"), "ledger authorizes the existing key");
            await Press(keyboard, door);
            Check(door.IsLocked, "released key does not unlock");
            await Press(keyboard, door, .58f, "Act4-key-turn", () =>
            {
                if (GripAudit) SampleGrip(((IDanielInteractionPose)door).ViewmodelAnchor.position, "turning key bow");
            });
            if (door.IsLocked) await Press(keyboard, door, 1.1f);
            Check(!door.IsLocked, "held key reaches the existing unlock owner");
            var photo = Object.FindAnyObjectByType<FamilyPhoto>();
            Check(photo && photo.Prompt != null, "ledger authorizes the authored family evidence");
            bool revealed = false;
            void Beat(StoryBeatTriggeredEvent beat) { if (beat.Id == "A4-B05") revealed = true; }
            GameEvents.StoryBeatTriggered += Beat;
            try
            {
                if (GripAudit)
                    await Press(keyboard, photo, .17f, "Grip-Act4-photo", () => SampleGrip(FocusContact(), "photo reach"));
                else await Press(keyboard, photo, 1.7f, "Act4-family-photo");
                float revealDeadline = Time.time + 26f;
                while (!revealed && Time.time < revealDeadline) await Awaitable.NextFrameAsync();
                Check(revealed && !Object.FindAnyObjectByType<FirstPersonController>().InteractionBlocked,
                    "family photograph commits its original reveal and restores controls");
                Check(Object.FindObjectsByType<StalkerAI>(FindObjectsInactive.Include).Any(ai => ai.PostRevealMode),
                    "the authored Crane actor switches to protective behavior");
            }
            finally { GameEvents.StoryBeatTriggered -= Beat; }
            await Load("MainMenu");
            var menu = Object.FindAnyObjectByType<MainMenu>();
            var continueButton = (Button)new SerializedObject(menu).FindProperty("continueButton").objectReferenceValue;
            Check(continueButton && continueButton.interactable, "the committed photo checkpoint enables Continue");
            continueButton.onClick.Invoke();
            await ReachScene("Act4", 25f);
            reader = Object.FindAnyObjectByType<LogbookReaderUI>();
            Check(PagePickup("crane-final-entry").Prompt == "Read logbook page" &&
                Object.FindObjectsByType<StalkerAI>(FindObjectsInactive.Include).Any(ai => ai.PostRevealMode),
                "the committed photo checkpoint restores diary access and Crane's protective behavior");
            await ReadPage(keyboard, reader, "crane-final-entry", false);
            Check(SceneManager.GetActiveScene().name == "Act4", "the diary remains readable before transition");
            await CloseReader(keyboard, reader);
            Debug.Log("MINIGAME EVIDENCE PASS Act 4 input chain and authored diary");
            if (!followFinale) return;
            // This staged fixture used to wait beside the diary. The keeper
            // now waits until Daniel walks out of the tower.
            float gateDeadline = Time.time + 8f;
            while (!GateInterception.AwaitingExit && Time.time < gateDeadline) await Awaitable.NextFrameAsync();
            Check(GateInterception.AwaitingExit, "Crane waits for Daniel at the gate");
            var entry = Object.FindObjectsByType<Door>().Single(d => d.DoorId == "tower-front-door");
            var walker = Object.FindAnyObjectByType<FirstPersonController>();
            // The generic close-up pose can put the capsule in the leaf's swing.
            MovePlayer(walker, new Vector3(.08f, .23f, -4.51f));
            walker.transform.rotation = Quaternion.LookRotation(Vector3.back);
            walker.GetComponentInChildren<Camera>().transform.LookAt(new Vector3(0, 1.25f, -6.5f));
            await Awaitable.NextFrameAsync();
            if (!entry.IsOpen) await EquipmentButton(keyboard, Key.E);
            await Awaitable.WaitForSecondsAsync(.6f);
            Check(entry.IsOpen, $"tower approach opens the door (locked={entry.IsLocked}, obstruction={entry.Obstruction})");
            walker.enabled = true;
            try
            {
                InputState.Change(keyboard, new KeyboardState(Key.W), InputUpdateType.Dynamic);
                gateDeadline = Time.time + 5f;
                while (!GateInterception.Defending && Time.time < gateDeadline) await Awaitable.NextFrameAsync();
                Check(GateInterception.Defending, "walking out starts the live gate defense");
            }
            finally { InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic); }
            await ReachScene("Act5", 40f);
            await VerifyEnding(keyboard);
        }

        static LogbookPickup PagePickup(string id) =>
            Object.FindObjectsByType<LogbookPickup>().Single(pickup =>
                ((LogbookPage)new SerializedObject(pickup).FindProperty("page").objectReferenceValue).id == id);

        static async Awaitable PhotoFraming(Keyboard keyboard)
        {
            await Load("Act4");
            var photo = Object.FindAnyObjectByType<FamilyPhoto>();
            typeof(FamilyPhoto).GetField("available", Private).SetValue(photo, true);
            var portrait = Object.FindObjectsByType<MeshRenderer>().First(renderer =>
                renderer.sharedMaterial && renderer.sharedMaterial.name == "FramedFamilyPhoto" &&
                Vector3.Distance(renderer.bounds.center, photo.transform.position) < .1f);
            var view = Object.FindAnyObjectByType<FirstPersonController>().GetComponentInChildren<Camera>();
            await Press(keyboard, photo, 1.72f, "Act4-family-photo-repaired", () =>
            {
                Check(portrait.bounds.IntersectRay(new Ray(view.transform.position, view.transform.forward)) &&
                    Vector3.Distance(view.transform.position, portrait.bounds.center) < .75f,
                    "the inspection camera centers the existing portrait");
            });
        }

        static string ReaderBody(LogbookReaderUI reader) =>
            ((Text)new SerializedObject(reader).FindProperty("bodyLabel").objectReferenceValue).text;

        static async Awaitable CloseReader(Keyboard keyboard, LogbookReaderUI reader)
        {
            await Awaitable.WaitForSecondsAsync(.24f);
            await EquipmentButton(keyboard, Key.Escape);
            Check(!reader.IsOpen, "Escape closes the evidence reader");
        }

        static async Awaitable ReadPage(Keyboard keyboard, LogbookReaderUI reader, string id, bool close = true)
        {
            var pickup = PagePickup(id);
            var page = (LogbookPage)new SerializedObject(pickup).FindProperty("page").objectReferenceValue;
            if (GripAudit && id == "crane-final-entry")
                await Press(keyboard, pickup, .17f, "Grip-Act4-diary", () =>
                    SampleGrip(pickup.transform.TransformPoint(Vector3.up * .5f), "diary reach"));
            else await Press(keyboard, pickup);
            Check(reader.IsOpen, $"{id} opens the reader");
            var label = (Text)new SerializedObject(reader).FindProperty("bodyLabel").objectReferenceValue;
            var reconstructed = new System.Text.StringBuilder();
            int pages = 0;
            do
            {
                if (pages++ > 0) await EquipmentButton(keyboard, Key.PageDown);
                Canvas.ForceUpdateCanvases();
                var rect = label.rectTransform.rect;
                var generated = label.cachedTextGenerator;
                Check(label.text.Length > 0 && generated.Populate(label.text, label.GetGenerationSettings(rect.size)) &&
                    generated.characterCountVisible >= label.text.TrimEnd().Length &&
                    generated.verts.All(v => v.position.y / label.pixelsPerUnit >= rect.yMin - 2f &&
                                             v.position.y / label.pixelsPerUnit <= rect.yMax + 2f),
                    $"{id} page {pages} has no invisible text overflow");
                reconstructed.Append(label.text);
                Check(page.body.StartsWith(reconstructed.ToString(), StringComparison.Ordinal), $"{id} page order");
            } while (reconstructed.Length < page.body.Length);
            Check(reconstructed.ToString() == page.body, $"{id} displays the canonical authored body");
            while (--pages > 0) await EquipmentButton(keyboard, Key.PageUp);
            CaptureReader(reader, "Act4-" + id);
            if (close) await CloseReader(keyboard, reader);
        }

        static async Awaitable ReachScene(string scene, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < until)
                await Awaitable.NextFrameAsync();
            Check(SceneManager.GetActiveScene().name == scene, $"normal campaign transition reaches {scene}");
            await Awaitable.NextFrameAsync();
        }

        static async Awaitable VerifyEnding(Keyboard keyboard)
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var courtyard = Object.FindObjectsByType<RoomTrigger>().Single(volume =>
                volume.RoomId == "courtyard");
            MovePlayer(player, courtyard.GetComponent<Collider>().bounds.center);
            await Awaitable.WaitForSecondsAsync(.35f);
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var state = Object.FindAnyObjectByType<GameStateMachine>();
            var health = player.GetComponent<PlayerHealthState>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            var figures = Object.FindAnyObjectByType<DrownedManager>();
            player.enabled = false;
            Aim(crank);
            await Awaitable.NextFrameAsync();
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            float until = Time.time + 170f;
            bool cranking = true;
            int mostFiguresAtDoor = 0;
            int figureAdvances = 0;
            float pressure = 0f;
            void Advance(FigureAdvancedEvent _) => figureAdvances++;
            void Pressure(float current) => pressure = Mathf.Max(pressure, current);
            GameEvents.FigureAdvanced += Advance;
            GameEvents.DrownedPressureChanged += Pressure;
            try
            {
                while (state.Current != GameState.Dawn && !health.IsCaught && Time.time < until)
                {
                    player.Stamina.Tick(false, Time.deltaTime);
                    mostFiguresAtDoor = Mathf.Max(mostFiguresAtDoor, figures.FiguresAtDoor);
                    if (cranking && player.Stamina.Normalized < .20f && lamp.Charge > .79f)
                    {
                        cranking = false;
                        InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                    }
                    else if (!cranking && (player.Stamina.Normalized > .65f || lamp.Charge < .62f))
                    {
                        cranking = true;
                        InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
                    }
                    await Awaitable.NextFrameAsync();
                }
            }
            finally
            {
                GameEvents.FigureAdvanced -= Advance;
                GameEvents.DrownedPressureChanged -= Pressure;
            }
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            Debug.Log($"MINIGAME FINALE live Drowned advanced {figureAdvances} times, peak pressure {pressure:F2}, peak at door {mostFiguresAtDoor}");
            Check(state.Current == GameState.Dawn && !health.IsCaught,
                $"actual courtyard and crank input reach dawn (state {state.Current}, caught {health.IsCaught}, charge {Object.FindAnyObjectByType<LampController>().Charge:F2})");
            var shore = Object.FindAnyObjectByType<ShorelineEnding>();
            if (FinalUiPlaybackCapture.Enabled) CaptureOverlook("sunrise", player, shore.transform.position + Vector3.up);
            MovePlayer(player, shore.GetComponent<Collider>().bounds.center);
            var boat = Object.FindAnyObjectByType<BoatEnding>();
            until = Time.time + 65f;
            bool kneelCaptured = false;
            bool sinkCaptured = false;
            var crane = (Transform)new SerializedObject(shore).FindProperty("crane").objectReferenceValue;
            float shoreStarted = Time.time;
            while (boat.Prompt == null && Time.time < until)
            {
                if (FinalUiPlaybackCapture.Enabled && crane && !kneelCaptured && Time.time - shoreStarted >= 2.5f)
                {
                    CaptureOverlook("crane-kneel", player, crane.position + Vector3.up, 2.65f, crane.forward);
                    kneelCaptured = true;
                }
                if (FinalUiPlaybackCapture.Enabled && crane && !sinkCaptured && Time.time - shoreStarted >= 6.0f)
                {
                    CaptureOverlook("crane-sinking", player, crane.position + Vector3.up, 2.65f, crane.forward);
                    sinkCaptured = true;
                }
                await Awaitable.NextFrameAsync();
            }
            Check(boat.Prompt != null, "shoreline farewell unlocks the morning ferry");
            await Press(keyboard, boat);
            var reader = Object.FindAnyObjectByType<LogbookReaderUI>();
            until = Time.time + 90f;
            bool departureCaptured = false;
            while (!reader.IsOpen && Time.time < until)
            {
                if (FinalUiPlaybackCapture.Enabled && !departureCaptured && player.transform.parent)
                {
                    FinalUiPlaybackCapture.Save("morning-departure");
                    departureCaptured = true;
                }
                await Awaitable.NextFrameAsync();
            }
            Check(reader.IsOpen && ReaderBody(reader).Contains("Daniel Hale") && ReaderBody(reader).Contains("Elias Ward"),
                "departure shows Daniel's entry and the next keeper");
            Check(reader.GetComponentsInChildren<RectTransform>().Any(rect => rect.name == "Crossed-out keeper" &&
                rect.rect.width > 10f && rect.rect.height > 0f), "final ledger draws a visible strike-through");
            if (FinalUiPlaybackCapture.Enabled) FinalUiPlaybackCapture.Save("final-ledger");
            else CaptureReader(reader, "Act5-final-ledger");
            await CloseReader(keyboard, reader);
            Check(state.Current == GameState.Ending, "closing the real ledger triggers the canonical ending");
            var ending = Object.FindAnyObjectByType<EndingUI>();
            var credits = (Text)new SerializedObject(ending).FindProperty("credits").objectReferenceValue;
            Check(credits && !string.IsNullOrWhiteSpace(credits.text), "existing credits are populated");
            if (!FinalUiPlaybackCapture.Enabled) return;
            var returnButton = Object.FindObjectsByType<Button>(FindObjectsInactive.Include)
                .FirstOrDefault(button => button.name == "Return to Main Menu");
            Check(returnButton, "credits return control is authored");
            float creditsDeadline = Time.realtimeSinceStartup + 8f;
            while (!returnButton.gameObject.activeInHierarchy && Time.realtimeSinceStartup < creditsDeadline)
                await Awaitable.NextFrameAsync();
            Check(returnButton.gameObject.activeInHierarchy && returnButton.interactable, "credits expose Main Menu");
            FinalUiPlaybackCapture.Save("ending-credits");
            returnButton.onClick.Invoke();
            await ReachScene("MainMenu", 20f);
            Check(!Object.FindAnyObjectByType<StudioIntroduction>(), "credits return without replaying the studio introduction");
        }

        static async Awaitable LiveFinalePressure(Keyboard keyboard)
        {
            await Load("Act5");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var courtyard = Object.FindObjectsByType<RoomTrigger>().Single(volume => volume.RoomId == "courtyard");
            var lamp = Object.FindAnyObjectByType<LampController>();
            var crank = Object.FindAnyObjectByType<CrankStation>();
            int advances = 0;
            void Advance(FigureAdvancedEvent _) => advances++;
            GameEvents.FigureAdvanced += Advance;
            try
            {
                MovePlayer(player, courtyard.GetComponent<Collider>().bounds.center);
                await Awaitable.WaitForSecondsAsync(.35f);
                float deadline = Time.time + 4f;
                while (advances == 0 && Time.time < deadline) await Awaitable.NextFrameAsync();
                Check(advances > 0, "live unobserved Drowned advance after entering the courtyard with weak light");
                float before = lamp.Charge;
                await Press(keyboard, crank, 3.2f);
                Check(lamp.Charge > before + .1f && !player.GetComponent<PlayerHealthState>().IsCaught,
                    "the real crank recovers light after the live advance");
                Debug.Log($"MINIGAME DROWNED PASS {advances} live advances before or during beacon recovery");
            }
            finally { GameEvents.FigureAdvanced -= Advance; }
        }

        static void CaptureReader(LogbookReaderUI reader, string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            var canvas = reader.GetComponent<Canvas>();
            if (!canvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) return;
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var camera = player.GetComponentInChildren<Camera>();
            var previous = canvas.worldCamera;
            float previousDistance = canvas.planeDistance;
            try
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = camera.nearClipPlane + .025f;
                Canvas.ForceUpdateCanvases();
                Capture(name);
            }
            finally
            {
                canvas.planeDistance = previousDistance;
                canvas.worldCamera = previous;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
        }

        static void MovePlayer(FirstPersonController player, Vector3 position)
        {
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = position;
            capsule.enabled = true;
            Physics.SyncTransforms();
        }

        static async Awaitable LiveCrankCatch(Keyboard keyboard, bool usePopup = false)
        {
            await Load("Act3");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var health = player.GetComponent<PlayerHealthState>();
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var generator = Object.FindAnyObjectByType<Generator>();
            var crane = Object.FindAnyObjectByType<StalkerAI>();
            var agent = crane.GetComponent<NavMeshAgent>();
            Check(agent.isOnNavMesh, "the authored Act 3 Crane starts on the baked NavMesh");
            float until = Time.time + 14f;
            while (!generator.IsDead && Time.time < until) await Awaitable.NextFrameAsync();
            Check(generator.IsDead && Object.FindAnyObjectByType<LampController>().ChargeMode, "the generator fails through the real storm sequence");

            player.enabled = false;
            MovePlayer(player, new Vector3(-.79f, 26.58f, -2.66f));
            var view = player.GetComponentInChildren<Camera>();
            view.transform.LookAt(crank.GetComponent<BoxCollider>().bounds.center);
            await Awaitable.NextFrameAsync();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            float startingDistance = Vector3.Distance(crane.transform.position, player.transform.position);
            float startHeight = crane.transform.position.y;
            float highestPoint = startHeight;
            bool routedCrank = false, heardCrank = false;
            bool followedPath = false;
            bool caughtByCrane = false;
            float catchSeparation = float.PositiveInfinity;
            float contactDistance = new SerializedObject(crane).FindProperty("armReach").floatValue;
            Check(startingDistance > contactDistance && startHeight < player.transform.position.y - contactDistance,
                "Crane starts on a different elevation outside catch range");
            var crankSource = crank.gameObject;
            void Routed(NoiseEmittedEvent noise) { if (noise.Source == crankSource && noise.PlayerAction) routedCrank = true; }
            void Heard(NoiseEmittedEvent noise) { if (noise.Source == crankSource && noise.PlayerAction) heardCrank = true; }
            float priorHp=health.CurrentHealth;
            void Impact(float hp,float max)
            {
                if (hp >= priorHp) return;
                if (!usePopup) Check(priorHp-hp <= 40, "one contact is bounded by heavy damage");
                priorHp=hp;
                caughtByCrane = hp<=0;
                catchSeparation = Vector3.Distance(crane.transform.position, player.transform.position);
            }
            GameEvents.NoiseHeard += Routed;
            GameEvents.NoiseRegistered += Heard;
            health.HealthChanged += Impact;
            try
            {
                if (usePopup)
                {
                    Interactor.PhysicalValidationMode = false;
                    await Press(keyboard, crank, .12f);
                    await StartPowerRush(keyboard);
                    Check(Interactor.EditorDeviceInterfaceOpen && player.InteractionBlocked,
                        "ordinary Interact opens the campaign crank panel and claims input");
                }
                float stamina = player.Stamina.Current;
                InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
                until = Time.time + 32f;
                while (!health.IsCaught && Time.time < until)
                {
                    player.Stamina.Tick(false, Time.deltaTime);
                    highestPoint = Mathf.Max(highestPoint, crane.transform.position.y);
                    followedPath |= routedCrank && agent.hasPath && agent.velocity.sqrMagnitude > .01f &&
                        crane.CurrentState is StalkerAI.StalkerState.Climb or StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.Investigate;
                    await Awaitable.NextFrameAsync();
                }
                Check(routedCrank && followedPath, $"live crank emits while Crane navigates (state {crane.StateName}, initial separation {startingDistance:F1} m)");
                Check(player.Stamina.Current < stamina, "cranking under live threat spends actual stamina");
                Check(!health.IsCaught && highestPoint > startHeight + 1f,
                    $"the lower stair approach stays out of contact while Crane climbs from {startHeight:F2} to {highestPoint:F2} m");
                if (usePopup)
                {
                    // The regular case verifies agent contact. This case isolates the modal's response
                    // around the same CatchSequence and Retry path after live crank and navigation.
                    health.TakeDamage(health.MaxHealth,false,crane.transform);
                }
                else
                {
                    // The lower stairs can be outside the crank radius. Test actual hearing on the deck.
                    Vector3 nearby = crank.transform.position + Vector3.left * 1.8f;
                    Check(NavMesh.SamplePosition(nearby, out var deck, 3f, filter) &&
                        agent.Warp(deck.position), "Crane is within hearing range on the lantern deck");
                    heardCrank = false;
                    until = Time.time + 4f;
                    while (!heardCrank && !health.IsCaught && Time.time < until)
                        await Awaitable.NextFrameAsync();
                    Check(heardCrank, "Crane registers the nearby crank through the AI hearing path");
                    Vector3 besidePlayer = player.transform.position + Vector3.right * 1.05f;
                    Check(NavMesh.SamplePosition(besidePlayer, out var approach, .25f, filter) &&
                        agent.Warp(approach.position), "positive catch fixture stages Crane next to Daniel on the lantern deck");
                }
                // Hearing a crank starts investigation. Time that approach separately
                // from the repeated, bounded hits needed to deplete a full health bar.
                if (!usePopup)
                {
                    until = Time.time + 15f;
                    while (float.IsPositiveInfinity(catchSeparation) && Time.time < until)
                        await Awaitable.NextFrameAsync();
                    Check(catchSeparation <= contactDistance, "first strike lands in physical reach after the search");
                    Debug.Log($"MINIGAME THREAT first strike at {catchSeparation:F2} m, health {health.CurrentHealth:F1}");
                }
                until = Time.time + (usePopup ? 22f : 18f);
                while (!health.IsCaught && Time.time < until) await Awaitable.NextFrameAsync();
                Check(health.IsCaught && (usePopup || caughtByCrane),
                    usePopup ? "the staged fatal hit enters the real CatchSequence" :
                        "existing Crane AI catches Daniel during the held action");
                if (!usePopup)
                    Check(catchSeparation <= contactDistance,
                        $"stair pursuit reaches physical contact before the catch ({catchSeparation:F2} m, limit {contactDistance:F2} m)");
                Check(crank.Speed <= 1f, "crank stays within its configured speed bound");
                if (usePopup)
                {
                    await Awaitable.NextFrameAsync();
                    Check(!Interactor.EditorDeviceInterfaceOpen, "live catch closes the device panel");
                }
                if (usePopup)
                    Debug.Log($"MINIGAME THREAT PASS active popup preserves live crank noise and pursuit through {highestPoint:F2} m. Staged CatchSequence closes it.");
                else
                    Debug.Log($"MINIGAME THREAT PASS lower stair pursuit rises from {startHeight:F2} to {highestPoint:F2} m without a catch. " +
                              $"The separate lantern-deck contact catches at {catchSeparation:F2} m.");
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                var death = DeathScreenUI.EnsureInstance();
                var retry = (Button)new SerializedObject(death).FindProperty("retryButton").objectReferenceValue;
                until = Time.realtimeSinceStartup + 10f;
                while (!retry.isActiveAndEnabled && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
                Check(retry.isActiveAndEnabled, "actual catch opens Retry");
                retry.onClick.Invoke();
                until = Time.realtimeSinceStartup + 18f;
                while (health && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
                var restored = Object.FindAnyObjectByType<PlayerHealthState>();
                Check(restored && !restored.IsCaught && !restored.GetComponent<FirstPersonController>().InteractionBlocked,
                    "Retry reloads the committed checkpoint with player control recovered");
                var storm = Object.FindAnyObjectByType<StormEndCondition>();
                Check(storm && (bool)typeof(StormEndCondition).GetField("active", Private).GetValue(storm),
                    "Retry re-arms the storm objective from the generator checkpoint");
                var retryCrank = Object.FindAnyObjectByType<CrankStation>();
                if (usePopup)
                {
                    await Press(keyboard, retryCrank, .12f);
                    await StartPowerRush(keyboard);
                    Check(Interactor.EditorDeviceInterfaceOpen, "Retry can open a fresh crank panel");
                    InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
                    await Awaitable.WaitForSecondsAsync(4.0f);
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                    float releaseAt = Time.realtimeSinceStartup + 1f;
                    while (Interactor.EditorDeviceInterfaceOpen && Time.realtimeSinceStartup < releaseAt)
                        await Awaitable.NextFrameAsync();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    Check(!Interactor.EditorDeviceInterfaceOpen, "normal Escape closes the post-Retry panel");
                    await Awaitable.NextFrameAsync();
                    Check(Time.timeScale > 0f, "leaving the crank must not pause the campaign on the same Escape");
                    Check(!restored.GetComponent<FirstPersonController>().InteractionBlocked,
                        "the restored player relinquishes the popup control lease");
                }
                else await Press(keyboard, retryCrank, 4.0f);
                Check((float)typeof(StormEndCondition).GetField("total", Private).GetValue(storm) > 0f,
                    "healthy-light time resumes from real crank input after Retry");
            }
            finally
            {
                Interactor.PhysicalValidationMode = true;
                GameEvents.NoiseHeard -= Routed;
                GameEvents.NoiseRegistered -= Heard;
                health.HealthChanged -= Impact;
            }
        }

        static async Awaitable StartPowerRush(Keyboard keyboard)
        {
            await Awaitable.WaitForSecondsAsync(.55f);
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            await Awaitable.WaitForSecondsAsync(.12f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Awaitable.NextFrameAsync();
        }

        static async Awaitable GeneratorRestart(Keyboard keyboard)
        {
            await Load("Act3");
            var generator = Object.FindAnyObjectByType<Generator>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            Check(generator && lamp && generator.Prompt == "Inspect generator", "the generator can be inspected before failure");
            await Press(keyboard, generator);
            float until = Time.time + 14f;
            while (generator.Prompt != "Try generator restart" && Time.time < until) await Awaitable.NextFrameAsync();
            Check(generator.Prompt == "Try generator restart" && lamp.ChargeMode, "only the emergency dynamo powers the beacon after failure");
            int attempts = 0;
            int explanations = 0;
            int commits = 0;
            void Noise(NoiseEmittedEvent e) { if (e.Source == generator.gameObject) attempts++; }
            void Dialogue(DialogueLine line) { if (line.text.Contains("Back to the emergency crank")) explanations++; }
            void Beat(StoryBeatTriggeredEvent e) { if (e.Id == "A3-B05") commits++; }
            GameEvents.NoiseEmitted += Noise;
            GameEvents.DialogueRequested += Dialogue;
            GameEvents.StoryBeatTriggered += Beat;
            try
            {
                await Press(keyboard, generator, capture: FinalUiPlaybackCapture.Enabled ? "Act3-generator" : null);
                Check((bool)typeof(Generator).GetField("failureReported", Private).GetValue(generator) && lamp.ChargeMode &&
                    attempts == 1 && explanations == 1 && commits == 1,
                    "one flooded starter attempt emits one noise, explanation and story commit");
                await Press(keyboard, generator);
                Check((bool)typeof(Generator).GetField("failureReported", Private).GetValue(generator) && lamp.ChargeMode &&
                    !Interactor.EditorDeviceInterfaceOpen && attempts == 1 && explanations == 1 && commits == 1,
                    $"rechecking the exhausted starter cannot repeat its action (noise {attempts}, guidance {explanations}, commits {commits})");
            }
            finally
            {
                GameEvents.NoiseEmitted -= Noise;
                GameEvents.DialogueRequested -= Dialogue;
                GameEvents.StoryBeatTriggered -= Beat;
            }
        }

        static async Awaitable StormTimer(Keyboard keyboard)
        {
            await Load("Act3");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var generator = Object.FindAnyObjectByType<Generator>();
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            var timer = Object.FindAnyObjectByType<StormEndCondition>();
            var healthy = typeof(StormEndCondition).GetField("total", Private);
            var beats = new System.Collections.Generic.HashSet<string>();
            float healthyAtCompletion = 0f;
            void Beat(StoryBeatTriggeredEvent e)
            {
                beats.Add(e.Id);
                if (e.Id == "A3-B09") healthyAtCompletion = (float)healthy.GetValue(timer);
            }
            GameEvents.StoryBeatTriggered += Beat;
            try
            {
                // The separate live catch case covers Crane. This case isolates the authored timed light requirement.
                foreach (var stalker in Object.FindObjectsByType<StalkerAI>(FindObjectsInactive.Include))
                    stalker.enabled = false;
                float deadline = Time.time + 14f;
                while (!lamp.ChargeMode && Time.time < deadline) await Awaitable.NextFrameAsync();
                Check(generator.Prompt == "Try generator restart" && lamp.ChargeMode, "authored storm fails the generator");
                await Press(keyboard, crank);
                Check(beats.Contains("A3-B03"), "a real crank stroke commits first manual light");
                deadline = Time.time + 65f;
                while (!beats.Contains("A3-B04") && Time.time < deadline) await Awaitable.NextFrameAsync();
                Check(beats.Contains("A3-B04"), "the existing Drowned advance through the actual darkness gate");

                float start = Time.time;
                bool cranking = true;
                InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
                deadline = Time.time + 155f;
                while (!beats.Contains("A3-B09") && Time.time < deadline)
                {
                    player.Stamina.Tick(false, Time.deltaTime);
                    if (cranking && player.Stamina.Normalized < .20f && lamp.Charge > .79f)
                    {
                        cranking = false;
                        InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                    }
                    else if (!cranking && (player.Stamina.Normalized > .65f || lamp.Charge < .62f))
                    {
                        cranking = true;
                        InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
                    }
                    await Awaitable.NextFrameAsync();
                }
                Check(beats.Contains("A3-B09") && healthyAtCompletion >= 90f,
                    $"storm completion required the canonical healthy duration ({healthyAtCompletion:F2} seconds)");
                Debug.Log($"CAMPAIGN STORM TIMER PASS {healthyAtCompletion:F2} healthy seconds, {Time.time - start:F2} gameplay seconds since resumed cranking");
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                await ReachScene("Act4", 60f);
            }
            finally
            {
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                GameEvents.StoryBeatTriggered -= Beat;
            }
        }

        static async Awaitable LiveRefuel(Keyboard keyboard)
        {
            await Load("Act2");
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var lamp = Object.FindAnyObjectByType<LampController>();
            var fuel = Object.FindObjectsByType<FuelCan>().FirstOrDefault();
            Check(fuel, "ordinary Act 2 fuel can is available");
            await Press(keyboard, fuel);
            var inventory = player.GetComponent<Inventory>();
            Check(inventory.Contains("FuelCan"), "fuel came from the real pickup");

            // Enter the late-night encounter near the threshold and let the lamp trigger the normal beat.
            typeof(LampController).GetField("currentFuel", Private).SetValue(lamp, 30.05f);
            var hum = Object.FindAnyObjectByType<CellarHum>();
            var trail = Object.FindAnyObjectByType<WetFootprints>();
            MovePlayer(player, new Vector3(hum.transform.position.x, trail.transform.position.y, hum.transform.position.z));
            await Awaitable.WaitForSecondsAsync(.8f);
            await Press(keyboard, trail);
            var crane = Object.FindAnyObjectByType<StalkerAI>();
            Check(crane && crane.isActiveAndEnabled, "the real footprint inspection activates Crane");
            var agent = crane.GetComponent<NavMeshAgent>();
            var inlet = Object.FindAnyObjectByType<LanternInteract>();
            Aim(inlet);

            // Start an upper-landing encounter on the existing route without changing Crane's state.
            var path = new NavMeshPath();
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
            Check(NavMesh.SamplePosition(player.transform.position, out var playerNode, .8f, filter),
                "the actual refuel stance is beside the navigable upper landing");
            Vector3 approach = default;
            bool hasApproach = false;
            foreach (Vector3 side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                if (!NavMesh.SamplePosition(playerNode.position + side * 2.7f, out var node, .65f, filter) ||
                    Vector3.Distance(node.position, playerNode.position) < 1.8f ||
                    !NavMesh.CalculatePath(node.position, playerNode.position, filter, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                approach = node.position;
                hasApproach = true;
                break;
            }
            Check(hasApproach && agent.Warp(approach), "existing Crane can approach on the baked upper landing");
            await Awaitable.NextFrameAsync();
            float before = lamp.CurrentFuel;
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            float until = Time.time + 4f;
            bool threatened = false;
            while (!player.GetComponent<PlayerHealthState>().IsCaught && Time.time < until)
            {
                threatened |= crane.CurrentState is StalkerAI.StalkerState.Hunt or StalkerAI.StalkerState.Investigate;
                if (threatened && lamp.CurrentFuel > before + 1f) break;
                await Awaitable.NextFrameAsync();
            }
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            float released = lamp.CurrentFuel;
            await Awaitable.WaitForSecondsAsync(.25f);
            Check(threatened && released > before && lamp.CurrentFuel <= released + .01f && inventory.Contains("FuelCan"),
                "live threat and release stop a real partial pour without consuming the remaining can");
            player.enabled = true;
            Vector3 beforeEscape = player.transform.position;
            InputState.Change(keyboard, new KeyboardState(Key.S), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.35f);
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            Vector3 displacement = player.transform.position - beforeEscape;
            Check(!player.InteractionBlocked && Vector3.ProjectOnPlane(displacement, Vector3.up).magnitude > .15f,
                "real movement input steps away after releasing the pour");
        }

        static async Awaitable ReloadDevices(Keyboard keyboard)
        {
            await GeneratorRestart(keyboard);
            await Load("Act3");
            var generator = Object.FindAnyObjectByType<Generator>();
            Check((bool)typeof(Generator).GetField("failureReported", Private).GetValue(generator),
                "the flooded starter remembers its completed attempt");
            await RadioTuning(keyboard);
            await Load("Act4");
            var radio = Object.FindAnyObjectByType<RadioSignalTracker>();
            Check((bool)typeof(RadioSignalTracker).GetField("reported", Private).GetValue(radio),
                "the receiver restores the discovered signal");
        }

        static async Awaitable RadioTuning(Keyboard keyboard)
        {
            await Load("Act4");
            await TuneRadio(keyboard);
        }

        static async Awaitable MasterAudio()
        {
            var manager = GameSettingsManager.Instance;
            var mixer = Resources.Load<AudioMixer>("GameAudioMixer");
            Check(manager && mixer, "master settings and the production mixer are available");
            var options = manager.CurrentOptions;
            float original = options.volume;
            float originalMaster = options.masterVolume;
            try
            {
                options.volume = .65f;
                options.masterVolume = .75f;
                manager.ApplyAll(options);
                await Awaitable.NextFrameAsync();
                Check(mixer.GetFloat("MasterVolume", out float masterDb) &&
                    Mathf.Abs(masterDb - 20f * Mathf.Log10(.65f)) < .01f && Mathf.Approximately(AudioListener.volume, 1f),
                    $"master level goes through the live mixer ({masterDb:F2} dB, listener {AudioListener.volume:F2})");
            }
            finally
            {
                options.volume = original;
                options.masterVolume = originalMaster;
                manager.ApplyAll(options);
            }
        }

        static async Awaitable TuneRadio(Keyboard keyboard)
        {
            var tracker = Object.FindAnyObjectByType<RadioSignalTracker>();
            Check(tracker, "authored tracker is available");
            await Press(keyboard, tracker);
            Check(tracker.IsTuning, "E started the existing tracker");
            float start = tracker.Frequency;
            await Awaitable.WaitForSecondsAsync(.2f);
            Check(Mathf.Approximately(start, tracker.Frequency), "idle tuning remains at its current frequency");
            float target = new SerializedObject(tracker).FindProperty("targetFrequency").floatValue;
            Key tuningKey = start > target ? Key.Q : Key.T;
            bool recognized = false;
            void Signal(string value) { if (value == "signal-tuned") recognized = true; }
            GameEvents.StorySignal += Signal;
            try
            {
                float end = Time.time + 3f;
                while (!recognized && Time.time < end)
                {
                    InputState.Change(keyboard, new KeyboardState(tuningKey), InputUpdateType.Dynamic);
                    await Awaitable.NextFrameAsync();
                }
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                Check(Mathf.Abs(tracker.Frequency - target) < Mathf.Abs(start - target) && recognized,
                    $"live radio tuning start={start} end={tracker.Frequency} target={target} key={tuningKey}");
                if (GripAudit) SampleGrip(((IDanielInteractionPose)tracker).ViewmodelAnchor.position, "radio tuning knob");
                Capture("Act4-radio");
            }
            finally { GameEvents.StorySignal -= Signal; }
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position += Vector3.right * 6f;
            capsule.enabled = true;
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(!tracker.IsTuning, "walking away stops tuning");
        }

        static void CaptureOverlook(string name, FirstPersonController player, Vector3 target, float distance = 3.7f,
            Vector3 outward = default)
        {
            var camera = player.GetComponentInChildren<Camera>();
            var oldPosition = camera.transform.position;
            var oldRotation = camera.transform.rotation;
            var direction = Vector3.ProjectOnPlane(outward == Vector3.zero ? oldPosition - target : outward, Vector3.up).normalized;
            if (direction == Vector3.zero) direction = Vector3.back;
            camera.transform.position = target + direction * distance + Vector3.up * .6f;
            camera.transform.LookAt(target);
            try { FinalUiPlaybackCapture.Save(name, camera: camera); }
            finally { camera.transform.SetPositionAndRotation(oldPosition, oldRotation); }
        }

        static void Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (FinalUiPlaybackCapture.Enabled)
            {
                FinalUiPlaybackCapture.Save(name);
                return;
            }
            var interactor = Object.FindAnyObjectByType<Interactor>();
            var view = (Camera)typeof(Interactor).GetField("viewCamera", Private).GetValue(interactor);
            var rendering = view.GetUniversalAdditionalCameraData();
            var original = view.targetTexture;
            var originalShadows = rendering.renderShadows;
            var originalActive = RenderTexture.active;
            var target = new RenderTexture(720, 480, 24);
            var pixels = new Texture2D(720, 480, TextureFormat.RGB24, false);
            try
            {
                rendering.renderShadows = false;
                view.targetTexture = target;
                view.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 720, 480), 0, 0);
                string folder = Path.GetFullPath("evidence/mini-games");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                rendering.renderShadows = originalShadows;
                view.targetTexture = original;
                RenderTexture.active = originalActive;
                Object.Destroy(target);
                Object.Destroy(pixels);
            }
        }

        static async Awaitable Load(string scene)
        {
            await SceneManager.LoadSceneAsync(scene);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
        }

        static PhysicalControl Target(string name)
        {
            var go = GameObject.Find(name);
            Check(go && go.GetComponent<PhysicalControl>(), "missing authored control " + name);
            return go.GetComponent<PhysicalControl>();
        }

        internal static async Awaitable Press(Keyboard keyboard, MonoBehaviour target, float duration = .07f,
            string capture = null, Action inspect = null, bool fullCrankView = false, Func<Awaitable> measureHold = null, CinematicTake record = null)
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            player.enabled = false;
            Aim(target);
            if (record!=null) await record.Next(); else await Awaitable.NextFrameAsync();
            var interactor = player.GetComponent<Interactor>();
            var actual = typeof(Interactor).GetField("focusedInteractable", Private).GetValue(interactor);
            Check(ReferenceEquals(actual, target), $"focus drift at {target.name}: {actual}");
            var action = (InputAction)typeof(Interactor).GetField("interactAction", Private).GetValue(interactor);
            Check(action != null && action.enabled && interactor.enabled && !player.InteractionBlocked,
                $"input blocked at {target.name} (action={action?.enabled}, interactor={interactor.enabled}, player={player.InteractionBlocked})");
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            try
            {
                if (measureHold != null) await measureHold();
                else if (fullCrankView && target is CrankStation crank) await CheckCrankTurn(crank, duration);
                else await Awaitable.WaitForSecondsAsync(duration);
                Check(keyboard.eKey.isPressed, $"virtual E did not latch for {target.name}");
                if (capture != null) Capture(capture);
                inspect?.Invoke();
            }
            finally
            {
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            }
            if (record!=null) { await record.Next(); await record.Next(); }
            else await Awaitable.WaitForSecondsAsync(target is IReachInteraction ? .30f : .07f);
        }

        static async Awaitable SampleControl(Keyboard keyboard, MonoBehaviour target, string name)
        {
            if (GripAudit)
                await Press(keyboard, target, .25f, name, () =>
                    SampleGrip(((IDanielInteractionPose)target).ViewmodelAnchor.position, target.name));
            else await Press(keyboard, target);
        }

        static void SampleCrank(CrankStation crank)
        {
            if (!GripAudit) return;
            var station = new SerializedObject(crank);
            SampleGrip(((IDanielInteractionPose)crank).ViewmodelAnchor.position, "dynamo left grip");
            SampleGrip(((Transform)station.FindProperty("rightGrip").objectReferenceValue).position, "dynamo right grip", true);
        }

        static async Awaitable CheckCrankTurn(CrankStation crank, float duration)
        {
            float start = Time.time;
            float angle = crank.PresentationAngle;
            float turn = 0f;
            float nextSample = 45f;
            while (Time.time - start < duration)
            {
                await Awaitable.NextFrameAsync();
                float current = crank.PresentationAngle;
                turn += Mathf.Max(0f, Mathf.DeltaAngle(angle, current));
                angle = current;
                if (turn >= nextSample && nextSample <= 360f)
                {
                    if (nextSample == 45f) Capture($"Grip-{crank.gameObject.scene.name}-dynamo-turn");
                    SampleCrank(crank);
                    nextSample += 45f;
                }
            }
            Check(nextSample > 360f, $"live crank traverses the full orbit ({turn:F0} degrees)");
        }

        static Vector3 FocusContact()
        {
            var interactor = Object.FindAnyObjectByType<Interactor>();
            var surface = (Transform)typeof(Interactor).GetField("contactSurface", Private).GetValue(interactor);
            Vector3 contact = (Vector3)typeof(Interactor).GetField("localContact", Private).GetValue(interactor);
            Check(surface, "interaction has a visible world contact");
            return surface.TransformPoint(contact);
        }

        static SkinnedMeshRenderer ArmSkin(DanielViewmodel rig, bool right) =>
            (SkinnedMeshRenderer)new SerializedObject(rig).FindProperty(right ? "skin" : "leftSkin").objectReferenceValue;

        static void SampleGrip(Vector3 target, string label, bool right = false)
        {
            var rig = Object.FindAnyObjectByType<DanielViewmodel>();
            var skin = ArmSkin(rig, right);
            var camera = rig.GetComponentInParent<Camera>();
            var socket = right ? rig.RightHandSocket : rig.LeftHandSocket;
            var forearm = (Transform)new SerializedObject(rig).FindProperty(right ? "rightForearm" : "leftForearm").objectReferenceValue;
            var poses = rig.GetComponentInChildren<DanielHandPoses>();
            Vector3 contact = socket.position;
            if (poses && poses.TryGetContact(right, out var point))
            {
                Check(!skin.enabled, label + " has no duplicate arm");
                contact = point;
            }
            else Check(skin.enabled, label + " has a visible rig");
            Vector3 frame = camera.WorldToViewportPoint(contact);
            float gap = Vector3.Distance(contact, target);
            float sleeveSpan = Vector3.Distance(forearm.position, forearm.parent.position);
            bool dynamo = label.StartsWith("dynamo", StringComparison.Ordinal);
            Vector3 sleeveEdge = camera.WorldToViewportPoint(forearm.parent.position);
            bool connectedInFrame = !dynamo || sleeveEdge.z <= camera.nearClipPlane || sleeveEdge.y <= -.08f;
            Check(gap <= .09f && sleeveSpan < (dynamo ? .65f : .51f) && connectedInFrame &&
                frame.x is > .06f and < .94f && frame.y is > .06f and < .94f && frame.z > camera.nearClipPlane,
                $"{label} contact is visible and reaches the prop (gap {gap:F3}, sleeve {sleeveSpan:F3}, edge {sleeveEdge:F2}, viewport {frame:F2})");
            Debug.Log($"GRIP CONTACT PASS {label}: gap {gap:F3} m, sleeve {sleeveSpan:F3} m, viewport {frame:F2}");
        }

        static void CheckAxeGrip(DanielViewmodel rig, GameplayPropVisual visual, string pose)
        {
            Vector3 main = visual.Anchor("MainGrip").position;
            Vector3 support = visual.Anchor("SupportGrip").position;
            Vector3 haft = main - support;
            var serialized = new SerializedObject(rig);
            foreach (string side in new[] { "right", "left" })
            {
                var digits = serialized.FindProperty(side + "Digits");
                var index = (Transform)digits.GetArrayElementAtIndex(3).objectReferenceValue;
                var little = (Transform)digits.GetArrayElementAtIndex(12).objectReferenceValue;
                bool right = side == "right";
                Vector3 socket = (right ? rig.RightHandSocket : rig.LeftHandSocket).position;
                if (!right && pose=="ready")
                {
                    Check(Camera.main.WorldToViewportPoint(socket).y<0, "support hand is lowered at ready");
                    continue;
                }
                var poses = rig.GetComponentInChildren<DanielHandPoses>();
                Check(poses && poses.TryGetContact(right, out var centre) &&
                    Vector3.Distance(centre, socket) < .002f && !ArmSkin(rig, right).enabled,
                    $"the {side} rigid grip follows the socket without a duplicate arm in {pose}");
                float gap = Vector3.Distance(socket, right ? main : support);
                float angle = Vector3.Angle(little.position - index.position, haft);
                Check(gap <= .01f && angle <= 15f,
                    $"the {side} hand wraps across the haft in {pose} (gap {gap:F3} m, angle {angle:F1}°)");
                Debug.Log($"AXE GRIP PASS {pose}, {side}: {gap:F3} m from handle centre, {angle:F1}° across the haft");
            }
        }

        static async Awaitable CheckAxePickupMotion(Keyboard keyboard, DanielViewmodel rig, Pickup pickup, SkinnedMeshRenderer skin)
        {
            Aim(pickup);
            await Awaitable.NextFrameAsync();
            var digits = new SerializedObject(rig).FindProperty("leftDigits");
            var indexJoint = (Transform)digits.GetArrayElementAtIndex(4).objectReferenceValue;
            var contact = ((IDanielInteractionPose)pickup).ViewmodelAnchor;
            var worldAxe = pickup.GetComponentInChildren<GameplayPropVisual>().transform;
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.04f);
            Quaternion open = indexJoint.localRotation;
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.13f);
            Check(pickup.gameObject.activeSelf && Quaternion.Angle(open, indexJoint.localRotation) > 4f,
                "the pickup remains in place while Daniel closes his fingers");
            SampleGrip(contact.position, "axe pickup handle");
            Capture("Grip-Act2-axe-pickup");

            var remaining = typeof(DanielViewmodel).GetField("remaining", Private);
            float deadline = Time.time + .5f;
            while (pickup.gameObject.activeSelf && Time.time < deadline)
                await Awaitable.NextFrameAsync();
            Check(!pickup.gameObject.activeSelf && (float)remaining.GetValue(rig) > 0f && skin.enabled,
                "the hand starts retracting after the axe is collected");
            Check(worldAxe.parent == rig.LeftHandSocket,
                "the original world axe transfers to the left hand at contact");
            Check(Object.FindAnyObjectByType<Inventory>().Contains(CampaignAxeEquipment.ItemId),
                "rapid repeat input still commits the same axe");
            await Awaitable.WaitForSecondsAsync(.30f);
            Check(!worldAxe, "the carried pickup presentation is removed after pocketing");
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
        }

        static async Awaitable CancelAxePickupWhilePausing(Keyboard keyboard, FirstPersonController player, Pickup pickup)
        {
            await EquipmentButton(keyboard, Key.F);
            Check(player.FpvHands is { IsEquipped: true, IsOn: true },
                "the torch is equipped before testing an interrupted axe reach");
            Aim(pickup);
            await Awaitable.NextFrameAsync();
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            float priorScale = Time.timeScale;
            try
            {
                Time.timeScale = 0f;
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                Check(pickup.gameObject.activeSelf && !player.GetComponent<Inventory>().Contains(pickup.ItemId),
                    "pause before contact leaves the world axe and inventory unchanged");
            }
            finally
            {
                InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
                Time.timeScale = priorScale;
            }
            await Awaitable.WaitForSecondsAsync(1.1f);
            Check(player.FpvHands is { IsEquipped: true, IsOn: true },
                "the prior torch beam resumes after the cancelled grab");
            await EquipmentButton(keyboard, Key.F);
        }

        static async Awaitable CancelPickup(Keyboard keyboard, FirstPersonController player, Pickup pickup, SkinnedMeshRenderer skin)
        {
            player.enabled = false;
            Aim(pickup);
            await Awaitable.NextFrameAsync();
            var interactor = player.GetComponent<Interactor>();
            var pending = typeof(Interactor).GetField("pendingReach", Private);
            var view = player.GetComponentInChildren<Camera>();
            var precise = typeof(Interactor).GetMethod("RayFocus", Private);
            var forgiving = typeof(Interactor).GetMethod("FocusFrom", Private);
            Vector3 forward = view.transform.forward;
            bool edgeFound = false;
            for (int degrees = 2; degrees <= 52 && !edgeFound; degrees += 2)
            foreach (Vector3 axis in new[] { view.transform.up, -view.transform.up, view.transform.right, -view.transform.right })
            {
                var ray = new Ray(view.transform.position, Quaternion.AngleAxis(degrees, axis) * forward);
                if (precise.Invoke(interactor, new object[] { ray }) != null ||
                    !ReferenceEquals(forgiving.Invoke(interactor, new object[] { ray }), pickup)) continue;
                view.transform.rotation = Quaternion.LookRotation(ray.direction);
                edgeFound = true;
                break;
            }
            Check(edgeFound, "a slight miss gains valid pickup focus through clear aim tolerance");
            await Awaitable.NextFrameAsync();
            InputState.Change(keyboard, new KeyboardState(Key.E), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(ReferenceEquals(pending.GetValue(interactor), pickup) && skin.enabled && pickup.gameObject.activeSelf,
                "reach shows the hand and leaves the pickup present until contact");
            view.transform.Rotate(0, 150f, 0, Space.World);
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.35f);
            Check(pickup.gameObject.activeSelf && !player.GetComponent<Inventory>().Contains(pickup.ItemId) && !skin.enabled,
                "looking away cancels the grab without taking the item or trapping the hands");
        }

        internal static void Aim(MonoBehaviour target)
        {
            Physics.SyncTransforms();
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            var interactor = player.GetComponent<Interactor>();
            var view = (Camera)typeof(Interactor).GetField("viewCamera", Private).GetValue(interactor);
            var colliders = target.GetComponentsInChildren<Collider>();
            var project = typeof(Interactor).GetMethod("FocusFrom", Private);
            var capsule = player.GetComponent<CharacterController>();
            var anchor = GripAudit ? (target as IDanielInteractionPose)?.ViewmodelAnchor : null;
            var points = colliders.Select(hit => hit.bounds.center);
            if (anchor) points = new[] { anchor.position }.Concat(points);
            var directions = new[] { target.transform.forward, -target.transform.forward,
                target.transform.right, -target.transform.right, Vector3.forward, Vector3.back,
                Vector3.left, Vector3.right, Vector3.up + Vector3.forward,
                Vector3.up + Vector3.back, Vector3.up + Vector3.right, Vector3.up + Vector3.left };
            float[] distances = GripAudit ? new[] { .55f, .68f, .85f, 1.15f } : new[] { .55f, .85f, 1.15f };
            float eyeLift = .09f;
            if (GripAudit && target is CrankStation crank)
            {
                var front = (Vector3)typeof(CrankStation).GetProperty("GripFacing", Private).GetValue(crank);
                var pivot = (Transform)typeof(CrankStation).GetProperty("CrankPivot", Private).GetValue(crank);
                if (pivot) points = new[] { pivot.position }.Concat(points);
                Vector3 side = Vector3.Cross(front, Vector3.up);
                directions = new[] { front, front + side * .45f, front - side * .45f, front + Vector3.up * .30f };
                distances = new[] { .80f, .86f, .76f, .70f, .92f, 1.10f };
                eyeLift = 0f;
            }
            else if (GripAudit && target is LogbookPickup)
            {
                points = new[] { target.transform.TransformPoint(Vector3.up * .5f) }.Concat(points);
                directions = new[] { Vector3.up + Vector3.back, Vector3.up + Vector3.forward,
                    Vector3.up + Vector3.right, Vector3.up + Vector3.left }.Concat(directions).ToArray();
            }
            foreach (var point in points)
            foreach (var direction in directions)
            foreach (float distance in distances)
            {
                var position = point + direction.normalized * distance + Vector3.up * eyeLift;
                var rotation = Quaternion.LookRotation(point - position);
                if (!ReferenceEquals(project.Invoke(interactor, new object[] { new Ray(position, rotation * Vector3.forward) }), target)) continue;
                capsule.enabled = false;
                player.transform.position += position - view.transform.position;
                player.transform.rotation = Quaternion.Euler(0, rotation.eulerAngles.y, 0);
                player.transform.position += position - view.transform.position;
                view.transform.rotation = rotation;
                typeof(FirstPersonController).GetField("pitch", Private)?.SetValue(player, Mathf.DeltaAngle(0, rotation.eulerAngles.x));
                capsule.enabled = true;
                Physics.SyncTransforms();
                return;
            }
            throw new InvalidOperationException("No usable authored interaction ray for " + target.name);
        }

        static void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException(name);
        }
    }
}
