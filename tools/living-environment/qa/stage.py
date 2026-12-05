"""Prepare the existing normal-input driver in a disposable project only."""

import sys
import subprocess
from pathlib import Path

here = Path(__file__).resolve().parent
root = here.parents[2]
project = Path(sys.argv[1]).resolve()
if project == root or not (project / "ProjectSettings/ProjectSettings.asset").exists():
    raise ValueError("Use a disposable project")
subprocess.run(
    [sys.executable, str(root / "tools/qa/minimap/stage.py"), str(project)], check=True
)
driver = project / "Assets/_Project/Scripts/Core/NativeCampaignQa.cs"
text = driver.read_text().replace("await ChartAcceptance.DockChecks(keyboard);", "")
text = text.replace(
    "await Interact(Object.FindAnyObjectByType<MealTable>());",
    """bool recordMeal = true;
            MealFrames(() => recordMeal);
            await Interact(Object.FindAnyObjectByType<MealTable>());
            await Awaitable.WaitForSecondsAsync(.75f);
            recordMeal = false;""",
)
text = text.replace(
    "        static void Capture(string name)",
    """        static async void MealFrames(Func<bool> recording)
        {
            var folder = Environment.GetEnvironmentVariable("LIGHTHOUSE_MEAL_FRAMES");
            if (string.IsNullOrEmpty(folder)) return;
            System.IO.Directory.CreateDirectory(folder);
            var start = Time.realtimeSinceStartupAsDouble;
            int index = 0;
            while (recording())
            {
                string path = System.IO.Path.Combine(folder, $"{index++:D4}-{Time.realtimeSinceStartupAsDouble-start:F3}.png");
                ScreenCapture.CaptureScreenshot(path);
                await Awaitable.WaitForSecondsAsync(.1f);
            }
        }

        static void Capture(string name)""",
)
text = text.replace(
    'file.WriteLine("scene,elapsed_s',
    """using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var passes = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count");
            using var tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
            long Read(Unity.Profiling.ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;
            file.WriteLine("scene,elapsed_s""",
)
text = text.replace(
    'reserved,gc0"', 'reserved,gc0,draws,setpass,triangles,gc_bytes"'
).replace(
    '{GC.CollectionCount(0)}"',
    '{GC.CollectionCount(0)},{drawCount},{passCount},{triangleCount},{currentAllocated-previousAllocated}"',
)
# Sample submission counters at 1 Hz. Querying them on every frame can synchronize the render thread.
text = (
    text.replace(
        "            while (running())",
        """            long drawCount = -1, passCount = -1, triangleCount = -1;
            long previousAllocated = GC.GetAllocatedBytesForCurrentThread();
            while (running())""",
    )
    .replace(
        "                    used = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();",
        """                    drawCount = Read(draws);
                    passCount = Read(passes);
                    triangleCount = Read(tris);
                    used = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();""",
    )
    .replace(
        "                buffer.AppendLine(FormattableString.Invariant(",
        """                long currentAllocated = GC.GetAllocatedBytesForCurrentThread();
                buffer.AppendLine(FormattableString.Invariant(""",
    )
    .replace(
        "                prior = now;",
        "                previousAllocated = currentAllocated;\n                prior = now;",
    )
)
driver.write_text(text)
settings = project / "ProjectSettings/ProjectSettings.asset"
settings.write_text(
    settings.read_text().replace(
        "enableFrameTimingStats: 0", "enableFrameTimingStats: 1"
    )
)
