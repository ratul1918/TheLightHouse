using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class BackendCampaignValidation
    {
        const string Session = "TheLightHouse.BackendCampaignQA";
        static string Evidence => Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_EVIDENCE");

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += Play;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Backend QA", StringComparison.Ordinal) ||
                string.IsNullOrEmpty(Evidence) || Environment.GetEnvironmentVariable("LIGHTHOUSE_API_URL") != "http://127.0.0.1:18089")
                throw new InvalidOperationException("Use a dedicated Backend QA profile and the isolated local backend.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void Play(PlayModeStateChange state)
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
            int exit = 0;
            try
            {
                await Until(() => Find<MainMenu>() && !Find<StudioIntroduction>(), "main menu ready");
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                var auth = Find<AuthClient>();
                var save = Find<SaveSystem>();
                string username = "keeper-qa-" + Guid.NewGuid().ToString("N")[..12];
                string password = Guid.NewGuid().ToString("N");
                if (!GameObject.Find("Account Panel")) Click("ACCOUNT");
                string endpoint = Environment.GetEnvironmentVariable("LIGHTHOUSE_API_URL");
                try
                {
                    Environment.SetEnvironmentVariable("LIGHTHOUSE_API_URL", "http://127.0.0.1:1");
                    SetAccountFields(username, password);
                    Click("SIGN IN");
                    await Until(() => Notice("Could not reach") && auth.Token == null, "unavailable account server offers local play");
                }
                finally { Environment.SetEnvironmentVariable("LIGHTHOUSE_API_URL", endpoint); }
                Click("PLAY OFFLINE");
                await Until(() => Button("NEW GAME") && !Find<NetworkClient>().IsConnected, "offline guest menu");
                Click("ACCOUNT");
                Click("Switch account mode");
                SetAccountFields(username, password[..5]);
                Click("REGISTER");
                Check(Notice("at least 8") && auth.Token == null, "short password blocked in Unity");
                SetAccountFields(username, password);
                GameObject.Find("Confirm password field").GetComponent<InputField>().text=password;
                Click("REGISTER");
                await Until(() => auth.Username == username && auth.Token != null && Button("NEW GAME"), "account registration through visible UI");
                Click("ACCOUNT");
                Capture("account-registered");
                Click("SIGN OUT");
                await Until(() => auth.Token == null, "local sign-out clears credentials");
                Click("Switch account mode");
                SetAccountFields(username, password);
                GameObject.Find("Confirm password field").GetComponent<InputField>().text = password;
                Click("REGISTER");
                await Until(() => Notice("already registered") && auth.Token == null, "duplicate registration rejected");
                Click("Switch account mode");
                SetAccountFields(username, Guid.NewGuid().ToString("N"));
                Click("SIGN IN");
                await Until(() => Notice("rejected") && auth.Token == null, "incorrect password rejected");
                SetAccountFields(username, password);
                Click("SIGN IN");
                await Until(() => auth.Username == username && auth.AccountVerified && Find<NetworkClient>().IsConnected &&
                    Button("NEW GAME") && NetworkRuntimeState.LastSequence > 0, "login and authenticated WebSocket");
                File.WriteAllText(Path.Combine(Evidence, "unity-account.txt"), username);
                Capture("account-connected");

                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_STORM_ONLY") == "1")
                {
                    await VerifyLiveStorm();
                    Debug.Log("BACKEND STORM CAPTURE FIXTURE PASSED");
                    return;
                }
                Click("NEW GAME");
                if (Button("PROCEED")) Click("PROCEED");
                await Until(() => Button("Jacket Atlantic"), "outfit controls ready");
                Click("Jacket Atlantic");
                Click("Sweater Ochre");
                Click("Trousers Slate");
                Click("Boots Oxblood");
                Click("Primary action");
                await Awaitable.NextFrameAsync();
                Click("Choose Story");
                Click("Primary action");
                await Until(() => Button("Skip intro"), "profile saved and departure ready");
                Click("Skip intro");
                await Until(() => SceneManager.GetActiveScene().name == "Act1", "New Game uses the canonical arrival", 60);
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_SKIP") == "1")
                {
                    await Awaitable.WaitForSecondsAsync(4);
                    var keyboard = InputSystem.AddDevice<Keyboard>();
                    try { await FinalUiCinematicValidation.HoldSkip(keyboard); }
                    finally { InputSystem.RemoveDevice(keyboard); }
                }
                await Until(() => save.Data.checkpointId == "A1-B02", "Boatman arrival commits the real dock checkpoint", 120);
                await Until(() => NetworkRuntimeState.CloudStatus == "Synced" && save.Data.cloudRevision >= 1 &&
                    save.Data.cloudLocalVersion == save.Data.version,
                    "actual gameplay checkpoint uploaded");
                int revision = save.Data.cloudRevision;
                string[] inventory = save.Data.items.ToArray();
                Capture("online-checkpoint");
                bool historyReceived = false;
                string history = null;
                var cloud = Find<CloudSaveClient>();
                cloud.GetRunHistory(0, result => { history = result; historyReceived = true; });
                await Until(() => historyReceived && history != null && history.Contains("startedAt"),
                    "Unity retrieves real run history");
                await SceneManager.LoadSceneAsync("MainMenu");
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                await Until(() => Button("ACCOUNT"), "account menu after campaign");
                Click("ACCOUNT");
                Click("SIGN OUT");
                await Until(() => auth.Token == null && !Find<NetworkClient>().IsConnected, "campaign logout");
                SetAccountFields(username, password);
                Click("SIGN IN");
                await Until(() => auth.AccountVerified && Button("NEW GAME") && Find<NetworkClient>().IsConnected, "authenticated again before recovery");
                Check(save.TryPreviewSlot(save.CurrentSlot, out var restored) && restored.checkpointId == "A1-B02",
                    "same account sees the local checkpoint after login");
                save.DeleteSlotFiles(save.CurrentSlot);
                // Reopening the menu queries actual cloud availability without a local file.
                await SceneManager.LoadSceneAsync("MainMenu");
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                await Until(() => Button("CONTINUE") && Button("CONTINUE").interactable, "Continue recognizes the cloud-only slot");
                Capture("cloud-only-continue");
                Click("CONTINUE");
                await Until(() => SceneManager.GetActiveScene().name == "Act1" && save.Data.checkpointId == "A1-B02",
                    "normal Continue restores the downloaded checkpoint");
                Check(save.Data.cloudRevision == revision && inventory.All(item => save.Data.items.Contains(item)) &&
                    save.Data.flags.Contains("A1-B02"), "download restores slot revision, inventory and story flags");

                await Until(() => !GameObject.Find("Loading overlay"), "cloud restoration releases the loading overlay");
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_CONFLICT") == "1")
                {
                    await VerifyConflict(save, useCloud: true);
                    await VerifyConflict(save, useCloud: false);
                }
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_ACT4_OUTAGE") == "1")
                {
                    await InterruptDuringInvestigation(save, cloud);
                }
                else
                {
                    var storm = await VerifyLiveStorm();
                    if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_RESTART") == "1")
                    {
                        await InterruptWhileCranking(storm);
                        Check(Find<FirstPersonController>().MovementEnabled, "offline storm leaves gameplay controls available");
                        Check(save.Save() && save.TryPreviewSlot(save.CurrentSlot, out var offline) &&
                            offline.version == save.Data.version, "local checkpoint remains writable during server outage");
                        File.WriteAllText(Path.Combine(Evidence, "restart-request"), "ready");
                        await Until(() => Find<NetworkClient>().IsConnected && Mathf.Abs(storm.RemoteGain - 1f) > .015f,
                            "socket reconnect restores bounded weather", 75);
                        await Until(() => NetworkRuntimeState.CloudStatus == "Synced" &&
                            save.Data.cloudLocalVersion == save.Data.version, "offline save uploaded after restart", 60);
                    }
                }

                await SceneManager.LoadSceneAsync("MainMenu");
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                await Until(() => Button("ACCOUNT"), "return to account menu");
                Click("ACCOUNT");
                Click("SIGN OUT");
                await Until(() => auth.Token == null && !Find<NetworkClient>().IsConnected, "logout closes the socket and local session");
                await Awaitable.WaitForSecondsAsync(.6f);
                Capture("account-signed-out");
                if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_ISOLATION") == "1")
                {
                    Click("PLAY OFFLINE");
                    await Until(() => Button("NEW GAME") && !auth.AccountVerified, "offline menu after logout");
                    Check(!save.HasSlotSave(1), "guest cannot see the previous account slot");
                    Click("ACCOUNT");
                    Click("Switch account mode");
                    string second = "keeper-qa-" + Guid.NewGuid().ToString("N")[..12];
                    string otherPassword = Guid.NewGuid().ToString("N");
                    SetAccountFields(second, otherPassword);
                    GameObject.Find("Confirm password field").GetComponent<InputField>().text = otherPassword;
                    Click("REGISTER");
                    await Until(() => auth.AccountVerified && auth.Username == second && Button("NEW GAME"), "second player active");
                    Check(!save.TryPreviewSlot(1, out _) && !Button("CONTINUE").interactable,
                        "second player cannot continue the first player's slot");
                    Click("ACCOUNT");
                    Click("SIGN OUT");
                    await Awaitable.WaitForSecondsAsync(.7f);
                }
                Debug.Log("BACKEND CAMPAIGN FIXTURE PASSED");
            }
            catch (Exception error) { Debug.LogException(error); exit = 1; }
            finally
            {
                SessionState.SetInt(Session + ".Exit", exit);
                EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable<StormController> VerifyLiveStorm()
        {
            Find<ActFlowController>().SkipToAct(3);
            await Until(() => SceneManager.GetActiveScene().name == "Act3", "selected the real Act 3 scene");
            await Until(() => !GameObject.Find("Loading overlay"), "storm scene is visible");
            await Until(() => Find<StormController>() && Find<StormController>().IsActive &&
                Mathf.Abs(Find<StormController>().RemoteGain - 1f) > .015f, "socket weather reaches the authored storm", 55);
            var storm = Find<StormController>();
            Check(storm.RemoteGain is >= .879f and <= 1.121f, "actual storm gain within twelve percent");
            Debug.Log($"BACKEND QA STORM seq={NetworkRuntimeState.AppliedStormSequence} gain={storm.RemoteGain:F4}");
            var debug = Find<PlayerDebugPanel>();
            if (debug && !debug.IsVisible) debug.Toggle();
            await Awaitable.NextFrameAsync();
            Capture("live-storm");
            if (debug && debug.IsVisible) debug.Toggle();
            return storm;
        }

        static async Awaitable InterruptDuringInvestigation(SaveSystem save, CloudSaveClient cloud)
        {
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var behavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            try
            {
                await MiniGameValidation.Investigation(keyboard, followFinale: false, whileTapePlays: StopOnRecording,
                    afterLedger: VerifyCheckpoint);
                Debug.Log("BACKEND ACT 4 OUTAGE FIXTURE PASSED");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = behavior;
            }

            async Awaitable StopOnRecording()
            {
                Check(Find<RecordedTransmitter>().IsPlaying && Find<NetworkClient>().IsConnected,
                    "authored investigation exposes a playing tape while online");
                Capture("act4-investigation-online");
                File.WriteAllText(Path.Combine(Evidence, "stop-request"), "ready");
                await Until(() => NetworkRuntimeState.Status == "Offline", "service outage arrives during tape playback", 35);
                Check(Find<RecordedTransmitter>().IsPlaying, "local tape continues while offline");
                var subtitle = Find<SubtitleUI>().GetComponent<Text>();
                await Until(() => subtitle && subtitle.enabled && subtitle.text.StartsWith("Marta (recording)", StringComparison.Ordinal),
                    "Marta's authored subtitle remains visible during the outage", 20);
                var canvas = subtitle.GetComponentInParent<Canvas>();
                RectTransform area = (RectTransform)canvas.transform;
                var corners = new Vector3[4];
                subtitle.rectTransform.GetWorldCorners(corners);
                float rightEdge = area.InverseTransformPoint(corners[2]).x;
                Check(rightEdge < Mathf.Lerp(area.rect.xMin, area.rect.xMax, .83f) &&
                    subtitle.rectTransform.rect.height > subtitle.fontSize,
                    "long tape subtitle wraps before the right-hand HUD");
                Capture("act4-investigation-offline");
            }

            async Awaitable VerifyCheckpoint()
            {
                Check(NetworkRuntimeState.Status == "Offline" && !Find<FirstPersonController>().InteractionBlocked,
                    "offline ledger closes and restores interaction");
                Check(save.TryPreviewSlot(save.CurrentSlot, out var offline) && offline.act == "Act4" &&
                    offline.checkpointId == "A4-B03" && offline.flags.Contains("A4-B03") &&
                    offline.pages.Count == 5 && offline.pages.Distinct().Count() == 5,
                    "offline recording commits the authored checkpoint and five unique pages");
                File.WriteAllText(Path.Combine(Evidence, "restart-request"), "ready");
                await Until(() => Find<NetworkClient>().IsConnected && NetworkRuntimeState.CloudStatus == "Synced" &&
                    save.Data.cloudLocalVersion == save.Data.version && save.Data.cloudRevision > offline.cloudRevision,
                    "reconnect uploads the pending Act 4 investigation checkpoint", 65);
                CloudSavePayload checkpoint = null;
                cloud.GetSave(save.CurrentSlot, (payload, error) => checkpoint = payload);
                await Until(() => checkpoint != null, "REST returns the reconciled checkpoint");
                Check(checkpoint.checkpoint == "A4-B03" && checkpoint.version == save.Data.cloudRevision,
                    "cloud has the exact locally committed checkpoint and revision");
                string history = null;
                cloud.GetRunHistory(0, result => history = result);
                await Until(() => history != null, "run history is available after reconnection");
                Check(System.Text.RegularExpressions.Regex.Matches(history, "\"startedAt\"").Count == 1,
                    "reconnect preserves one run");
                Capture("act4-investigation-reconnected");
            }
        }

        static async Awaitable InterruptWhileCranking(StormController storm)
        {
            var lamp = Find<LampController>();
            var crank = Find<CrankStation>();
            var player = Find<FirstPersonController>();
            await Until(() => lamp && crank && lamp.ChargeMode, "authored generator failure enables the emergency crank", 25);
            foreach (var stalker in Object.FindObjectsByType<StalkerAI>())
                stalker.enabled = false;
            lamp.SetCharge(.18f);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                Interactor.PhysicalValidationMode = false;
                await MiniGameValidation.Press(keyboard, crank);
                await Until(() => Button("Primary action"), "Power Rush opens through Interact");
                Click("Primary action");
                UnityEngine.InputSystem.LowLevel.InputState.Change(keyboard,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.E), UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic);
                try
                {
                    await Until(() => crank.Speed > .25f, "virtual E drives the real dynamo before shutdown");
                    File.WriteAllText(Path.Combine(Evidence, "stop-request"), "ready");
                    await Until(() => NetworkRuntimeState.Status == "Offline",
                        "socket drops while the dynamo is held", 35);
                    float angle = crank.PresentationAngle;
                    await Until(() => Mathf.Abs(Mathf.DeltaAngle(angle, crank.PresentationAngle)) > 15f,
                        "dynamo continues turning while offline");
                }
                finally
                {
                    UnityEngine.InputSystem.LowLevel.InputState.Change(keyboard,
                        new UnityEngine.InputSystem.LowLevel.KeyboardState(), UnityEngine.InputSystem.LowLevel.InputUpdateType.Dynamic);
                }
                Click("Primary action");
                await Until(() => GameObject.Find("Device reward"), "Power Rush completion during outage");
                Debug.Log("BACKEND QA DYNAMO " + GameObject.Find("Device reward").GetComponent<Text>().text);
                Click("Primary action");
                await Until(() => !Interactor.EditorDeviceInterfaceOpen, "crank releases controls");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                player.enabled = true;
            }
            await Until(() => Mathf.Abs(storm.RemoteGain - 1f) < .01f,
                "server shutdown returns live weather to authored strength", 35);
        }

        static async Awaitable VerifyConflict(SaveSystem save, bool useCloud)
        {
            var cloud = Find<CloudSaveClient>();
            CloudSavePayload remote = null;
            cloud.GetSave(save.CurrentSlot, (payload, error) => { if (error == null) remote = payload; });
            await Until(() => remote != null, "independent revision reads the cloud base");
            var cloudOptions = JsonUtility.FromJson<GameOptionsData>(remote.optionsJson);
            cloudOptions.fov = 81f;
            remote.optionsJson = JsonUtility.ToJson(cloudOptions);
            bool saved = false;
            cloud.PutSave(remote, (payload, error) => saved = payload != null && error == null);
            await Until(() => saved, "independent cloud revision commits");
            save.Data.options.fov = 73f;
            Check(save.Save(), "divergent local copy remains writable");
            await Until(() => NetworkRuntimeState.CloudStatus.StartsWith("Conflict", StringComparison.Ordinal),
                "stale local upload stops at conflict");
            await SceneManager.LoadSceneAsync("MainMenu");
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
            await Until(() => Button("CONTINUE") && Button("CONTINUE").interactable, "local Continue remains available");
            Click("CONTINUE");
            await Until(() => Button("Use cloud") && Button("Keep local"), "Continue presents real local and cloud copies");
            await Until(() => !GameObject.Find("Loading overlay"), "the conflict choices are visible");
            if (useCloud) Capture("cloud-conflict");
            Click(useCloud ? "Use cloud" : "Keep local");
            float expectedFov = useCloud ? 81f : 73f;
            await Until(() => SceneManager.GetActiveScene().name == "Act1" &&
                Mathf.Approximately(save.Data.options.fov, expectedFov),
                useCloud ? "explicit cloud choice restores the remote value" : "explicit local choice restores the local value", 55);
            await Until(() => !GameObject.Find("Loading overlay"), "conflict restore releases the loading overlay");
            if (!useCloud)
                await Until(() => save.Data.cloudRevision > remote.version &&
                    NetworkRuntimeState.CloudStatus == "Synced", "kept local copy uploads against the current server revision");
        }

        static bool Notice(string message) =>
            Object.FindObjectsByType<Text>().Any(text => text.text != null && text.text.Contains(message));

        static void SetAccountFields(string username, string password)
        {
            GameObject.Find("Username field").GetComponent<InputField>().text = username;
            GameObject.Find("Password field").GetComponent<InputField>().text = password;
        }

        static Button Button(string label) =>
            Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == label ||
                button.GetComponentInChildren<Text>()?.text == label);

        static void Click(string name)
        {
            var button = Button(name);
            Check(button && button.interactable, name + " is an enabled visible UI button");
            button.onClick.Invoke();
        }

        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

        static async Awaitable Until(Func<bool> ready, string message, float seconds = 25)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Check(ready(), message);
        }

        static void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
            Debug.Log("BACKEND QA PASS " + message + $" frame={Time.frameCount} elapsed={Time.realtimeSinceStartup:F2}");
        }

        static void Capture(string name)
        {
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_BACKEND_SKIP") == "1") return;
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                FinalUiPlaybackCapture.Save("backend-" + name, uiDistance: 1);
        }
    }
}
