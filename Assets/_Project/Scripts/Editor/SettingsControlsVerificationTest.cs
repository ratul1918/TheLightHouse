using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace TheLightHouse.EditorTests
{
    public static class SettingsControlsVerificationTest
    {
        [MenuItem("The LightHouse/Verification/Run Controls and Settings Tests")]
        public static string RunTests()
        {
            var results = new List<string>();
            bool allPassed = true;

            void Assert(bool condition, string testName, string detail = "")
            {
                if (condition)
                {
                    results.Add($"[PASS] {testName} {detail}".Trim());
                }
                else
                {
                    results.Add($"[FAIL] {testName} {detail}".Trim());
                    allPassed = false;
                }
            }

            try
            {
                // Ensure MainMenu scene is loaded
                EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");

                var inputAsset = Resources.Load<InputActionAsset>("InputSystem_Actions");
                Assert(inputAsset != null, "Load Input Actions Asset", "InputSystem_Actions found in Resources");

                // ----------------------------------------------------
                // 1. Interactive Rebinding & Persistence Test
                // ----------------------------------------------------
                var entries = InputRebindManager.GetRebindEntries(inputAsset);
                Assert(entries.Count >= 10, "Enumerate Rebindable Actions", $"Found {entries.Count} actions");

                var moveUp = entries.Find(e => e.actionName == "Move" && e.bindingPart == "up");
                Assert(moveUp != null, "Find Move Forward Binding", $"Initial display: {moveUp?.currentDisplay}");

                var interact = entries.Find(e => e.actionName == "Interact");
                Assert(interact != null, "Find Interact Binding", $"Initial display: {interact?.currentDisplay}");

                // Apply manual override to Move Forward -> I (<Keyboard>/i)
                InputRebindManager.ApplyManualOverride(inputAsset, "Move", moveUp.bindingIndex, "<Keyboard>/i");
                var updatedEntries = InputRebindManager.GetRebindEntries(inputAsset);
                var remappedMoveUp = updatedEntries.Find(e => e.actionName == "Move" && e.bindingPart == "up");
                Assert(remappedMoveUp != null && remappedMoveUp.currentDisplay == "I", "Remap Move Forward to 'I'", $"New display: {remappedMoveUp?.currentDisplay}");

                // Apply manual override to Interact -> G (<Keyboard>/g)
                InputRebindManager.ApplyManualOverride(inputAsset, "Interact", interact.bindingIndex, "<Keyboard>/g");
                updatedEntries = InputRebindManager.GetRebindEntries(inputAsset);
                var remappedInteract = updatedEntries.Find(e => e.actionName == "Interact");
                Assert(remappedInteract != null && remappedInteract.currentDisplay.Contains("G"), "Remap Interact to 'G'", $"New display: {remappedInteract?.currentDisplay}");

                // Verify persistence to PlayerPrefs and GameOptionsData
                string savedPrefs = PlayerPrefs.GetString(InputRebindManager.PrefsKey, "");
                Assert(!string.IsNullOrEmpty(savedPrefs) && savedPrefs.Contains("<Keyboard>/i"), "Persist Rebindings to PlayerPrefs", "Overrides saved to disk");

                // Test reloading overrides into fresh asset state
                inputAsset.RemoveAllBindingOverrides();
                var resetEntries = InputRebindManager.GetRebindEntries(inputAsset);
                var resetMoveUp = resetEntries.Find(e => e.actionName == "Move" && e.bindingPart == "up");
                Assert(resetMoveUp != null && resetMoveUp.currentDisplay == "W", "Clear Overrides in Memory", "Reset to W");

                InputRebindManager.LoadOverrides(inputAsset);
                var reloadedEntries = InputRebindManager.GetRebindEntries(inputAsset);
                var reloadedMoveUp = reloadedEntries.Find(e => e.actionName == "Move" && e.bindingPart == "up");
                Assert(reloadedMoveUp != null && reloadedMoveUp.currentDisplay == "I", "Load Overrides from Persistence", "Restored to I");

                // Test Reset Single Binding
                InputRebindManager.ResetBinding(inputAsset, "Interact", interact.bindingIndex);
                var singleResetEntries = InputRebindManager.GetRebindEntries(inputAsset);
                var singleResetInteract = singleResetEntries.Find(e => e.actionName == "Interact");
                Assert(singleResetInteract != null && singleResetInteract.currentDisplay.Contains("E"), "Reset Single Binding (Interact)", "Restored to E");

                // Test Reset All Bindings
                InputRebindManager.ResetAllBindings(inputAsset);
                var allResetEntries = InputRebindManager.GetRebindEntries(inputAsset);
                var allResetMoveUp = allResetEntries.Find(e => e.actionName == "Move" && e.bindingPart == "up");
                Assert(allResetMoveUp != null && allResetMoveUp.currentDisplay == "W", "Reset All Controls to Default", "Move Forward restored to W");

                // ----------------------------------------------------
                // 2. Settings Controls Gameplay & Engine State Verification
                // ----------------------------------------------------
                var settingsMgr = GameSettingsManager.Instance;
                if (!settingsMgr)
                {
                    var go = new GameObject("GameSettingsManager");
                    settingsMgr = go.AddComponent<GameSettingsManager>();
                }
                Assert(settingsMgr != null, "GameSettingsManager Instance", "Active and responsive");

                // Audio Settings
                settingsMgr.UpdateOptions(o =>
                {
                    o.volume = 0.65f;
                    o.masterVolume = 0.75f;
                    o.musicVolume = 0.5f;
                    o.sfxVolume = 0.8f;
                    o.dialogueVolume = 0.9f;
                    o.ambienceVolume = 0.4f;
                });
                var mixer = Resources.Load<AudioMixer>("GameAudioMixer");
                if (mixer)
                {
                    bool masterExposed = mixer.GetFloat("MasterVolume", out float masterDb);
                    Assert(masterExposed && Mathf.Approximately(AudioListener.volume, 1f),
                        "Master mixer parameter and unity listener gain", $"Master exposed={masterExposed}, listener={AudioListener.volume:F2}");
                    if (Application.isPlaying)
                        Assert(Mathf.Abs(masterDb - 20f * Mathf.Log10(.65f)) < .01f,
                            "Master mixer gain applied", $"Master={masterDb:F2} dB");
                    bool hasMusicParam = mixer.GetFloat("MusicVolume", out float musicDb);
                    Assert(hasMusicParam, "Music AudioMixer Exposed Parameter", "Parameter 'MusicVolume' verified on GameAudioMixer");
                }
                else
                {
                    Assert(false, "AudioMixer Resource Load", "GameAudioMixer.mixer not found in Resources");
                }

                // Display Settings
                const BindingFlags internalStatic = BindingFlags.NonPublic | BindingFlags.Static;
                var displayOptions = typeof(GameSettingsManager).Assembly.GetType("TheLightHouse.DisplayOptions");
                var recommendSize = (Func<Vector2Int, Vector2Int>)displayOptions.GetMethod("RecommendSize", internalStatic)
                    .CreateDelegate(typeof(Func<Vector2Int, Vector2Int>));
                var recommendQuality = (Func<bool, int, int, int>)typeof(GameSettingsManager)
                    .GetMethod("RecommendQuality", internalStatic).CreateDelegate(typeof(Func<bool, int, int, int>));
                Assert(recommendSize(new Vector2Int(3840, 2160)) == new Vector2Int(1920, 1080),
                    "4K monitor defaults to Full HD output", "3840×2160 remains a manual choice");
                Assert(recommendSize(new Vector2Int(2560, 1600)) == new Vector2Int(1920, 1200),
                    "Retina-style desktop retains its 16:10 aspect ratio");
                Assert(recommendSize(new Vector2Int(3440, 1440)) == new Vector2Int(2560, 1070),
                    "Ultrawide desktop retains its aspect ratio within the output budget");
                Assert(recommendSize(new Vector2Int(1366, 768)) == new Vector2Int(1366, 768),
                    "Smaller desktop retains its supported resolution");
                Assert(recommendQuality(true, 8192, 0) == 1 && recommendQuality(true, 16384, 0) == 2,
                    "Apple Silicon Auto uses unified memory", "8 GB selects Medium and 16 GB selects High");
                Assert(recommendQuality(false, 8192, 1024) == 0 &&
                    recommendQuality(false, 8192, 2048) == 1 && recommendQuality(false, 16384, 8192) == 2,
                    "PC Auto uses system and reported graphics memory");
                settingsMgr.UpdateOptions(o =>
                {
                    o.qualityPreset = 0;
                    o.vSync = true;
                    o.frameRateLimit = 60;
                    o.renderScale = 0.85f;
                    o.fov = 75f;
                    o.brightness = 1.2f;
                });
                Assert(QualitySettings.vSyncCount == 1, "VSync Setting Applied", "vSyncCount=1");
                Assert(Application.targetFrameRate == 60, "Frame Rate Limit Applied", "targetFrameRate=60");

                var lowPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert(lowPipeline && Mathf.Approximately(lowPipeline.renderScale, 0.75f),
                    "Low preset caps URP render scale", $"renderScale={lowPipeline?.renderScale}");

                settingsMgr.UpdateOptions(o => o.qualityPreset = 1);
                var macPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert(macPipeline && Mathf.Approximately(macPipeline.renderScale, 0.85f),
                    "Mac preset applies requested URP render scale", $"renderScale={macPipeline?.renderScale}");

                settingsMgr.UpdateOptions(o => o.renderScale = 1f);
                Assert(macPipeline && Mathf.Approximately(macPipeline.renderScale, .90f),
                    "Medium caps internal shading resolution", $"renderScale={macPipeline?.renderScale}");
                Assert(lowPipeline && lowPipeline.supportsCameraDepthTexture && !lowPipeline.supportsCameraOpaqueTexture,
                    "Low retains depth without copying camera color", $"pipeline={lowPipeline?.name}");
                settingsMgr.UpdateOptions(o => o.qualityPreset = 2);
                var highPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert(highPipeline && highPipeline.name == "PC_RPAsset" && Mathf.Approximately(highPipeline.renderScale, 1f),
                    "High uses full internal resolution on desktop", $"pipeline={highPipeline?.name}");
                settingsMgr.UpdateOptions(o => o.qualityPreset = 3);
                var ultraPipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                Assert(ultraPipeline && ultraPipeline.name == "URP_Ultra" && Mathf.Approximately(ultraPipeline.renderScale, 1f),
                    "Ultra resolves the authored full-scale pipeline", $"pipeline={ultraPipeline?.name}");
                Assert(lowPipeline && macPipeline && ultraPipeline && !lowPipeline.enableLODCrossFade &&
                    !macPipeline.enableLODCrossFade && !ultraPipeline.enableLODCrossFade,
                    "Scalable desktop tiers strip unused LOD cross-fade variants", "Existing production LODs use None");

                // Camera FOV
                var dummyCam = new GameObject("TestCam").AddComponent<Camera>();
                dummyCam.tag = "MainCamera";
                settingsMgr.ApplyAll(settingsMgr.CurrentOptions);
                Assert(Mathf.Approximately(dummyCam.fieldOfView, 75f), "Camera Field of View Applied", $"FOV={dummyCam.fieldOfView}");
                Object.DestroyImmediate(dummyCam.gameObject);

                // Player Sensitivity and Invert Y
                var dummyPlayer = new GameObject("TestPlayer");
                var charController = dummyPlayer.AddComponent<CharacterController>();
                var fpc = dummyPlayer.AddComponent<FirstPersonController>();
                var camTransform = new GameObject("CamTransform").transform;
                camTransform.SetParent(dummyPlayer.transform);
                var fpcSerialized = new SerializedObject(fpc);
                fpcSerialized.FindProperty("cameraTransform").objectReferenceValue = camTransform;
                fpcSerialized.FindProperty("inputActions").objectReferenceValue = inputAsset;
                fpcSerialized.ApplyModifiedProperties();

                settingsMgr.UpdateOptions(o =>
                {
                    o.sensitivity = 1.75f;
                    o.invertY = true;
                    o.cameraBob = false;
                });
                settingsMgr.ApplyAll(settingsMgr.CurrentOptions);

                float lookSens = fpc.LookSensitivityMultiplier;
                bool invY = fpc.InvertY;
                Assert(Mathf.Approximately(lookSens, 1.75f), "Mouse Sensitivity Applied to Controller", $"lookSensitivityMultiplier={lookSens}");
                Assert(invY == true, "Invert Y Applied to Controller", $"invertY={invY}");

                Object.DestroyImmediate(dummyPlayer);

                // Accessibility: Reduced Storm
                var dummyAccessGo = new GameObject("AccessibilityObj");
                var accessOptions = dummyAccessGo.AddComponent<AccessibilityOptions>();
                settingsMgr.UpdateOptions(o => o.reducedStorm = true);
                settingsMgr.ApplyAll(settingsMgr.CurrentOptions);
                Assert(accessOptions.Reduced == true, "Reduced Storm Accessibility Applied", $"Reduced={accessOptions.Reduced}");

                settingsMgr.UpdateOptions(o => o.reducedStorm = false);
                settingsMgr.ApplyAll(settingsMgr.CurrentOptions);
                Assert(accessOptions.Reduced == false, "Full Storm Accessibility Applied", $"Reduced={accessOptions.Reduced}");
                Object.DestroyImmediate(dummyAccessGo);

                // ----------------------------------------------------
                // 3. SettingsMenuUI Interactive Controls Tab Verification
                // ----------------------------------------------------
                var settingsMenu = Object.FindAnyObjectByType<SettingsMenuUI>(FindObjectsInactive.Include);
                Assert(settingsMenu != null, "Find SettingsMenuUI in MainMenu Scene", "UI component present");

                if (settingsMenu != null)
                {
                    settingsMenu.Open();
                    settingsMenu.SelectTab(SettingsMenuUI.Tab.Controls);

                    var menuSo = new SerializedObject(settingsMenu);
                    var rebindScrollRootProp = menuSo.FindProperty("rebindScrollRoot");
                    var rootGo = rebindScrollRootProp != null ? rebindScrollRootProp.objectReferenceValue as GameObject : null;
                    if (!rootGo)
                    {
                        var controlsTabGo = menuSo.FindProperty("controlsTab").objectReferenceValue as GameObject;
                        if (controlsTabGo)
                        {
                            var foundRoot = controlsTabGo.transform.Find("RebindPanel");
                            if (foundRoot) rootGo = foundRoot.gameObject;
                        }
                    }

                    Assert(rootGo != null && rootGo.activeInHierarchy, "Dynamic Rebind UI Instantiated in Controls Tab", "RebindPanel generated with uGUI ScrollView");

                    var scrollRect = rootGo?.GetComponentInChildren<UnityEngine.UI.ScrollRect>();
                    Assert(scrollRect != null, "ScrollRect Created for Rebind Actions", "Scrollable container active");

                    var rowCount = rootGo?.GetComponentsInChildren<UnityEngine.UI.Button>().Length ?? 0;
                    Assert(rowCount >= 10, "Rebind Buttons Generated for Controls", $"Found {rowCount} buttons in RebindPanel");

                    settingsMenu.Close();
                }

                // Restore default options
                settingsMgr.ResetToDefaults();
            }
            catch (System.Exception ex)
            {
                results.Add($"[EXCEPTION] {ex.Message}\n{ex.StackTrace}");
                allPassed = false;
            }

            string report = (allPassed ? "=== ALL TESTS PASSED ===\n" : "=== SOME TESTS FAILED ===\n") + string.Join("\n", results);
            Debug.Log(report);
            return report;
        }
    }
}
