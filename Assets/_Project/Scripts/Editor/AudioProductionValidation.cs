using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TheLightHouse.Voice;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class AudioProductionValidation
    {
        const string SessionKey = "TheLightHouse.AudioProductionValidation";
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += PlayMode;

        public static void Run()
        {
            Check(PlayerSettings.productName.EndsWith(" Audio Production QA", StringComparison.Ordinal),
                "test uses a separate product and save location");
            SpatialAudioValidation.Run();
            var database = Resources.Load<VoiceDatabase>("VoiceDatabase");
            Check(database && database.AllLines.All(line => line && line.Clip), $"all {database?.AllLines.Count} voice assets have clips");
            var mixer = Resources.Load<AudioMixer>("GameAudioMixer");
            Check(AudioMixState.CampaignSnapshots.All(preset => mixer.FindSnapshot(preset.Name)), "campaign snapshots import");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(SessionKey, true);
            EditorApplication.EnterPlaymode();
        }

        static async void PlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(SessionKey, false)) return;
            SessionState.EraseBool(SessionKey);
            int exit = 0;
            try
            {
                await Awaitable.NextFrameAsync();
                GameSettingsManager.Instance.UpdateAudioOptions(options =>
                {
                    options.nightListening = false;
                    options.subtitlesEnabled = true;
                });
                Object.FindAnyObjectByType<ActFlowController>().StartNew();
                await Until(() => SceneManager.GetActiveScene().name == "Act1", "New Game enters the ferry scene");
                await Until(() => Snapshot() == "CalmMorning", "the restored environment selects the morning mix");
                Check(Object.FindObjectsByType<AudioListener>().Count(listener => listener.isActiveAndEnabled) == 1, "one gameplay listener");
                await Capture("01-morning-ferry", 6f);
                var mix = SpatialAudio.Instance.GetComponent<AudioMixState>();
                var library = VoiceDatabase.LoadRuntime();
                var cues = new List<string>();
                var spoken = new HashSet<string>(StringComparer.Ordinal);
                void Cue(AudioCueEvent e) => cues.Add(e.Id);
                void Spoken(VoiceLine line) => spoken.Add(line.LineId);
                GameEvents.AudioCueRequested += Cue;
                GameEvents.VoiceLineStarted += Spoken;
                try
                {
                    var panel = Object.FindAnyObjectByType<FusePanel>();
                    panel.Operate(0);
                    panel.Operate(4);
                    panel.Operate(3);
                    panel.Operate(8);
                    panel.Operate(3);
                    panel.Operate(4);
                    panel.Operate(5);
                    panel.Operate(6);
                    Check(cues.Contains("device.fuse.hinge") && cues.Contains("device.fuse.fault") &&
                          cues.Contains("device.fuse.pull") && cues.Contains("device.fuse.seat") &&
                          cues.Contains("device.fuse.live"), "fuse cues follow actual panel state changes");

                    await SceneManager.LoadSceneAsync("Act3");
                    var generator = Object.FindAnyObjectByType<Generator>();
                    await Until(() => generator.Prompt == "Try generator restart", "live generator reaches its existing failure condition");
                    Check(cues.Contains("device.generator.sputter") && cues.Contains("device.generator.death"), "electrical failure plays both staged cues");
                    generator.Interact();
                    generator.StopInteract();
                    Check(cues.Contains("device.generator.restart"), "restart attempt plays the starter");
                    Check(library.FindDialogue(new("Daniel", "Flooded. It won't start. Back to the emergency crank."))?.Clip,
                        "the exact restart subtitle has an offline spoken take");
                    await Capture("02-storm-and-generator", 11f);
                    Check(spoken.Contains("A3_DAN_GEN_RESTART_GUIDANCE"), "the restart guidance starts during the storm mix");

                    await SceneManager.LoadSceneAsync("Act4");
                    await Until(() => Snapshot() == "Investigation", "Act 4 selects the investigation mix after scene entry");
                    var recorder = Object.FindAnyObjectByType<RecordedTransmitter>();
                    var tape = Resources.Load<AudioClip>("Audio/A1_MARTA_001_Tape");
                    AudioClip clip = (AudioClip)typeof(RecordedTransmitter).GetField("loopingGreeting", Private).GetValue(recorder);
                    Check(tape && clip == tape && recorder.MartaVoiceLine.LineId == "A1_MARTA_001",
                        "Act 4 loads the tape treatment of the canonical arrival line");
                    // Direct scene entry skips the pages that unlock the recorder.
                    GameEvents.RaiseStorySignal("marguerite");
                    GameEvents.RaiseStorySignal("lighthouse-leash");
                    Object.FindAnyObjectByType<HiddenCellarRoom>().Interact();
                    Check(recorder.CanOperate(2), "story pages and shelf unlock the STOP control");
                    var emitter = recorder.GetComponentInChildren<AudioSource>(true);
                    foreach (AudioSource candidate in recorder.GetComponentsInChildren<AudioSource>())
                        if (candidate.name == "Tape speaker") emitter = candidate;
                    PositionBy(emitter.transform);
                    recorder.Operate(2);
                    Check(!recorder.IsPlaying, "STOP releases playback");
                    await Until(() => !SubtitleUI.Instance || !SubtitleUI.Instance.Busy, "Daniel clears the foreground channel before tape replay");
                    recorder.Operate(1);
                    Check(recorder.IsPlaying && cues.Count(id => id == "device.tape.button") == 2, "PLAY and STOP each emit one transport click");
                    await Capture("03-investigation-tape", 10f);
                    Check(spoken.Contains("A1_MARTA_001"), "Marta's tape takes the foreground voice channel");
                    recorder.Operate(0);
                    Check(!recorder.IsPlaying, "power off stops tape audio");

                    var settings = GameSettingsManager.Instance;
                    settings.UpdateAudioOptions(options => { options.nightListening = true; options.subtitlesEnabled = false; });
                    Check(GameSettingsManager.Instance.CurrentOptions.nightListening &&
                        !GameSettingsManager.Instance.CurrentOptions.subtitlesEnabled, "night mode and subtitles use existing saved settings");
                    Time.timeScale = 0f;
                    await Until(() => mix.Snapshot == "Pause", "pause takes priority in the audio mix");
                    Time.timeScale = 1f;
                    await Until(() => mix.Snapshot == "Investigation", "resuming returns to the current weather mix");
                }
                finally
                {
                    GameEvents.AudioCueRequested -= Cue;
                    GameEvents.VoiceLineStarted -= Spoken;
                }

                Debug.Log("AUDIO PRODUCTION FIXTURE PASSED");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                exit = 1;
            }
            finally
            {
                Time.timeScale = 1f;
                if (Application.isBatchMode) EditorApplication.Exit(exit);
                else EditorApplication.ExitPlaymode();
            }
        }

        static void PositionBy(Transform device)
        {
            var player = Object.FindAnyObjectByType<FirstPersonController>();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.position = device.position + device.forward * .7f - Vector3.up;
        }

        static string Snapshot() => SpatialAudio.Instance?.GetComponent<AudioMixState>()?.Snapshot;

        static async Awaitable Capture(string name, float seconds)
        {
            var listener = Object.FindObjectsByType<AudioListener>().Single(item => item.isActiveAndEnabled);
            var tap = listener.gameObject.AddComponent<AudioEvidenceCapture>();
            tap.Begin(seconds);
            int peakVoices = 0;
            float outputPeak = 0f;
            float[] buffer = new float[1024];
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                AudioListener.GetOutputData(buffer, 0);
                outputPeak = Mathf.Max(outputPeak, buffer.Max(value => Mathf.Abs(value)));
                peakVoices = Math.Max(peakVoices, Object.FindObjectsByType<AudioSource>().Count(source => source.isPlaying));
                for (int i = 0; i < 8; i++) await Awaitable.NextFrameAsync();
            }
            Directory.CreateDirectory("evidence/audio-production");
            var waveform = tap.End($"evidence/audio-production/{name}.wav");
            Object.Destroy(tap);
            Debug.Log($"AUDIO CAPTURE {name} activeSources={peakVoices} outputPeak={outputPeak:F4} samples={waveform.Samples} filePeak={waveform.Peak:F4} unityRealVoiceLimit={AudioSettings.GetConfiguration().numRealVoices}");
            Check(waveform.Samples > 0 && waveform.Peak is > .005f and < .99f, $"{name} contains non-clipping listener output");
        }

        static async Awaitable Until(Func<bool> condition, string message)
        {
            float until = Time.realtimeSinceStartup + 35f;
            while (!condition() && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
            Check(condition(), message);
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("AUDIO PASS " + message);
        }
    }
}
