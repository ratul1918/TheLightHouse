using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class GameplayPropPlayModeValidation
    {
        const string Flag = "TheLightHouse.GameplayPropsPlay";

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += PlayModeChanged;

        [MenuItem("TheLightHouse/QA/Gameplay Props Play Mode")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act2.unity");
            SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }

        static async void PlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Flag, false)) return;
            SessionState.EraseBool(Flag);
            var previousBackground = InputSystem.settings.backgroundBehavior;
            var previousFocus = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            bool axePassed = false;
            bool crankPassed = false;
            try
            {
                await Awaitable.NextFrameAsync();
                try
                {
                    await Axe(keyboard, mouse);
                    axePassed = true;
                    Debug.Log("GAMEPLAY PROP AXE PASS — pickup, equip, block, direct swing stamina and holster.");
                }
                catch (Exception axeFailure) { Debug.LogException(axeFailure); }
                await SceneManager.LoadSceneAsync("Act3");
                await Awaitable.NextFrameAsync();
                await Crank();
                crankPassed = true;
                Debug.Log("GAMEPLAY PROP CRANK PASS — live grip motion, gauge and beacon blackout.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                InputSystem.settings.backgroundBehavior = previousBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = previousFocus;
                if (Application.isBatchMode) EditorApplication.Exit(axePassed && crankPassed ? 0 : 1);
                else EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable Axe(Keyboard keyboard, Mouse mouse)
        {
            var pickup = Object.FindObjectsByType<Pickup>().Single(item => item.ItemId == CampaignAxeEquipment.ItemId);
            var inventory = Object.FindAnyObjectByType<Inventory>();
            var combat = Object.FindAnyObjectByType<AxeCombat>();
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            for (int i = 0; i < 60 && player.InteractionBlocked; i++)
                await Awaitable.NextFrameAsync();
            Check(!player.InteractionBlocked, "live Act 2 player is unlocked");
            Check(!inventory.Contains(CampaignAxeEquipment.ItemId) && !combat.enabled, "starts without equipped axe");
            pickup.Interact();
            Check(inventory.Contains(CampaignAxeEquipment.ItemId) && !pickup.gameObject.activeSelf, "existing pickup and inventory");
            InputState.Change(keyboard, new KeyboardState(Key.Digit2), InputUpdateType.Dynamic);
            await Awaitable.WaitForSecondsAsync(.12f);
            Check(combat.enabled, $"2 equips axe (key={keyboard.digit2Key.isPressed}, blocked={player.InteractionBlocked})");
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
            mouse.MakeCurrent();
            InputState.Change(mouse, new MouseState().WithButton(MouseButton.Right), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(combat.IsBlocking, "existing block input");
            InputState.Change(mouse, new MouseState(), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            var stamina = Object.FindAnyObjectByType<PlayerStamina>();
            float before = stamina.Current;
            // The light swing owner runs in Play Mode without relying on editor mouse edge timing.
            var swing = typeof(AxeCombat).GetMethod("ExecuteLightSwing", BindingFlags.Instance | BindingFlags.NonPublic);
            combat.StartCoroutine((System.Collections.IEnumerator)swing.Invoke(combat, null));
            Check(stamina.Current < before, "existing light swing spends stamina");
            await Awaitable.WaitForSecondsAsync(.85f);
            InputState.Change(keyboard, new KeyboardState(Key.Digit2), InputUpdateType.Dynamic);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Check(!combat.enabled, "2 holsters axe");
            InputState.Change(keyboard, new KeyboardState(), InputUpdateType.Dynamic);
        }

        static async Awaitable Crank()
        {
            var lamp = Object.FindAnyObjectByType<LampController>();
            var crank = Object.FindAnyObjectByType<CrankStation>();
            var visual = GameObject.Find("Production EmergencyDynamo").GetComponent<GameplayPropVisual>();
            var shaft = visual.Anchor("CrankShaft");
            var gauge = visual.Anchor("GaugeNeedle");
            var shaftRest = shaft.localRotation;
            var dialRest = gauge.localRotation;
            GameEvents.RaiseStoryBeatTriggered(new("A3-B02"));
            Check(lamp.ChargeMode, "flooded generator hands off to charge mode");
            lamp.SetCharge(.35f);
            // The assisted hold has a time threshold. A rotating shaft can return to rest between samples.
            float started = Time.time;
            float deadline = Time.realtimeSinceStartup + 6f;
            float excursion = 0f;
            while (Time.time - started < 1.2f && Time.realtimeSinceStartup < deadline)
            {
                crank.Interact();
                await Awaitable.NextFrameAsync();
                excursion = Mathf.Max(excursion, Quaternion.Angle(shaftRest, shaft.localRotation));
            }
            Debug.Log($"GAMEPLAY PROP crank hold={Time.time-started:F3}s excursion={excursion:F1} angle={crank.PresentationAngle:F1} speed={crank.Speed:F2}");
            Check(excursion > 1f, "authored crank motion");
            Check(Quaternion.Angle(dialRest, gauge.localRotation) > 1f, "gauge follows charge");
            crank.StopInteract();
            lamp.SetCharge(0);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            var lens = GameObject.Find("Production FresnelBeacon").GetComponent<GameplayPropVisual>();
            var glass = lens.Anchor("GlassRings").GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            glass.GetPropertyBlock(block);
            Check(block.GetColor("_EmissionColor").maxColorComponent == 0, "beacon extinguishes with lamp");
        }

        static void Check(bool passed, string label)
        {
            if (!passed) throw new InvalidOperationException(label);
        }
    }
}
