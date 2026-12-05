"""Stage the same Input System showcase fixture in a disposable native player."""

import sys
from pathlib import Path

here = Path(__file__).resolve().parent
project = Path(sys.argv[1]).resolve()
root = here.parents[2]
if project == root or not (project / "ProjectSettings/ProjectSettings.asset").exists():
    raise ValueError("Use a disposable project")
path = project / "Assets/_Project/Scripts/Core/NativeShowcaseRecording.cs"
text = (here / "DeviceShowcaseValidation.cs").read_text()
text = text.replace("using UnityEditor;\n", "").replace(
    "using UnityEditor.SceneManagement;\n", ""
)
text = text.replace("namespace TheLightHouse.Editor", "namespace TheLightHouse")
text = text.replace(
    "public static class DeviceShowcaseValidation",
    "public static class NativeShowcaseRecording",
)
start = text.index("        const string Pending")
end = text.index("        static async Awaitable Showcase()")
text = (
    text[:start]
    + """        static Mouse mouse;
        static Keyboard keyboard;
        static string output;
        static bool recording;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Record()
        {
            output = Environment.GetEnvironmentVariable("LIGHTHOUSE_SHOWCASE_RECORD_DIR");
            string profile = Environment.GetEnvironmentVariable("LIGHTHOUSE_SHOWCASE_PROFILE");
            if (!Application.productName.EndsWith(" Native Campaign QA", StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(output) && string.IsNullOrWhiteSpace(profile)) return;
            await Awaitable.NextFrameAsync();
            var settings = GameSettingsManager.Instance;
            if (settings && !string.IsNullOrWhiteSpace(profile))
            {
                var options = settings.CurrentOptions;
                options.qualityPreset = 0;
                options.renderScale = 1f;
                options.vSync = false;
                options.frameRateLimit = 60;
                settings.ApplyAll(options);
            }
            if (!string.IsNullOrWhiteSpace(output)) Directory.CreateDirectory(output);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
            recording = true;
            if (!string.IsNullOrWhiteSpace(output)) RecordFrames();
            if (!string.IsNullOrWhiteSpace(profile)) MeasureFrames(profile);
            int code = 0;
            try { await Showcase(); }
            catch (Exception error) { code = 1; Debug.LogException(error); }
            finally
            {
                recording = false;
                await Awaitable.WaitForSecondsAsync(.2f);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                Application.Quit(code);
            }
        }

        static async void MeasureFrames(string target)
        {
            using var writer = new StreamWriter(target);
            using var managed = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            var timings = new FrameTiming[1];
            var pending = new System.Text.StringBuilder(32768);
            writer.WriteLine("elapsed_s,wall_ms,main_ms,gpu_ms,managed_bytes,unity_memory,focused,device");
            double start = Time.realtimeSinceStartupAsDouble, previous = start, nextFlush = start + 1d;
            while (recording)
            {
                FrameTimingManager.CaptureFrameTimings();
                await Awaitable.NextFrameAsync();
                double now = Time.realtimeSinceStartupAsDouble;
                var timing = FrameTimingManager.GetLatestTimings(1,timings) == 1 ? timings[0] : default;
                long bytes = managed.Valid && managed.Count > 0 ? managed.LastValue : -1;
                pending.AppendLine(FormattableString.Invariant(
                    $"{now-start:F3},{1000d*(now-previous):F3},{timing.cpuMainThreadFrameTime:F3},{timing.gpuFrameTime:F3},{bytes},{UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()},{Application.isFocused},{DevicePopup.IsOpen}"));
                previous = now;
                if (now < nextFlush) continue;
                writer.Write(pending);
                writer.Flush();
                pending.Clear();
                nextFlush = now + 1d;
            }
            writer.Write(pending);
        }

        static async void RecordFrames()
        {
            int frame = 0;
            double started = Time.realtimeSinceStartupAsDouble;
            while (recording)
            {
                string filename = FormattableString.Invariant($"{frame++:D4}-{Time.realtimeSinceStartupAsDouble-started:F3}.png");
                ScreenCapture.CaptureScreenshot(Path.Combine(output,filename));
                await Awaitable.WaitForSecondsAsync(.10f);
            }
        }

"""
    + text[end:]
)
start = text.index("        static async Awaitable Capture(string name)")
text = (
    text[:start]
    + """        static async Awaitable Capture(string name)
        {
            Debug.Log($"SHOWCASE RECORD CHAPTER {name} {Time.realtimeSinceStartupAsDouble:F3}");
            await Awaitable.WaitForSecondsAsync(.24f);
        }
    }
}
"""
)
path.write_text(text)
