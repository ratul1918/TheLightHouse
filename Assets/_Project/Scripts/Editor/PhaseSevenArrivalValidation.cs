using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class PhaseSevenArrivalValidation
    {
        const string Session = "TheLightHouse.PhaseSevenArrival";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static Keyboard keyboard;
        static Mouse mouse;
        static readonly HashSet<string> Beats = new();
        static int deaths;
        static FirstPersonController Player => Object.FindAnyObjectByType<FirstPersonController>();
        static Camera View => Player.GetComponentInChildren<Camera>();
        static Interactor Interactor => Player.GetComponent<Interactor>();

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += Play;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Campaign QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Use a fresh disposable Campaign QA profile.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void Play(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                int code = SessionState.GetInt(Session + ".Exit", -1);
                if (code < 0) return;
                SessionState.EraseInt(Session + ".Exit");
                EditorApplication.delayCall += () => EditorApplication.Exit(code);
                return;
            }
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            int exit = 0;
            float started = Time.realtimeSinceStartup;
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var inputBehavior = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            Beats.Clear();
            deaths = 0;
            void Beat(StoryBeatTriggeredEvent value)
            {
                Beats.Add(value.Id);
                Debug.Log($"PHASE7 BEAT {value.Id} t={Time.realtimeSinceStartup - started:F1}s");
            }
            void Goal(string value) => Debug.Log($"PHASE7 OBJECTIVE {value}");
            GameEvents.StoryBeatTriggered += Beat;
            GameEvents.ObjectiveChanged += Goal;
            GameEvents.PlayerDeath += Caught;
            void Caught() => deaths++;
            try
            {
                await Until(() => Object.FindAnyObjectByType<MainMenu>() && !Object.FindAnyObjectByType<StudioIntroduction>(), "studio completes naturally");
                var save = Object.FindAnyObjectByType<SaveSystem>();
                Require(save != null && !save.HasSave, "fresh offline profile");
                var button = Object.FindObjectsByType<Button>().First(b => (b.name == "NEW GAME" || b.GetComponentInChildren<Text>()?.text == "NEW GAME"));
                EventSystem.current.SetSelectedGameObject(button.gameObject);
                await Tap(Key.Enter);
                if (SceneManager.GetActiveScene().name == "MainMenu" && button && button.isActiveAndEnabled)
                    await Click(button);
                await Until(() => SceneManager.GetActiveScene().name == "Act1" && Player, "normal New Game begins Act 1", 30);
                await Until(() => Beats.Contains("A1-B01"), "ferry begins");
                await Awaitable.WaitForSecondsAsync(.65f);
                Capture("continuous-arrival");
                await Until(() => Beats.Contains("A1-B02") && Player.MovementEnabled, "dawn arrival hands off normal movement", 55);
                Capture("continuous-dock");
                await ActOne();
            }
            catch (Exception failure) { exit = 1; Debug.LogException(failure); }
            finally
            {
                Debug.Log($"PHASE7 CONTINUOUS SUMMARY {Time.realtimeSinceStartup - started:F1}s, acts={SceneManager.GetActiveScene().name}, deaths={deaths}, beats={string.Join(",", Beats)}");
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = inputBehavior;
                GameEvents.StoryBeatTriggered -= Beat;
                GameEvents.ObjectiveChanged -= Goal;
                GameEvents.PlayerDeath -= Caught;
                SessionState.SetInt(Session + ".Exit", exit);
                EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable ActOne()
        {
            var doors = Object.FindObjectsByType<Door>();
            var entry = doors.Single(door => door.DoorId == "tower-front-door");
            await Interact(entry);
            if (!Beats.Contains("A1-B03"))
                await Interact(doors.Single(door => door.DoorId == "keeper-tower-gate"));
            await Until(() => Beats.Contains("A1-B03"), "entrance commits the authored beat");
            var cottage = doors.Single(door => door.DoorId == "Keeper House Front Door");
            await Interact(cottage);
            await Until(() => cottage.IsOpen && Mathf.Abs(cottage.SwingAngle) > 55f, "cottage entrance opens");
            await Interact(Object.FindAnyObjectByType<MealTable>());
            await Until(() => Beats.Contains("A1-B04"), "hot meal inspected");
            await Interact(Object.FindAnyObjectByType<Radio>());
            await Until(() => Beats.Contains("A1-B05"), "Marta opens the lamp objective");
            var towerGate = doors.Single(door => door.DoorId == "keeper-tower-gate");
            if (!towerGate.IsOpen)
            {
                await Interact(towerGate);
                await Until(() => towerGate.IsOpen && Mathf.Abs(towerGate.SwingAngle) > 55f, "keeper tower gate opens");
            }
            await Interact(Control("Fuse box latch"));
            await Awaitable.WaitForSecondsAsync(.45f);
            await Interact(Control("Spare cartridge holder"));
            await Interact(Control("Select fuse C"));
            await Interact(Control("Select fuse C"));
            foreach (string letter in new[] { "A", "B", "C" }) await Interact(Control("Set switch " + letter));
            Require(Object.FindAnyObjectByType<LampController>().CircuitReady, "live fuse repair restores all three switches");
            var shed = doors.Single(door => door.DoorId == "boat-shed-door-left");
            await Interact(shed);
            await Until(() => shed.IsOpen && Mathf.Abs(shed.SwingAngle) > 55f, "boat shed entrance opens");
            var fuel = Object.FindObjectsByType<FuelCan>().Single(can => can.name == "Fuel Can");
            await Interact(fuel);
            Require(Player.GetComponent<Inventory>().Contains("FuelCan"), "fuel comes from the boat shed");
            var lampService = Object.FindAnyObjectByType<LanternInteract>();
            await Interact(lampService, 3.4f);
            await Until(() => !Player.InteractionBlocked,
                "fuel service returns control");
            Require(!Player.GetComponent<Inventory>().Contains("FuelCan") && lampService.Prompt == "Light lamp" &&
                !lampService.RequiresHold && !Beats.Contains("A1-B06"), "fuel transfer leaves a usable ignition prompt");
            await Interact(lampService);
            await Until(() => Beats.Contains("A1-B06"), "first light commits");
            Capture("continuous-first-light");
            await Until(() => SceneManager.GetActiveScene().name == "Act2", "transition to Act 2", 40);
            Capture("continuous-act2-entry");
        }

        static MonoBehaviour Control(string name) => GameObject.Find(name).GetComponent<PhysicalControl>();

        static async Awaitable Interact(MonoBehaviour target, float hold = .14f)
        {
            Require(target, "authored target exists");
            if (!TryFocus(target, out var look))
            {
                var choices = Stances(target);
                Require(choices.Count != 0, $"no navigable approach for {target.name} from {Player.transform.position:F2}");
                Debug.Log($"PHASE7 WALK {target.name} from {Player.transform.position:F2} toward {choices[0].path.corners.Last():F2}");
                await Walk(choices[0].path);
                Require(TryFocus(target, out look), $"cannot focus {target.name} at {Player.transform.position:F2}");
            }
            await Aim(look);
            await Awaitable.NextFrameAsync();
            var selected = typeof(Interactor).GetField("focusedInteractable", Private).GetValue(Interactor);
            Require(ReferenceEquals(selected, target), $"actual ray selected {selected} instead of {target.name}");
            await Tap(Key.E, hold);
            Debug.Log($"PHASE7 USED {target.name} at {Player.transform.position:F2}");
        }

        static bool TryFocus(MonoBehaviour target, out Vector3 look)
        {
            foreach (var point in AimPoints(target))
            {
                Vector3 direction = point - View.transform.position;
                if (direction.sqrMagnitude > 9f || !CanRayReach(target, View.transform.position, direction)) continue;
                look = point;
                return true;
            }
            look = default;
            return false;
        }

        static IEnumerable<Vector3> AimPoints(MonoBehaviour target)
        {
            foreach (var collider in target.GetComponentsInChildren<Collider>())
                if (collider.enabled) yield return collider.bounds.center;
            var proxy = GameObject.Find(target.name + " interaction");
            if (proxy) yield return proxy.transform.position;
            yield return target.transform.position + Vector3.up * .2f;
        }

        static bool CanRayReach(MonoBehaviour target, Vector3 origin, Vector3 direction)
        {
            var method = typeof(Interactor).GetMethod("FocusFrom", Private);
            var surface = typeof(Interactor).GetField("contactSurface", Private);
            var point = typeof(Interactor).GetField("localContact", Private);
            var previousSurface = surface.GetValue(Interactor);
            var previousPoint = point.GetValue(Interactor);
            try { return ReferenceEquals(method.Invoke(Interactor, new object[] { new Ray(origin, direction.normalized) }), target); }
            finally { surface.SetValue(Interactor, previousSurface); point.SetValue(Interactor, previousPoint); }
        }

        static List<(NavMeshPath path, float cost)> Stances(MonoBehaviour target)
        {
            var choices = new List<(NavMeshPath path, float cost)>();
            if (!NavMesh.SamplePosition(Player.transform.position, out var start, .8f, NavMesh.AllAreas))
                return choices;
            foreach (var point in AimPoints(target))
            foreach (float distance in new[] { 1.1f, 1.65f, 2.3f })
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                var guess = point + new Vector3(Mathf.Sin(angle) * distance, -.8f, Mathf.Cos(angle) * distance);
                if (!NavMesh.SamplePosition(guess, out var end, 1.05f, NavMesh.AllAreas)) continue;
                Vector3 eye = end.position + Vector3.up * Player.Settings.standingCameraHeight;
                if ((point - eye).sqrMagnitude > 7.5f || !CanRayReach(target, eye, point - eye)) continue;
                var path = new NavMeshPath();
                if (!NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete || path.corners.Length < 2) continue;
                float cost = path.corners.Zip(path.corners.Skip(1), Vector3.Distance).Sum();
                choices.Add((path, cost));
            }
            return choices.OrderBy(choice => choice.cost).ToList();
        }

        static async Awaitable Walk(NavMeshPath path)
        {
            foreach (var point in path.corners.Skip(1))
            {
                float deadline = Time.realtimeSinceStartup + 9f;
                var lastPosition = Player.transform.position;
                float noProgressAt = Time.realtimeSinceStartup + .9f;
                while (Time.realtimeSinceStartup < deadline)
                {
                    Vector3 delta = point - Player.transform.position;
                    delta.y = 0;
                    if (delta.sqrMagnitude < .18f * .18f) break;
                    if (Vector3.Distance(Player.transform.position, lastPosition) > .15f)
                    {
                        lastPosition = Player.transform.position;
                        noProgressAt = Time.realtimeSinceStartup + .9f;
                    }
                    else if (Time.realtimeSinceStartup > noProgressAt)
                    {
                        var door = Object.FindObjectsByType<Door>().Where(d => !d.IsOpen && !d.IsLocked)
                            .OrderBy(d => Vector3.Distance(d.transform.position, Player.transform.position))
                            .FirstOrDefault(d => TryFocus(d, out _));
                        if (door && TryFocus(door, out var handle))
                        {
                            Keys();
                            await Aim(handle);
                            await Tap(Key.E);
                            Debug.Log("PHASE7 OPENED PATH DOOR " + door.DoorId);
                            deadline = Time.realtimeSinceStartup + 8f;
                        }
                        noProgressAt = Time.realtimeSinceStartup + 1f;
                    }
                    Rotate(delta);
                    Keys(Vector3.Angle(Player.transform.forward, delta) < 40f ? Key.W : Key.None);
                    await Awaitable.NextFrameAsync();
                }
                Keys();
                Vector3 offset = point - Player.transform.position;
                offset.y = 0;
                Require(offset.magnitude < .26f, $"walk stalled approaching {point:F2}, player {Player.transform.position:F2}");
            }
            await Awaitable.WaitForSecondsAsync(.17f);
        }

        static async Awaitable Aim(Vector3 lookAt)
        {
            for (int frame = 0; frame < 20; frame++)
            {
                var direction = lookAt - View.transform.position;
                if (Vector3.Angle(direction, View.transform.forward) < .55f) return;
                Rotate(direction);
                await Awaitable.NextFrameAsync();
            }
            Require(Vector3.Angle(lookAt - View.transform.position, View.transform.forward) < 1.2f, "mouse can aim at target");
        }

        static void Rotate(Vector3 direction)
        {
            float yaw = Vector3.SignedAngle(Player.transform.forward, Vector3.ProjectOnPlane(direction, Vector3.up), Vector3.up);
            float pitch = Mathf.DeltaAngle(View.transform.localEulerAngles.x, Quaternion.LookRotation(direction).eulerAngles.x);
            float sensitivity = Player.Settings.lookSensitivity * Player.LookSensitivityMultiplier;
            Vector2 delta = new Vector2(Mathf.Clamp(yaw, -35f, 35f), -Mathf.Clamp(pitch, -33f, 33f)) / sensitivity;
            InputSystem.QueueDeltaStateEvent(mouse.delta, delta);
        }

        static async Awaitable Tap(Key key, float seconds = .12f)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Awaitable.WaitForSecondsAsync(seconds);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Awaitable.WaitForSecondsAsync(.14f);
        }

        static async Awaitable Click(Button button)
        {
            var rect = (RectTransform)button.transform;
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Awaitable.WaitForSecondsAsync(.10f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            await Awaitable.WaitForSecondsAsync(.10f);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        }

        static void Keys(params Key[] keys) =>
            InputState.Change(keyboard, new KeyboardState(keys.Where(key => key != Key.None).ToArray()), InputUpdateType.Dynamic);

        static async Awaitable Until(Func<bool> ready, string label, float seconds = 20)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!ready() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
            Require(ready(), label);
            Debug.Log("PHASE7 INPUT PASS " + label);
        }

        static void Require(bool condition, string description)
        {
            if (!condition) throw new InvalidOperationException(description);
        }

        static void Capture(string name)
        {
            if (FinalUiPlaybackCapture.Enabled) FinalUiPlaybackCapture.Save(name, uiDistance: 1);
        }
    }
}
