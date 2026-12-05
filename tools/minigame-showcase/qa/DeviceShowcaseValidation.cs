// Install in an isolated Unity project's Editor folder.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class DeviceShowcaseValidation
    {
        const string Pending = "TheLightHouse.ShowcaseQA.Start";
        const string Exit = "TheLightHouse.ShowcaseQA.Exit";
        static Mouse mouse;
        static Keyboard keyboard;
        static string output;

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += PlayMode;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Release QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Use an isolated Release QA profile.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }

        static async void PlayMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetInt(Exit, -1) >= 0)
            {
                int code = SessionState.GetInt(Exit, -1);
                SessionState.EraseInt(Exit);
                EditorApplication.delayCall += () => EditorApplication.Exit(code);
            }
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending,false)) return;
            SessionState.EraseBool(Pending);
            output = Environment.GetEnvironmentVariable("LIGHTHOUSE_SHOWCASE_EVIDENCE");
            if (!string.IsNullOrWhiteSpace(output)) Directory.CreateDirectory(output);
            var input = InputSystem.settings;
            var background = input.backgroundBehavior;
            var editorInput = input.editorInputBehaviorInPlayMode;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            int codeResult = 0;
            try { await Showcase(); }
            catch (Exception error) { codeResult = 1; Debug.LogException(error); }
            finally
            {
                input.backgroundBehavior = background;
                input.editorInputBehaviorInPlayMode = editorInput;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                if (Application.isBatchMode) SessionState.SetInt(Exit, codeResult);
                EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable Showcase()
        {
            await Until(() => Button("MINI-GAME SHOWCASE") && !Object.FindAnyObjectByType<StudioIntroduction>(), "Main Menu and studio ready", 18);
            await Capture("00-main-menu");
            var saves = Object.FindAnyObjectByType<SaveSystem>();
            string original = JsonUtility.ToJson(saves.Data);
            Dictionary<string,string> files = SaveFiles();
            int story = 0;
            int checkpoints = 0;
            void Beat(StoryBeatTriggeredEvent _) => story++;
            void Checkpoint(CheckpointReachedEvent _) => checkpoints++;
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.CheckpointReached += Checkpoint;
            try
            {
                await Click("MINI-GAME SHOWCASE");
                await Until(() => GameObject.Find("Eight production devices"), "showcase selection");
                await Capture("01-selection");
                await Click("Demonstrate Fuse Circuit Repair");
                await Ready<FusePanel>("fuse");
                await Capture("02-fuse");
                await Click("Switch A");
                await Until(() => Text("Device feedback").Contains("Auxiliary fault"), "fuse invalid switch shows owner feedback");
                await Capture("03-fuse-rejected");
                await Click("How it works");
                await Until(() => GameObject.Find("Technical explanation"), "optional technical explanation");
                await Capture("04-technical");
                await Click("How it works");
                await Click("Slot C");
                await Click("Collect the spare");
                await Click("Slot C");
                await Click("Switch A");
                await Click("Switch B");
                await Click("Switch C");
                await Result("fuse");
                Check(Object.FindAnyObjectByType<FusePanel>().Ready, "FusePanel validates three switches and inserted spare");
                Check(!Object.FindAnyObjectByType<Inventory>().Contains(FusePanel.SpareId), "owner consumed the spare");
                await Capture("05-result");
                await Click("Restart demonstration");
                await Ready<FusePanel>("fuse restart");
                Check(!Object.FindAnyObjectByType<FusePanel>().Ready, "restart resets fuse circuit");
                await Capture("06-restart");
                await Click("Next mini-game");

                await Ready<LanternInteract>("fuel");
                var lamp = Object.FindAnyObjectByType<LampController>();
                float initial = lamp.CurrentFuel;
                await Hold("Hold device control", 1.25f);
                Check(lamp.CurrentFuel > initial, "actual partial transfer into tank");
                Check(Object.FindAnyObjectByType<Inventory>().Contains("FuelCan"), "partial transfer preserves can");
                await Capture("07-fuel-partial");
                await Hold("Hold device control", 3.4f);
                await Result("fuel");
                Check(lamp.CurrentFuel > initial, "owner filled the tank");
                await Click("Next mini-game");

                await Ready<FuelStorageLock>("padlock");
                await Click("Test shackle");
                await Until(() => Text("Device feedback").Contains("sticks"), "wrong combination feedback");
                await Click("Read service tag");
                Check(Text("Device feedback").Contains("1746"), "authored combination clue");
                await Capture("08-padlock");
                var work = GameObject.Find("Device controls").transform;
                int[] digits = {1,7,4,6};
                for (int wheel=0;wheel<4;wheel++)
                for (int step=0;step<digits[wheel];step++)
                    await Click(work.GetChild(wheel).GetComponent<Button>());
                await Click("Test shackle");
                await Result("padlock");
                Check(Object.FindAnyObjectByType<FuelStorageLock>().Unlocked, "authored shackle opens");
                await Click("Next mini-game");

                await Ready<Generator>("generator");
                await Capture("09-generator");
                await Click("Operate starter");
                await Result("generator");
                Check(Text("Device feedback").Contains("flooded"), "restart reports canonical failure");
                await Click("Next mini-game");

                await Ready<CrankStation>("dynamo");
                var stamina = Object.FindAnyObjectByType<PlayerStamina>();
                float beforeCrank = stamina.Current;
                await Hold("Hold device control", 1.1f);
                Check(stamina.Current < beforeCrank, "real crank spends stamina");
                await Capture("10-dynamo");
                if (!GameObject.Find("Showcase result")) await Hold("Hold device control", 5.0f);
                await Result("dynamo");
                await Click("Next mini-game");

                await Ready<RadioSignalTracker>("radio");
                await Capture("11-radio");
                for (int i=0;i<8;i++) await Click("Tune right");
                await Result("radio");
                Check(Mathf.Abs(Object.FindAnyObjectByType<RadioSignalTracker>().Frequency-.68f)<.025f, "dial reaches canonical target");
                await Click("Next mini-game");

                await Ready<RecordedTransmitter>("tape");
                var recorder = Object.FindAnyObjectByType<RecordedTransmitter>();
                Check(!recorder.IsPlaying && !recorder.HasDiscovered, "opening tape does not commit");
                await Click("Stop");
                await Until(() => Text("Device feedback").Contains("stopped"), "invalid tape stop feedback");
                await Click("Play");
                await Until(() => recorder.IsPlaying, "authored tape transport plays");
                await Awaitable.WaitForSecondsAsync(2.0f);
                await Capture("12-tape");
                await Click("Stop");
                await Result("tape");
                Check(recorder.HasDiscovered && !recorder.IsPlaying, "owner stops and discovers tape");
                await Click("Next mini-game");

                await Ready<LockedRoomDoor>("key");
                var door = Object.FindAnyObjectByType<LockedRoomDoor>();
                Check(door.IsLocked, "key demo begins locked");
                // Shift to the keyboard path on the same selected hold control.
                await Capture("13-key");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                await Awaitable.WaitForSecondsAsync(1.05f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                await Result("key keyboard");
                Check(!door.IsLocked, "production door owns the unlock");
                await Click("Previous mini-game");
                await Ready<RecordedTransmitter>("previous device");
                Check(!Object.FindAnyObjectByType<RecordedTransmitter>().IsPlaying, "Previous creates fresh tape state");
                await Click("Return to Main Menu");
                await Until(() => Button("MINI-GAME SHOWCASE") && !GameObject.Find("Mini-game showcase"), "return to cinematic menu");
                Check(original==JsonUtility.ToJson(saves.Data), "in-memory campaign save unchanged");
                Check(files.OrderBy(pair=>pair.Key).SequenceEqual(SaveFiles().OrderBy(pair=>pair.Key)), "local campaign save bytes unchanged");
                Check(story==0 && checkpoints==0, "no campaign story or checkpoint events");
                Check(SceneManager.GetActiveScene().name=="MainMenu", "active scene retained");
                Debug.Log("SHOWCASE ACCEPTED eight playable devices; reset, explanation, navigation and save isolation");
            }
            finally
            {
                GameEvents.StoryBeatTriggered -= Beat;
                GameEvents.CheckpointReached -= Checkpoint;
            }
        }

        static Dictionary<string,string> SaveFiles() => Directory.GetFiles(Application.persistentDataPath, "*save*.json*", SearchOption.TopDirectoryOnly)
            .ToDictionary(Path.GetFileName, path => Hash(path));

        static string Hash(string path)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path)));
        }

        static async Awaitable Ready<T>(string name) where T : MonoBehaviour
        {
            await Until(() => Object.FindAnyObjectByType<T>() && GameObject.Find("Device controls"), $"open {name}");
            await Awaitable.WaitForSecondsAsync(.22f);
        }

        static async Awaitable Result(string name) => await Until(() => GameObject.Find("Showcase result"), $"complete {name}");

        static Button Button(string name)
        {
            var control = GameObject.Find("Device controls")?.transform.Find(name);
            return (control ? control.gameObject : GameObject.Find(name))?.GetComponent<Button>();
        }
        static string Text(string name) => GameObject.Find(name)?.GetComponent<Text>()?.text ?? "";

        static async Awaitable Click(string name)
        {
            await Until(() => Button(name), $"button {name}");
            await Click(Button(name));
        }

        static async Awaitable Click(Button button) => await Hold(button,.06f);
        static async Awaitable Hold(string name, float duration)
        {
            await Until(() => Button(name), $"hold {name}");
            await Hold(Button(name),duration);
        }

        static async Awaitable Hold(Button button, float duration)
        {
            Canvas.ForceUpdateCanvases();
            var target = (RectTransform)button.transform;
            var point = RectTransformUtility.WorldToScreenPoint(null,target.TransformPoint(target.rect.center));
            InputSystem.QueueStateEvent(mouse,new MouseState {position=point});
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse,new MouseState {position=point}.WithButton(MouseButton.Left));
            await Awaitable.WaitForSecondsAsync(duration);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=point});
            await Awaitable.WaitForSecondsAsync(.095f);
        }

        static async Awaitable Until(Func<bool> condition, string label, float seconds = 6f)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
            Check(condition(),label);
        }

        static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException($"SHOWCASE FAILED {label}");
            Debug.Log($"SHOWCASE PASS {label}");
        }

        static async Awaitable Capture(string name)
        {
            if (string.IsNullOrWhiteSpace(output)) return;
            FinalUiPlaybackCapture.Save(name, 1280, 720);
            string capture = Path.Combine("evidence/final-ui-cinematic",name+".jpg");
            File.Copy(capture,Path.Combine(output,name+".jpg"),true);
            if (name is "01-selection" or "10-dynamo")
            {
                FinalUiPlaybackCapture.Save(name+"-1080p",1920,1080);
                File.Copy(Path.Combine("evidence/final-ui-cinematic",name+"-1080p.jpg"),
                    Path.Combine(output,name+"-1080p.jpg"),true);
                foreach (var (suffix, width, height) in new[] {("-1440p",2560,1440),("-ultrawide",2560,1080)})
                {
                    FinalUiPlaybackCapture.Save(name+suffix,width,height);
                    File.Copy(Path.Combine("evidence/final-ui-cinematic",name+suffix+".jpg"),
                        Path.Combine(output,name+suffix+".jpg"),true);
                }
            }
            await Awaitable.NextFrameAsync();
        }
    }
}
