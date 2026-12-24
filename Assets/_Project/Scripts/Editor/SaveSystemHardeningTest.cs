using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class SaveSystemHardeningTest
    {
        public sealed class SaveTestReport
        {
            public bool AllPassed = true;
            public bool Slot1Passed;
            public bool Slot2Passed;
            public bool Slot3Passed;
            public bool CorruptedSaveRecoveryPassed;
            public bool FallbackRecoveryPassed;
            public bool FailedWriteRecoveryPassed;
            public bool CheckpointSaveRestorePassed;
            public bool RestartSceneStatePassed;
            public bool OfflineCloudSyncPassed;
            public bool CloudTimingRaceResolved;
            public System.Collections.Generic.List<string> Logs = new();
            public System.Collections.Generic.List<string> Errors = new();
        }

        public static SaveTestReport RunAllTests()
        {
            var report = new SaveTestReport();
            string scratch = Path.Combine(Application.persistentDataPath, "save-qa-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(scratch);
            var go = new GameObject("SaveSystem_Test", typeof(SaveSystem));
            var saveSystem = go.GetComponent<SaveSystem>();
            typeof(SaveSystem).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(saveSystem, null);

            try
            {
                typeof(SaveSystem).GetField("prefix", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(saveSystem, scratch + Path.DirectorySeparatorChar);
                TestDiscoveryReceipts(saveSystem, report, scratch);
                TestSlots(saveSystem, report);
                TestCorruptedSaveRecovery(saveSystem, report, scratch);
                TestFallbackRecovery(saveSystem, report, scratch);
                TestFailedWrite(saveSystem, report, scratch);
                TestCheckpointSaveRestore(saveSystem, report);
                TestRestartSceneState(saveSystem, report);
                TestOfflineCloudSync(saveSystem, report);
                TestCloudTimingRaceResolved(saveSystem, report);
            }
            catch (Exception ex)
            {
                report.AllPassed = false;
                report.Errors.Add($"Unhandled Exception: {ex.Message}\n{ex.StackTrace}");
            }
            finally
            {
                typeof(SaveSystem).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(saveSystem, null);
                UnityEngine.Object.DestroyImmediate(go);
                Directory.Delete(scratch, true);
            }

            report.AllPassed = report.Errors.Count == 0 && report.Slot1Passed &&
                               report.Slot2Passed &&
                               report.Slot3Passed &&
                               report.CorruptedSaveRecoveryPassed &&
                               report.FallbackRecoveryPassed && report.FailedWriteRecoveryPassed &&
                               report.CheckpointSaveRestorePassed &&
                               report.RestartSceneStatePassed &&
                               report.OfflineCloudSyncPassed &&
                               report.CloudTimingRaceResolved;

            Debug.Log($"<color=#44FF88>[SaveSystem Hardening Test Complete]</color> Success: {report.AllPassed}\n" +
                      $"Slots (1,2,3): {report.Slot1Passed}, {report.Slot2Passed}, {report.Slot3Passed}\n" +
                      $"Corrupted Recovery: {report.CorruptedSaveRecoveryPassed}\n" +
                      $"Fallback Recovery: {report.FallbackRecoveryPassed}\n" +
                      $"Checkpoint & Restart: {report.CheckpointSaveRestorePassed}, {report.RestartSceneStatePassed}\n" +
                      $"Offline & Cloud Race: {report.OfflineCloudSyncPassed}, {report.CloudTimingRaceResolved}");

            return report;
        }

        private static void TestDiscoveryReceipts(SaveSystem save, SaveTestReport report, string scratch)
        {
            const BindingFlags fields = BindingFlags.Instance | BindingFlags.NonPublic;
            const string discovery = "chart/room/boat-shed";
            save.SetCurrentSlot(1);
            var snapshot = typeof(SaveSystem).GetMethod("Snapshot", fields)
                .Invoke(save, new object[] { "Act1", "start", true });
            typeof(GameSaveData).GetField("mission", fields).SetValue(save.Data, snapshot);
            if (!save.Save()) throw new IOException("Could not stage checkpoint receipt test.");
            typeof(SaveSystem).GetMethod("DiscoverChartEntry", fields).Invoke(save, new object[] { discovery });
            var drift = JsonUtility.ToJson(save.Data);
            typeof(SaveSystem).GetMethod("WriteLocalSave", fields).Invoke(save, null);
            string path = Path.Combine(scratch, "thelighthouse-save.json");
            if (File.ReadAllText(path).Contains(discovery))
                report.Errors.Add("A cloud receipt wrote an uncommitted discovery.");
            save.DeleteSlotFiles(1);
            File.WriteAllText(path, drift);
            if (!save.TryPreviewSlot(1, out var recovered) || recovered.flags.Contains(discovery))
                report.Errors.Add("An old receipt with discovery drift did not recover the committed flags.");
            File.WriteAllText(path, drift.Replace(discovery, "A4-B05"));
            if (save.TryPreviewSlot(1, out _))
                report.Errors.Add("A mismatched story flag was accepted as discovery drift.");
            save.DeleteSlotFiles(1);
        }

        private static void TestSlots(SaveSystem save, SaveTestReport report)
        {
            for (int slot = 1; slot <= 3; slot++)
            {
                if (slot > 1) save.Data.cloudRevision = 99;
                save.SetCurrentSlot(slot);
                if (save.Data.slotIndex != slot || save.Data.cloudRevision != 0)
                    report.Errors.Add($"Empty slot {slot} inherited another slot's checkpoint or revision.");
                save.NewGame();
                save.Data.act = $"Act{slot}";
                save.Data.checkpointId = $"checkpoint-slot-{slot}";
                save.Save();

                if (!save.HasSlotSave(slot))
                {
                    report.Errors.Add($"Slot {slot} HasSlotSave returned false after Save()");
                    continue;
                }

                // Verify reloading
                save.SetCurrentSlot(slot);
                if (save.Data.act == $"Act{slot}" && save.Data.checkpointId == $"checkpoint-slot-{slot}")
                {
                    if (slot == 1) report.Slot1Passed = true;
                    if (slot == 2) report.Slot2Passed = true;
                    if (slot == 3) report.Slot3Passed = true;
                    report.Logs.Add($"Slot {slot} verified: Act={save.Data.act}, Checkpoint={save.Data.checkpointId}");
                }
                else
                {
                    report.Errors.Add($"Slot {slot} reload mismatch: Act={save.Data.act}");
                }
            }
        }

        private static void TestCorruptedSaveRecovery(SaveSystem save, SaveTestReport report, string scratch)
        {
            save.SetCurrentSlot(2);
            save.Data.act = "Act2";
            save.Data.checkpointId = "valid-before-corruption";
            save.Save();
            // Save second time to rotate "valid-before-corruption" into .bak
            save.Save();

            string primaryPath = Path.Combine(scratch, "thelighthouse-save-slot2.json");

            // Intentionally corrupt primary save with broken/truncated JSON
            File.WriteAllText(primaryPath, "{\"act\": \"Act2\", \"checkpointId\": \"BROKEN_JSON_GARBAGE{{{{!!");

            // Attempt to load
            bool loaded = save.Load();

            if (loaded && save.Data.checkpointId == "valid-before-corruption")
            {
                report.CorruptedSaveRecoveryPassed = true;
                report.Logs.Add("Corrupted primary save automatically detected and recovered from valid .bak file.");
            }
            else
            {
                report.Errors.Add($"Corrupted save recovery failed. Loaded: {loaded}, Checkpoint: {save.Data.checkpointId}");
            }
        }

        private static void TestFallbackRecovery(SaveSystem save, SaveTestReport report, string scratch)
        {
            int slot = 3;
            save.SetCurrentSlot(slot);
            string primaryPath = Path.Combine(scratch, $"thelighthouse-save-slot{slot}.json");
            string bakPath = primaryPath + ".bak";
            string fallbackPath = Path.Combine(scratch, $"fallback-save-slot{slot}.json");

            // Write emergency fallback file
            var emergencySave = new GameSaveData { act = "Act3", checkpointId = "emergency-checkpoint" };
            File.WriteAllText(fallbackPath, JsonUtility.ToJson(emergencySave, true));

            // Corrupt or delete primary and backup
            File.WriteAllText(primaryPath, "CORRUPTED");
            if (File.Exists(bakPath)) File.WriteAllText(bakPath, "CORRUPTED_BAK");

            bool loaded = save.Load();
            if (loaded && save.Data.checkpointId == "emergency-checkpoint")
            {
                report.FallbackRecoveryPassed = true;
                report.Logs.Add("Emergency fallback save successfully recovered when both primary and backup were corrupted.");
            }
            else
            {
                report.Errors.Add($"Emergency fallback recovery failed. Loaded: {loaded}, Checkpoint: {save.Data.checkpointId}");
            }
        }

        private static void TestFailedWrite(SaveSystem save, SaveTestReport report, string scratch)
        {
            save.SetCurrentSlot(1);
            string expected = save.Data.checkpointId;
            Directory.CreateDirectory(Path.Combine(scratch,"thelighthouse-save.json.tmp"));
            Directory.CreateDirectory(Path.Combine(scratch,"fallback-save-slot1.json.tmp"));
            try
            {
                save.Data.checkpointId = "uncommitted";
                report.FailedWriteRecoveryPassed = !save.Save() && save.Load() && save.Data.checkpointId == expected;
                if (!report.FailedWriteRecoveryPassed) report.Errors.Add("A failed write replaced the previous checkpoint.");
            }
            finally
            {
                Directory.Delete(Path.Combine(scratch,"thelighthouse-save.json.tmp"));
                Directory.Delete(Path.Combine(scratch,"fallback-save-slot1.json.tmp"));
            }
        }

        private static void TestCheckpointSaveRestore(SaveSystem save, SaveTestReport report)
        {
            save.SetCurrentSlot(1);
            Vector3 testPos = new Vector3(14.5f, 3.2f, -8.7f);
            GameEvents.RaiseCheckpointReached(new CheckpointReachedEvent("storm-stairs-landing", testPos));

            if (save.Data.checkpointId == "storm-stairs-landing" && Vector3.Distance(save.Data.checkpoint, testPos) < 0.01f)
            {
                report.CheckpointSaveRestorePassed = true;
                report.Logs.Add($"Checkpoint event correctly recorded: {save.Data.checkpointId} at {save.Data.checkpoint}");
            }
            else
            {
                report.Errors.Add($"Checkpoint mismatch: {save.Data.checkpointId} vs storm-stairs-landing");
            }
        }

        private static void TestRestartSceneState(SaveSystem save, SaveTestReport report)
        {
            save.SetCurrentSlot(1);
            save.Data.options.sensitivity = 1.35f;
            save.Data.options.volume = 0.75f;
            save.Data.options.masterVolume = 1f;
            save.Save();

            save.RestoreSceneState();
            var audioOptions = (GameOptionsData)typeof(GameSettingsManager)
                .GetProperty("ActiveAudioOptions", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            float listenerVolume = Resources.Load<UnityEngine.Audio.AudioMixer>("GameAudioMixer") ? 1f : .75f;
            if (Mathf.Approximately(audioOptions.volume, .75f) && Mathf.Approximately(AudioListener.volume, listenerVolume))
            {
                report.RestartSceneStatePassed = true;
                report.Logs.Add("RestoreSceneState applied the saved volume through the active audio route.");
            }
            else
            {
                report.Errors.Add($"Restored audio volume: {audioOptions.volume}; listener: {AudioListener.volume}.");
            }
        }

        private static void TestOfflineCloudSync(SaveSystem save, SaveTestReport report)
        {
            // Test LoadWithCloudSync without active cloud connection
            bool called = false;
            bool successResult = false;
            save.LoadWithCloudSync(success =>
            {
                called = true;
                successResult = success;
            });

            if (called && successResult)
            {
                report.OfflineCloudSyncPassed = true;
                report.Logs.Add("LoadWithCloudSync completed immediately in offline mode using local recovery.");
            }
            else
            {
                report.Errors.Add($"Offline cloud sync failed: called={called}, success={successResult}");
            }
        }

        private static void TestCloudTimingRaceResolved(SaveSystem save, SaveTestReport report)
        {
            // Simulate newer cloud save arriving
            save.SetCurrentSlot(1);
            save.Data.act = "Act1";
            save.Data.version = 1;
            save.Data.updatedAt = DateTime.UtcNow.AddHours(-2).ToString("O");
            save.Save();

            var remoteCloudPayload = new CloudSavePayload
            {
                act = "Act4",
                checkpoint = "cloud-cellar-reveal",
                version = 10,
                updatedAt = DateTime.UtcNow.ToString("O"),
                itemsJson = "{\"values\":[\"CraneRoomKey\"]}",
                pagesJson = "{\"values\":[\"marguerite\"]}",
                flagsJson = "{\"values\":[\"A4-B01\"]}",
                optionsJson = "{}"
            };

            // Call MergeCloud
            var mergeMethod = typeof(SaveSystem).GetMethod("MergeCloud", BindingFlags.NonPublic | BindingFlags.Instance);
            string original = JsonUtility.ToJson(save.Data);
            foreach (var invalid in new[] { "blank checkpoint", "wrong slot", "missing inventory", "invalid revision" })
            {
                var copy = JsonUtility.FromJson<CloudSavePayload>(JsonUtility.ToJson(remoteCloudPayload));
                switch (invalid)
                {
                    case "blank checkpoint": copy.checkpoint = " "; break;
                    case "wrong slot": copy.slotIndex = 2; break;
                    case "missing inventory": copy.itemsJson = "{}"; break;
                    case "invalid revision": copy.version = 0; break;
                }
                if (mergeMethod?.Invoke(save, new object[] { copy }) is not false || original != JsonUtility.ToJson(save.Data))
                    report.Errors.Add($"Invalid cloud save changed local progress: {invalid}");
                else Debug.Log("SAVE REJECTION PASS " + invalid);
            }
            mergeMethod?.Invoke(save, new object[] { remoteCloudPayload });

            if (save.Data.act == "Act4" && save.Data.checkpointId == "cloud-cellar-reveal" && save.Data.items.Contains("CraneRoomKey"))
            {
                report.CloudTimingRaceResolved = true;
                report.Logs.Add("Cloud merge correctly prioritizes newer cloud save (Act4) over older local save (Act1).");
            }
            else
            {
                report.Errors.Add($"Cloud merge selection failed: Act={save.Data.act}");
            }
        }
    }
}
