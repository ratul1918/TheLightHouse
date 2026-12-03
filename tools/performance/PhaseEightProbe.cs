using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class PhaseEightProbe : MonoBehaviour
    {
        static readonly string[] SceneNames = { "MainMenu", "Act1", "Act2", "Act3", "Act4", "Act5" };
        static readonly string[] Presets = { "Low", "Mac", "PC", "Ultra" };
        static readonly string[] Columns = { "draw_calls", "batches", "setpass", "triangles", "gc_bytes", "physics_bodies" };
        static readonly string[] Counters = { "Draw Calls Count", "Batches Count", "SetPass Calls Count", "Triangles Count", "GC Allocated In Frame", "Physics.Used Rigidbody Count" };
        readonly FrameTiming[] timings = new FrameTiming[1];
        string output;
        bool capped;
        string[] selected;
        StreamWriter stages;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartProbe()
        {
            string destination = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_PROBE");
            if (string.IsNullOrEmpty(destination) || !Application.productName.EndsWith(" Performance QA", StringComparison.Ordinal))
                return;

            var probe = new GameObject("Phase 8 disposable probe").AddComponent<PhaseEightProbe>();
            DontDestroyOnLoad(probe.gameObject);
            probe.output = destination;
            probe.capped = Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_CAP") == "60";
            probe.selected = (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_PRESETS") ?? "Low,Mac").Split(',');
            probe.StartCoroutine(probe.Run());
        }

        IEnumerator Run()
        {
            Directory.CreateDirectory(output);
            if (!Application.isEditor)
            {
                int width = int.TryParse(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_WIDTH"), out int w) ? w : 1280;
                int height = int.TryParse(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_HEIGHT"), out int h) ? h : 720;
                Screen.SetResolution(width, height, FullScreenMode.Windowed);
            }
            stages = new StreamWriter(Path.Combine(output, "stages.csv"));
            stages.WriteLine("preset,scene,load_ms,width,height,scale,lights,punctual_shadow_lights,animators,drowned_active,used_bytes,reserved_bytes");
            string[] requested = (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_SCENES") ?? string.Join(",", SceneNames)).Split(',');
            int repeats = int.TryParse(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_REPEATS"), out int count)
                ? Mathf.Clamp(count, 1, 30) : 1;
            foreach (string preset in selected)
            {
                int tier = Array.IndexOf(Presets, preset);
                if (tier < 0 || Array.IndexOf(QualitySettings.names, preset) < 0) continue;
                for (int repeat = 0; repeat < repeats; repeat++)
                foreach (string scene in requested)
                {
                    string label = repeats == 1 ? scene : $"{scene}-round-{repeat + 1:D2}";
                    double loadStart = Time.realtimeSinceStartupAsDouble;
                    yield return SceneManager.LoadSceneAsync(scene);
                    double loadMs = (Time.realtimeSinceStartupAsDouble - loadStart) * 1000d;
                    var settings = GameSettingsManager.Instance;
                    var options = settings ? settings.CurrentOptions : new GameOptionsData();
                    options.qualityPreset = tier;
                    options.renderScale = 1f;
                    options.vSync = false;
                    options.frameRateLimit = capped ? 60 : 0;
                    if (settings) settings.ApplyAll(options);
                    else
                    {
                        QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, preset), true);
                        QualitySettings.vSyncCount = 0;
                        Application.targetFrameRate = capped ? 60 : -1;
                    }
                    yield return null;
                    var view = Camera.main;
                    if (scene == "Act3") yield return new WaitForSecondsRealtime(8f);
                    if (scene == "Act5") GameEvents.RaiseStoryBeatTriggered(new("A5-B01"));
                    var player = FindAnyObjectByType<FirstPersonController>();
                    Vector3 home = view ? view.transform.position : Vector3.zero;
                    Vector3 target = view ? view.transform.position + view.transform.forward * 10f : Vector3.forward;
                    if (player && scene != "Act1" && view)
                    {
                        player.enabled = false;
                        var capsule = player.GetComponent<CharacterController>();
                        if (capsule) capsule.enabled = false;
                        if (scene == "Act5") { home = new(-1f, 4.5f, -17f); target = new(0f, 2f, 6f); }
                        if (scene == "Act3") { home = new(-4f, 2f, -20f); target = new(0f, 5f, 0f); }
                        player.transform.position += home - view.transform.position;
                        view.transform.SetPositionAndRotation(home, Quaternion.LookRotation(target - home));
                    }
                    yield return new WaitForSecondsRealtime(2f);
                    WriteStage(label, preset, loadMs, view);
                    yield return Sample(label, preset, view, player && scene != "Act1", home, target);
                    if (Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_SCREENSHOTS") == "1")
                    {
                        ScreenCapture.CaptureScreenshot(Path.Combine(output, $"{preset}-{label}.png"));
                        yield return new WaitForSecondsRealtime(.5f);
                    }
                }
            }
            stages.Dispose();
            Debug.Log($"PHASE8 PROBE COMPLETE device={SystemInfo.graphicsDeviceType} unity={Application.unityVersion}");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#else
            Application.Quit();
#endif
        }

        void WriteStage(string scene, string preset, double load, Camera view)
        {
            int lights = 0, shadows = 0;
            foreach (Light light in FindObjectsByType<Light>())
            {
                if (!light.isActiveAndEnabled || light.bakingOutput.lightmapBakeType == LightmapBakeType.Baked) continue;
                lights++;
                if (light.type != LightType.Directional && light.shadows != LightShadows.None) shadows++;
            }
            float scale = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe ? pipe.renderScale : 1f;
            int animators = FindObjectsByType<Animator>().Length;
            int figures = FindObjectsByType<DrownedFigure>().Length;
            stages.WriteLine(FormattableString.Invariant($"{preset},{scene},{load:F2},{(view ? view.pixelWidth : Screen.width)},{(view ? view.pixelHeight : Screen.height)},{scale:F3},{lights},{shadows},{animators},{figures},{Profiler.GetTotalAllocatedMemoryLong()},{Profiler.GetTotalReservedMemoryLong()}"));
            stages.Flush();
        }

        IEnumerator Sample(string scene, string preset, Camera view, bool travel, Vector3 origin, Vector3 focus)
        {
            var counters = new ProfilerRecorder[Counters.Length];
            for (int i = 0; i < counters.Length; i++) counters[i] = ProfilerRecorder.StartNew(i == 4 ? ProfilerCategory.Memory : i == 5 ? ProfilerCategory.Physics : ProfilerCategory.Render, Counters[i], 1);
            double duration = double.TryParse(Environment.GetEnvironmentVariable("LIGHTHOUSE_PHASE8_SECONDS"), NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) ? seconds : 6d;
            int capacity = (int)Math.Ceiling(Math.Clamp(duration, 1d, 1800d) * (capped ? 65 : 240));
            var frames = new List<(double wall, double cpu, double main, double render, double gpu, int collections)>(capacity);
            var values = new List<long>(capacity * counters.Length);
            double started = Time.realtimeSinceStartupAsDouble;
            double previous = started;
            int collections = GC.CollectionCount(0);
            while (Time.realtimeSinceStartupAsDouble - started < duration)
            {
                if (travel && view)
                {
                    float time = (float)(Time.realtimeSinceStartupAsDouble - started);
                    Vector3 eye = origin + new Vector3(Mathf.Sin(time * .7f) * 1.25f, 0f, Mathf.Sin(time * .4f) * .35f);
                    view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
                }
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                double now = Time.realtimeSinceStartupAsDouble;
                FrameTiming frame = FrameTimingManager.GetLatestTimings(1, timings) == 1 ? timings[0] : default;
                int current = GC.CollectionCount(0);
                frames.Add(((now - previous) * 1000d, frame.cpuFrameTime, frame.cpuMainThreadFrameTime,
                    frame.cpuRenderThreadFrameTime, frame.gpuFrameTime, current - collections));
                foreach (var counter in counters) values.Add(counter.Valid && counter.Count > 0 ? counter.LastValue : -1);
                previous = now;
                collections = current;
            }
            foreach (var counter in counters) counter.Dispose();
            using var file = new StreamWriter(Path.Combine(output, $"{preset}-{scene}.csv"));
            file.WriteLine("wall_ms,cpu_ms,main_ms,render_ms,gpu_ms,gc_events," + string.Join(",", Columns));
            int index = 0;
            foreach (var frame in frames)
            {
                file.Write(FormattableString.Invariant($"{frame.wall:F4},{frame.cpu:F4},{frame.main:F4},{frame.render:F4},{frame.gpu:F4},{frame.collections}"));
                for (int i = 0; i < Counters.Length; i++) file.Write("," + values[index++].ToString(CultureInfo.InvariantCulture));
                file.WriteLine();
            }
        }
    }
}
