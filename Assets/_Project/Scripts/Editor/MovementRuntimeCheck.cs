using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class MovementRuntimeCheck
    {
        private static bool running;

        [MenuItem("TheLightHouse/QA/Check Movement Runtime")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().name != "MainMenu")
                throw new InvalidOperationException("Start Play Mode from MainMenu first.");
            if (running) return;
            running = true;
            var previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            var previousInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            var previousFocus = InputSystem.settings.backgroundBehavior;
            if (Application.isBatchMode)
            {
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            }
            var virtualKeyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("World repair runtime QA");
            var go = new GameObject("Movement QA player");
            go.SetActive(false);
            go.transform.SetParent(root.transform);
            go.transform.position = new Vector3(200f,.04f,0f);
            var view = new GameObject("Movement QA view");
            view.transform.SetParent(go.transform, false);
            view.transform.localPosition = Vector3.up * 1.62f;
            var camera = view.AddComponent<Camera>();
            view.AddComponent<UniversalAdditionalCameraData>();
            camera.enabled = false;
            var move = go.AddComponent<FirstPersonController>();
            var capsule = go.GetComponent<CharacterController>();
            var asset = Object.Instantiate(Resources.Load<InputActionAsset>("InputSystem_Actions"));
            var fields = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(FirstPersonController).GetField("inputActions", fields).SetValue(move, asset);
            typeof(FirstPersonController).GetField("cameraTransform", fields).SetValue(move, view.transform);
            GameObject Box(string name, Vector3 p, Vector3 size) {
                var value = GameObject.CreatePrimitive(PrimitiveType.Cube);
                value.name = name;
                value.transform.SetParent(root.transform);
                value.transform.SetPositionAndRotation(p, Quaternion.identity);
                value.transform.localScale = size;
                return value;
            }
            Box("Crouch and landing deck", new Vector3(200,-.25f,0), new Vector3(5,.5f,6));
            Box("Gap takeoff deck", new Vector3(200,-.25f,7.5f), new Vector3(5,.5f,3));
            Box("Gap landing deck", new Vector3(200,-.25f,13.4f), new Vector3(5,.5f,6));
            GameObject roof = null;
            go.SetActive(true);
            void Input(params Key[] keys) =>
                InputSystem.QueueStateEvent(virtualKeyboard, new KeyboardState(keys));
            void MoveTo(Vector3 point) {
                capsule.enabled = false;
                go.transform.position = point;
                capsule.enabled = true;
                Physics.SyncTransforms();
            }
            var report = new StringBuilder("# Runtime movement probes\n\n| Probe | Result | Measurement |\n|---|---|---|\n");
            void Record(string name, bool yes, string detail) => report.AppendLine($"| {name} | {(yes ? "Pass" : "Fail")} | {detail} |");
            float stateStart = Time.unscaledTime;
            int state = 0;
            float maxY = 0f;
            float loudest = 0f;
            void Measure(NoiseEmittedEvent message) { if (message.Source == go) loudest = Mathf.Max(loudest, message.Loudness); }
            GameEvents.NoiseEmitted += Measure;
            void Next() { state++; stateStart = Time.unscaledTime; }
            void Finish() {
                EditorApplication.update -= Tick;
                running = false;
                GameEvents.NoiseEmitted -= Measure;
                InputSystem.RemoveDevice(virtualKeyboard);
                Object.Destroy(root);
                Object.Destroy(asset);
                Application.runInBackground = previousBackground;
                if (Application.isBatchMode)
                {
                    InputSystem.settings.editorInputBehaviorInPlayMode = previousInput;
                    InputSystem.settings.backgroundBehavior = previousFocus;
                }
                Directory.CreateDirectory(WorldRepairAudit.ReportDirectory);
                File.WriteAllText(Path.Combine(WorldRepairAudit.ReportDirectory, "movement-runtime.md"), report.ToString());
            }
            void Tick() {
                try
                {
                    if (!EditorApplication.isPlaying) { Finish(); return; }
                    float elapsed = Time.unscaledTime - stateStart;
                    switch (state) {
                    case 0 when elapsed > .35f:
                        asset.RemoveAllBindingOverrides();
                        move.LockControls(camera, lockLook: true);
                        move.LockControls(move);
                        move.UnlockControls(camera);
                        bool oneLeft = !move.MovementEnabled;
                        move.UnlockControls(move);
                        Record("Independent movement lock release", oneLeft && move.MovementEnabled, "Two owners acquired and released in sequence");
                        Input(Key.C);
                        Next();
                        break;
                    case 1 when elapsed > .60f:
                        Record("Crouch input", capsule.height < 1.14f && view.transform.localPosition.y < 1.08f, $"Capsule {capsule.height:F2} m, eye {view.transform.localPosition.y:F2} m");
                        roof = Box("Crouch ceiling", new Vector3(200,1.38f,0), new Vector3(1.8f,.28f,1.8f));
                        Input();
                        Next();
                        break;
                    case 2 when elapsed > .55f:
                        Record("Stand attempt under 1.24 m ceiling", capsule.height < 1.14f, $"Capsule {capsule.height:F2} m");
                        Object.Destroy(roof);
                        Next();
                        break;
                    case 3 when elapsed > .55f:
                        Record("Stand after clearing ceiling", capsule.height >= 1.79f, $"Capsule {capsule.height:F2} m");
                        MoveTo(new Vector3(200,.05f,7.50f));
                        Next();
                        break;
                    case 4 when elapsed > .42f:
                        Input(Key.W);
                        Next();
                        break;
                    case 5 when elapsed > .32f:
                        Input(Key.W, Key.Space);
                        Next();
                        break;
                    case 6:
                        maxY = Mathf.Max(maxY, go.transform.position.y);
                        if (elapsed >= .10f) Input(Key.W);
                        if (elapsed > .82f) {
                            Input();
                            Record("Jump across 1.4 m gap", maxY > .65f && go.transform.position.z > 10.4f && move.Grounded,
                                $"Apex {maxY:F2} m, landing Z {go.transform.position.z:F2} m, grounded {move.Grounded}");
                            MoveTo(new Vector3(200,3.4f,0));
                            loudest = 0f;
                            Next();
                        }
                        break;
                    case 7 when elapsed > 1.15f:
                        Record("Hard landing and noise", move.Grounded && loudest >= 10f, $"Feet {go.transform.position.y:F2} m, loudest event {loudest:F1}");
                        MoveTo(new Vector3(200,-24f,0));
                        Next();
                        break;
                    case 8 when elapsed > .40f:
                        Record("Kill plane returns to safe ground", go.transform.position.y > -.1f && move.Grounded,
                            $"Returned to {go.transform.position:F2}");
                        Finish();
                        break;
                    }
                }
                catch (Exception failure)
                {
                    Record("Probe runner", false, failure.GetType().Name + " " + failure.Message);
                    Finish();
                }
            }
            EditorApplication.update += Tick;
        }
    }
}
