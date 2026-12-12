using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class ArrivalEchoRegression
    {
        const string Session = "TheLightHouse.ArrivalEchoRegression";

        [InitializeOnLoadMethod]
        static void Init() => EditorApplication.playModeStateChanged += Check;

        public static void Run()
        {
            if (!Application.isBatchMode || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Run the arrival regression in batch mode with a clean scene.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Act1.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void Check(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            bool dock = false;
            int steps = 0;
            void RecordBeat(StoryBeatTriggeredEvent beat) => dock |= beat.Id == "A1-B02";
            void RecordCue(AudioCueEvent cue)
            {
                if (cue.Id is "footstep.wetstone.walk.01" or "footstep.wetstone.walk.02") steps++;
            }
            GameEvents.StoryBeatTriggered += RecordBeat;
            GameEvents.AudioCueRequested += RecordCue;
            bool passed = false;
            try
            {
                await Awaitable.NextFrameAsync();
                var boat = Object.FindAnyObjectByType<Boatman>();
                var deadline = Time.realtimeSinceStartup + 75;
                while (!dock && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
                if (!dock || !boat.GetComponent<ArrivalEcho>()) throw new InvalidOperationException("Arrival did not reach the dock.");
                var station = Object.FindAnyObjectByType<CrankStation>();
                if (!station.GetComponentInChildren<GameplayPropVisual>())
                    throw new InvalidOperationException("The dynamo is missing.");
                string output = Environment.GetEnvironmentVariable("LIGHTHOUSE_ARRIVAL_PREVIEW");
                if (!string.IsNullOrEmpty(output))
                    foreach (var shot in LevelPreviewCapture.GetCurrentShots())
                        if (shot.Name is "dock-approach" or "lantern-room" or "shoreline")
                            LevelPreviewCapture.CaptureShot(shot, outputDirectory: output);

                var player = Object.FindAnyObjectByType<FirstPersonController>();
                var capsule = player.GetComponent<CharacterController>();
                capsule.enabled = false;
                player.transform.position += Vector3.forward * 3;
                capsule.enabled = true;
                await Awaitable.WaitForSecondsAsync(2f);
                if (steps != 2) throw new InvalidOperationException($"Expected two trailing steps, heard {steps}.");
                Debug.Log("ARRIVAL PASS — dock footsteps and idle dynamo.");
                passed = true;
            }
            catch (Exception failure) { Debug.LogException(failure); }
            finally
            {
                GameEvents.StoryBeatTriggered -= RecordBeat;
                GameEvents.AudioCueRequested -= RecordCue;
                EditorApplication.Exit(passed ? 0 : 1);
            }
        }
    }
}
