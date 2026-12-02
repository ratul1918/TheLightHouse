#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TheLightHouse
{
    public static class TorchPlaymodeChecks
    {
        private static IEnumerator _checks;
        private static Keyboard _keyboard;
        private static double _deadline;
        private static string _report;
        private static InputSettings.BackgroundBehavior _background;

        [MenuItem("TheLightHouse/Checks/Pocket Torch (Play Mode)")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
            if (_checks != null) return;
            Time.timeScale = 1f;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _keyboard = InputSystem.AddDevice<Keyboard>("TorchChecks");
            _report = "Pocket torch checks\n";
            _checks = Check();
            _deadline = EditorApplication.timeSinceStartup + 30;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > _deadline) throw new Exception("Timed out waiting for gameplay frames.");
                if (_checks.MoveNext()) return;
                Finish();
            }
            catch (Exception e) { _report += "FAIL: " + e.Message + "\n"; Finish(); }
        }

        private static void Finish()
        {
            Time.timeScale = 1f;
            EditorApplication.update -= Tick;
            (_checks as IDisposable)?.Dispose(); _checks = null;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/torch-checks.txt", _report);
            Debug.Log(_report);
        }

        private static void Require(bool condition, string label)
        {
            if (!condition) throw new Exception(label);
            _report += "PASS: " + label + "\n";
        }

        private static IEnumerable Press()
        {
            Cursor.lockState = CursorLockMode.Locked;
            InputState.Change(_keyboard, new KeyboardState(Key.F), InputUpdateType.Dynamic);
            yield return null;
            InputState.Change(_keyboard, new KeyboardState(), InputUpdateType.Dynamic);
        }

        private static IEnumerator Check()
        {
            var hands = UnityEngine.Object.FindAnyObjectByType<FPVFlashlightHandsController>();
            Require(hands != null, "FPV rig exists");
            Require(!hands.IsEquipped && !hands.IsOn, "Start with empty hands and the beam off");
            foreach (var step in Press()) yield return step;
            while (hands.IsTransitioning) yield return null;
            Require(hands.IsEquipped && hands.IsOn, "F draws and lights the torch");
            hands.TriggerFlicker(2f, 8);
            foreach (var step in Press()) yield return step;
            while (hands.IsTransitioning) yield return null;
            Require(!hands.IsEquipped && !hands.IsOn, "F pockets the torch");
            Require(hands.GetComponentsInChildren<Light>(true).All(l => !l.enabled), "Pocketed flicker leaves every light off");
            Time.timeScale = 0f;
            foreach (var step in Press()) yield return step;
            Require(!hands.IsEquipped && !hands.IsTransitioning, "Pause blocks the toggle");
            Time.timeScale = 1f;
            GameEvents.RaiseReadingStateChanged(new ReadingStateChangedEvent(true, 1f, 1f));
            foreach (var step in Press()) yield return step;
            Require(!hands.IsEquipped && !hands.IsTransitioning, "Reading blocks the toggle");
            GameEvents.RaiseReadingStateChanged(new ReadingStateChangedEvent(false, 1f, 1f));
            foreach (var step in Press()) yield return step;
            while (hands.IsTransitioning) yield return null;
            Require(hands.IsEquipped && hands.IsOn, "Normal input resumes after reading");
            hands.enabled = false;
            Require(hands.GetComponentsInChildren<Light>(true).All(l => !l.enabled), "Disabling controller extinguishes lights");
            hands.enabled = true;
            Require(hands.IsOn, "Re-enabling restores equipped state");
            foreach (var step in Press()) yield return step;
            while (hands.IsTransitioning) yield return null;
        }
    }
}
#endif
