using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class FinalUiCinematicValidation
    {
        const string Session = "TheLightHouse.FinalUiCinematicQA";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly (int width, int height)[] Sizes =
            { (1280, 720), (1920, 1080), (2560, 1440), (1920, 1200), (3440, 1440) };

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += OnPlay;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Cinematic UI QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Use a project copy with a Cinematic UI QA product name.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void OnPlay(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                int result = SessionState.GetInt(Session + ".Exit", -1);
                SessionState.EraseInt(Session + ".Exit");
                if (result >= 0) EditorApplication.delayCall += () => EditorApplication.Exit(result);
                return;
            }
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var input = InputSystem.settings;
            var previousInput = input.editorInputBehaviorInPlayMode;
            var previousBackground = input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            int exit = 0;
            try
            {
                string selection = Environment.GetEnvironmentVariable("LIGHTHOUSE_FINAL_UI_CHECK");
                if (selection == "title-cards")
                {
                    for (int act = 1; act <= 5; act++)
                    {
                        await Load($"Act{act}");
                        await Realtime(.72f);
                        string name = act == 1 ? "act1-title-ferry" : $"act{act}-title";
                        var heading = GameObject.Find("Act title")?.GetComponent<TMPro.TMP_Text>();
                        Check(heading && heading.text.Contains("ACT "), $"Act {act} draws the authored title");
                        FinalUiPlaybackCapture.Save(name, uiDistance: 1f);
                    }
                    Debug.Log("FINAL UI TITLE CARD FIXTURE PASSED");
                    return;
                }
                if (selection == "pause-layout")
                {
                    await Load("Act1");
                    Find<Boatman>().gameObject.SetActive(false);
                    Find<PauseMenu>().Pause();
                    await Realtime(.4f);
                    foreach (var (width, height) in Sizes)
                        FinalUiPlaybackCapture.Save($"pause-{width}x{height}", width, height, uiDistance: 1f);
                    Debug.Log("FINAL UI PAUSE LAYOUT FIXTURE PASSED");
                    return;
                }
                if (selection == "ending")
                {
                    await Load("Act5");
                    await VerifyLedgerAfterDepartureSkip(keyboard);
                    Debug.Log("FINAL UI ENDING FIXTURE PASSED");
                    return;
                }
                if (selection == "gameplay")
                    await Until(() => !Find<StudioIntroduction>(), "studio card completes naturally");
                else await MenuAndDisplay(keyboard);
                if (selection == "menu")
                {
                    Debug.Log("FINAL UI MENU FIXTURE PASSED");
                    return;
                }

                var flow = Find<ActFlowController>();
                flow.StartNew();
                await Until(() => Find<LoadingScreenUI>() &&
                    GameObject.Find("Loading overlay"), "New Game uses the campaign loading overlay");
                FinalUiPlaybackCapture.Save("loading");
                await Until(() => SceneManager.GetActiveScene().name == "Act1" && Find<Boatman>(), "actual arrival scene loads");
                var fade = GameObject.Find("Loading overlay")?.GetComponent<CanvasGroup>();
                if (fade)
                {
                    await Until(() => fade && fade.alpha < .7f && fade.alpha > .02f, "loading dissolves over live Act 1 geometry");
                    FinalUiPlaybackCapture.Save("loading-dissolve");
                }
                var boatman = Find<Boatman>();
                await Until(() => !GameObject.Find("Loading overlay"), "loading releases the ferry picture");
                FinalUiPlaybackCapture.Save("act1-title-ferry");
                await Until(() => Find<SubtitleUI>() && Find<SubtitleUI>().Busy, "ferry dialogue begins after the approach");
                string warning = null;
                void Heard(DialogueLine line)
                {
                    if (line.text.Contains("hear singing")) warning = line.text;
                }
                GameEvents.DialogueRequested += Heard;
                try
                {
                    await KeyPress(keyboard, Key.Space);
                    await Until(() => warning != null, "Boatman speaks the canonical warning");
                    Check(warning == "Light the lamp before dark. And if you hear singing—don't answer it.", "warning wording matches the canon");
                    await Realtime(.2f);
                    FinalUiPlaybackCapture.Save("opening-warning");
                    Check(PrivateFlag(boatman, "IsPresenting"), "arrival is still running before Skip");
                    await HoldSkip(keyboard);
                    await Until(() => !PrivateFlag(boatman, "IsPresenting") && Find<FirstPersonController>().MovementEnabled,
                        "whole-arrival skip hands control back", 3f);
                }
                finally { GameEvents.DialogueRequested -= Heard; }

                var pause = Find<PauseMenu>();
                Check(pause && pause.isActiveAndEnabled, "the gameplay pause controller is ready");
                await KeyPress(keyboard, Key.Escape);
                await Until(() => Time.timeScale == 0f, "Escape opens Pause in gameplay", 3f);
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                foreach (var (width, height) in Sizes)
                    FinalUiPlaybackCapture.Save($"pause-{width}x{height}", width, height);
                pause.OpenJournal();
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                var journal = Find<JournalUI>();
                Check(journal && journal.IsOpen, "pause inventory opens");
                var player = Find<FirstPersonController>();
                var inventory = player.GetComponent<Inventory>();
                Check(inventory.Contains("torch"), "new game has the existing pocket torch item");
                await ClickNamed("Pocket torch");
                Check(FindObjects<RawImage>().Any(image => image.texture && image.name == "Production item icon"), "inventory shows its production torch render");
                await ClickNamed("Equip");
                await Until(() => player.FpvHands.IsEquipped && !player.FpvHands.IsTransitioning, "inventory equips the existing torch while paused");
                foreach (var (width, height) in Sizes)
                    FinalUiPlaybackCapture.Save($"inventory-{width}x{height}", width, height);
                await ClickNamed("Equip"); // Button identity is stable while its label changes to Holster.
                await Until(() => !player.FpvHands.IsEquipped && !player.FpvHands.IsTransitioning, "inventory holsters through the same torch controller");
                journal.SelectPages();
                FinalUiPlaybackCapture.Save("journal");
                journal.Close();
                pause.Resume();
                await Awaitable.NextFrameAsync();
                Check(Time.timeScale > 0f && !player.InteractionBlocked, "closing UI and resuming restores first-person input");

                var fuse = GameObject.Find("Fuse box latch")?.GetComponent<PhysicalControl>();
                await Focus(fuse);
                FinalUiPlaybackCapture.Save("auxiliary-circuit");
                await Load("Act2");
                await Realtime(.60f);
                FinalUiPlaybackCapture.Save("act2-title");
                var reserve = GameObject.Find("Test shackle")?.GetComponent<PhysicalControl>();
                await Focus(reserve);
                FinalUiPlaybackCapture.Save("reserve-cabinet");
                await VerifyAxe();

                await Load("Act3");
                await Realtime(.60f);
                FinalUiPlaybackCapture.Save("act3-title");
                await Load("Act4");
                await Realtime(.60f);
                FinalUiPlaybackCapture.Save("act4-title");
                var act4Journal = Find<LogbookJournal>();
                act4Journal.Restore(new[] { "marguerite-wreck", "lighthouse-leash", "keeper-selection" });
                var evidence = Find<JournalUI>();
                evidence.Open(JournalUI.Tab.Pages);
                await Realtime(.2f);
                FinalUiPlaybackCapture.Save("journal-collected-evidence");
                evidence.Close();
                await Photograph(keyboard);
                await Load("Act5");
                await Realtime(.60f);
                FinalUiPlaybackCapture.Save("act5-title");
                await SkipShoreline(keyboard);
                Debug.Log("FINAL UI AND CINEMATIC FIXTURE PASSED");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                exit = 1;
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                input.editorInputBehaviorInPlayMode = previousInput;
                input.backgroundBehavior = previousBackground;
                Time.timeScale = 1f;
                if (Application.isBatchMode) SessionState.SetInt(Session + ".Exit", exit);
                EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable MenuAndDisplay(Keyboard keyboard)
        {
        await Until(() => Find<StudioIntroduction>(), "studio intro appears over the title");
        await Realtime(.55f);
        FinalUiPlaybackCapture.Save("studio");
        await KeyPress(keyboard, Key.Escape);
        await Until(() => !Find<StudioIntroduction>(), "Escape skips the intro");
        Check(EventSystem.current && EventSystem.current.currentSelectedGameObject, "title selection restores after skip");
        foreach (var (width, height) in Sizes)
            FinalUiPlaybackCapture.Save($"title-{width}x{height}", width, height);

        var menu = Find<MainMenu>();
        menu.ShowChapterSelect();
        FinalUiPlaybackCapture.Save("chapters");
        foreach (var chapter in Object.FindObjectsByType<ChapterSelectUI>()) chapter.Close();
        menu.ShowLoadGame();
        FinalUiPlaybackCapture.Save("load-game");
        foreach (var slots in Object.FindObjectsByType<SaveLoadUI>()) slots.Close();
        menu.ShowSettings();
        var settings = Find<SettingsMenuUI>();
        foreach (var (width, height) in Sizes)
            FinalUiPlaybackCapture.Save($"settings-{width}x{height}", width, height);
        foreach (var tab in new[] { SettingsMenuUI.Tab.Audio, SettingsMenuUI.Tab.Gameplay,
            SettingsMenuUI.Tab.Accessibility, SettingsMenuUI.Tab.Controls })
        {
            settings.SelectTab(tab);
            FinalUiPlaybackCapture.Save("settings-" + tab.ToString().ToLowerInvariant());
        }
        settings.SelectTab(SettingsMenuUI.Tab.Display);
        await DisplayCycle(settings);
        }

        static async Awaitable VerifyLedgerAfterDepartureSkip(Keyboard keyboard)
        {
            GameEvents.RaiseStoryBeatTriggered(new("A5-B04"));
            var atmosphere = Find<AtmosphereController>();
            await Until(() => atmosphere && !PrivateFlag(atmosphere, "IsBlending"), "the authorized sunrise blend settles", 24f);
            GameEvents.RaiseStoryBeatTriggered(new("A5-B05"));
            var ending = Find<BoatEnding>();
            Check(ending && ending.Prompt != null, "the canonical farewell authorizes boarding");
            ending.Interact();
            var boatman = Find<Boatman>();
            var player = Find<FirstPersonController>();
            await Until(() => player.transform.parent && PrivateFlag(boatman, "IsPresenting"), "the morning ferry boards the real player");
            await HoldSkip(keyboard);
            var reader = Find<LogbookReaderUI>();
            await Until(() => reader.IsOpen && !PrivateFlag(boatman, "IsPresenting"), "skipping the departure opens the final ledger", 4f);
            var book = GameObject.Find("FinalLedgerVisual(Clone)");
            Check(book && book.GetComponentInChildren<MeshRenderer>(), "the original 3D ledger mesh accompanies the final ledger");
            FinalUiPlaybackCapture.Save("final-ledger");
            reader.Close();
            await Until(() => !GameObject.Find("FinalLedgerVisual(Clone)"), "closing the page returns the physical book");
        }

        static async Awaitable DisplayCycle(SettingsMenuUI settings)
        {
            var mode = ComponentNamed<Dropdown>("Display mode choices");
            var resolution = ComponentNamed<Dropdown>("Resolution choices");
            Check(mode && mode.options.Count >= 3 && resolution && resolution.options.Count >= 2,
                "settings populate supported display choices");
            var quality = (Dropdown)typeof(SettingsMenuUI).GetField("qualityPresetDropdown", Private).GetValue(settings);
            var graphics = Find<GameSettingsManager>();
            Check(quality && graphics && quality.options.Count == 5 && quality.options[0].text.StartsWith("Auto (") &&
                quality.options[3].text == "High" && quality.options[4].text == "Ultra",
                "display settings offer Auto, High and Ultra");
            int originalQuality = graphics.CurrentOptions.qualityPreset;
            quality.value = 3;
            Check(graphics.CurrentOptions.qualityPreset == 2 && QualitySettings.names[QualitySettings.GetQualityLevel()] == "PC",
                "selecting High applies the High desktop pipeline");
            quality.value = 0;
            Check(graphics.CurrentOptions.qualityPreset == -1,
                "selecting Auto restores hardware-based graphics");
            quality.value = originalQuality + 1;
            const string key = "TheLightHouse_Display";
            string previous = PlayerPrefs.GetString(key, string.Empty);
            var prior = new DisplayProbe { width = Screen.width, height = Screen.height, mode = Screen.fullScreenMode };
            mode.value = mode.value == 0 ? 1 : 0;
            resolution.value = resolution.value == 0 ? 1 : 0;
            Time.timeScale = 0f;
            float started = Time.realtimeSinceStartup;
            bool priorBackground = Application.runInBackground;
            settings.Apply();
            Check(GameObject.Find("Confirm display settings"), "Apply starts the 15-second display confirmation");
            Check(Application.runInBackground, "the display timer can run while focus changes");
            FinalUiPlaybackCapture.Save("display-confirmation");
            await Until(() => !GameObject.Find("Confirm display settings"), "display preview automatically rolls back during pause", 17f);
            Check(Time.realtimeSinceStartup - started >= 14.9f, "display rollback waits 15 real seconds");
            Check(Application.runInBackground == priorBackground, "rollback restores the previous background policy");
            var staged = typeof(SettingsMenuUI).GetField("stagedDisplay", Private).GetValue(settings);
            Check(JsonUtility.ToJson(staged) == JsonUtility.ToJson(prior), "rollback restores the complete prior display selection");
            Check(PlayerPrefs.GetString(key, string.Empty) == previous, "timed-out preview does not persist");
            mode.value = mode.value == 0 ? 1 : 0;
            resolution.value = resolution.value == 0 ? 1 : 0;
            var toKeep = JsonUtility.ToJson(typeof(SettingsMenuUI).GetField("stagedDisplay", Private).GetValue(settings));
            settings.Apply();
            await ClickNamed("Keep settings");
            string saved = PlayerPrefs.GetString(key, string.Empty);
            Check(saved == toKeep && JsonUtility.FromJson<DisplayProbe>(saved).mode != prior.mode &&
                resolution.options.Count >= 2, "Keep persists the selected display mode and size locally");
            if (previous.Length > 0) PlayerPrefs.SetString(key, previous);
            else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            Screen.SetResolution(prior.width, prior.height, prior.mode);
            Time.timeScale = 1f;
        }

        static async Awaitable VerifyAxe()
        {
            var player = Find<FirstPersonController>();
            var axe = player.GetComponent<AxeCombat>();
            var pickup = FindObjects<Pickup>().Single(item => item.ItemId == CampaignAxeEquipment.ItemId);
            pickup.Interact();
            var pause = Find<PauseMenu>();
            pause.Pause();
            pause.OpenJournal();
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            await ClickNamed("Fire axe");
            await ClickNamed("Equip");
            Check(axe && axe.enabled, "inventory equips the existing axe authority");
            FinalUiPlaybackCapture.Save("inventory-axe");
            await ClickNamed("Equip");
            Check(!axe.enabled, "inventory holsters the same axe");
            pause.Resume();
            await Awaitable.NextFrameAsync();
        }

        static async Awaitable Photograph(Keyboard keyboard)
        {
            var photo = Find<FamilyPhoto>();
            typeof(FamilyPhoto).GetMethod("Restore", Private).Invoke(photo, new object[] { true, false });
            var player = Find<FirstPersonController>();
            var camera = player.GetComponentInChildren<Camera>();
            var initialRotation = camera.transform.localRotation;
            var initialPosition = camera.transform.localPosition;
            float initialFov = camera.fieldOfView;
            photo.Interact();
            await Until(() => PrivateFlag(photo, "IsInspecting"), "the family photograph takes the authored inspection view");
            await Realtime(1.5f);
            FinalUiPlaybackCapture.Save("family-photograph", camera: camera);
            await KeyPress(keyboard, Key.Escape);
            Check(!PrivateFlag(photo, "IsInspecting") && Time.timeScale > 0f && !player.InteractionBlocked && photo.Prompt != null,
                "cancelling the photograph releases input and preserves another inspection");
            Check(Vector3.Distance(initialPosition, camera.transform.localPosition) < .02f &&
                Quaternion.Angle(initialRotation, camera.transform.localRotation) < 2f &&
                Mathf.Abs(initialFov - camera.fieldOfView) < .2f, "cancelling restores the camera pose and field of view");
            photo.Interact();
            await HoldSkip(keyboard);
            Check(!PrivateFlag(photo, "IsInspecting") && !player.InteractionBlocked && photo.Prompt == null,
                "cinematic skip completes the photograph and releases input");
        }

        static async Awaitable SkipShoreline(Keyboard keyboard)
        {
            var shore = Find<ShorelineEnding>();
            GameEvents.RaiseStoryBeatTriggered(new("A5-B04"));
            var player = Find<FirstPersonController>();
            var capsule = player.GetComponent<CharacterController>();
            capsule.enabled = false;
            player.transform.position = shore.GetComponent<Collider>().bounds.center;
            capsule.enabled = true;
            Physics.SyncTransforms();
            await Until(() => PrivateFlag(shore, "IsPresenting"), "the authorized shoreline trigger enters the farewell");
            await HoldSkip(keyboard);
            await Until(() => !PrivateFlag(shore, "IsPresenting"), "Holding Space advances the shoreline to its end pose");
            Check(player.MovementEnabled && Time.timeScale > 0f, "shoreline skip releases the movement lock");
        }

        static async Awaitable Focus(MonoBehaviour target)
        {
            Check(target, "authored physical control exists");
            typeof(MiniGameValidation).GetMethod("Aim", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { target });
            await Awaitable.NextFrameAsync();
        }

        internal static async Awaitable HoldSkip(Keyboard keyboard)
        {
            await SetKeyState(keyboard, new KeyboardState(Key.Space));
            await Realtime(1.36f);
            await SetKeyState(keyboard, new KeyboardState());
            await Awaitable.NextFrameAsync();
        }

        static async Awaitable KeyPress(Keyboard keyboard, Key key)
        {
            await SetKeyState(keyboard, new KeyboardState(key));
            for (int frame = 0; frame < 3; frame++) await Awaitable.NextFrameAsync();
            await SetKeyState(keyboard, new KeyboardState());
            for (int frame = 0; frame < 3; frame++) await Awaitable.NextFrameAsync();
        }

        static async Awaitable SetKeyState(Keyboard keyboard, KeyboardState state)
        {
            bool applied = false;
            void Apply()
            {
                if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                InputSystem.onAfterUpdate -= Apply;
                keyboard.MakeCurrent();
                InputState.Change(keyboard, state, InputUpdateType.Dynamic);
                applied = true;
            }
            InputSystem.onAfterUpdate += Apply;
            try
            {
                float deadline = Time.realtimeSinceStartup + 3f;
                while (!applied && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
                if (!applied) throw new InvalidOperationException("No dynamic input frame during Play Mode.");
            }
            finally { InputSystem.onAfterUpdate -= Apply; }
        }

        static async Awaitable Realtime(float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
        }

        static async Awaitable Until(Func<bool> condition, string name, float seconds = 20f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
            Check(condition(), name);
        }

        static async Awaitable Load(string scene)
        {
            await SceneManager.LoadSceneAsync(scene);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
        }

        [Serializable]
        struct DisplayProbe
        {
            public int width, height;
            public FullScreenMode mode;
        }

        static bool PrivateFlag(Component item, string property) =>
            (bool)item.GetType().GetProperty(property, Private | BindingFlags.Public).GetValue(item);

        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
        static T[] FindObjects<T>() where T : Object => Object.FindObjectsByType<T>();
        static T ComponentNamed<T>(string name) where T : Component =>
            FindObjects<T>().FirstOrDefault(control => control.gameObject.name == name);
        static async Awaitable ClickNamed(string name)
        {
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            var button = ComponentNamed<Button>(name);
            if (!button || !button.IsInteractable()) throw new InvalidOperationException("Unavailable button " + name);
            Canvas.ForceUpdateCanvases();
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = center, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            var top = hits.FirstOrDefault().gameObject;
            Check(top && (top == button.gameObject || top.transform.IsChildOf(button.transform)), name + " receives the top pointer hit (" + (top ? top.name : "nothing") + ")");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
        }

        static void Check(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException(name);
            Debug.Log("FINAL UI PASS " + name);
        }
    }
}
