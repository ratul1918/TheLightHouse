// Copy into Assets/_Project/Scripts/Environment in an isolated Unity project before building.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    internal static class StandaloneEnvironmentProbe
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void Run()
        {
            if (!Array.Exists(Environment.GetCommandLineArgs(), value => value == "-lighthouseEnvironmentProbe")) return;
            if (!Application.productName.EndsWith(" Environment QA", StringComparison.Ordinal))
            {
                Debug.LogError("Use an isolated project with a dedicated Environment QA product name.");
                Application.Quit(2);
                return;
            }

            try
            {
                await Awaitable.NextFrameAsync();
                QualitySettings.SetQualityLevel(1, true);
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                Debug.Log($"ENV BENCH HOST {SystemInfo.processorType}, {SystemInfo.systemMemorySize} MB, " +
                          $"{SystemInfo.graphicsDeviceType}, Unity {Application.unityVersion}");

                await Measure("Act3", new(-4.9f, 1.72f, -33.6f), new(0, 8.4f, 0));
                await Measure("Act5", new(-5.25f, 2.55f, -34.0f), new(0, 1.8f, -16.2f));
                Application.Quit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Application.Quit(1);
            }
        }

        static async Awaitable Measure(string act, Vector3 eye, Vector3 target)
        {
            await SceneManager.LoadSceneAsync(act);
            await Awaitable.NextFrameAsync();
            var player = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            var camera = player.GetComponentInChildren<Camera>();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.position += eye - camera.transform.position;
            camera.transform.rotation = Quaternion.LookRotation(target - eye);

            var atmosphere = UnityEngine.Object.FindAnyObjectByType<AtmosphereController>();
            if (act == "Act3")
            {
                float deadline = Time.realtimeSinceStartup + 40f;
                while (atmosphere.RainIntensity < .92f && Time.realtimeSinceStartup < deadline)
                    await Awaitable.NextFrameAsync();
                if (atmosphere.RainIntensity < .92f)
                    throw new InvalidOperationException("Generator failure did not reach peak storm.");
            }

            for (int frame = 0; frame < 90; frame++) await Awaitable.EndOfFrameAsync();
            const int sampleCount = 300;
            var milliseconds = new List<double>(sampleCount);
            double previousFrame = Time.realtimeSinceStartupAsDouble;
            for (int frame = 0; frame < sampleCount; frame++)
            {
                await Awaitable.EndOfFrameAsync();
                double now = Time.realtimeSinceStartupAsDouble;
                milliseconds.Add((now - previousFrame) * 1000.0);
                previousFrame = now;
            }
            milliseconds.Sort();
            double mean = milliseconds.Average();
            long allocated = Profiler.GetTotalAllocatedMemoryLong();
            Debug.Log($"ENV BENCH SAMPLE {act} {Screen.width}x{Screen.height}, quality {QualitySettings.names[QualitySettings.GetQualityLevel()]}, " +
                      $"frames {milliseconds.Count}, rain {atmosphere.RainIntensity:F2}, mean {mean:F2} ms, " +
                      $"p95 {milliseconds[(int)Math.Ceiling(sampleCount * .95) - 1]:F2} ms, worst {milliseconds[^1]:F2} ms, {1000.0 / mean:F1} FPS, " +
                      $"Unity allocated {allocated / 1048576.0:F1} MiB");
        }
    }
}
