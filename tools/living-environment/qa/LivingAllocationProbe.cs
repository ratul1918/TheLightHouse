// Disposable development-player probe. Only the test camera is positioned.
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLightHouse
{
    public sealed class LivingAllocationProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartProbe()
        {
            var output = Environment.GetEnvironmentVariable("LIGHTHOUSE_LIVING_ALLOCATIONS");
            if (string.IsNullOrEmpty(output) || !Debug.isDebugBuild) return;
            var probe = new GameObject("QA allocation capture").AddComponent<LivingAllocationProbe>();
            DontDestroyOnLoad(probe.gameObject);
            probe.StartCoroutine(probe.Sample(output));
        }

        IEnumerator Sample(string output)
        {
            var settings = GameSettingsManager.Instance;
            var options = settings.CurrentOptions;
            options.qualityPreset = 0;
            options.renderScale = 1f;
            options.vSync = false;
            options.frameRateLimit = 60;
            settings.ApplyAll(options);
            using var writer = new StreamWriter(output);
            writer.WriteLine("variant,region,round,frame,managed_bytes,mono_used_bytes,wall_ms,main_ms,gpu_ms,draws,setpass,triangles");
            var views = new[]
            {
                ("Act1","dining",new Vector3(-9.68f,1.43f,-6.39f), new Vector3(-10.17f,.88f,-7.10f)),
                ("Act2","interior",new Vector3(-8.12f,-2.25f,2.46f),new Vector3(-9.10f,-2.48f,3.15f)),
                ("Act3","storm",new Vector3(-8.72f,1.56f,-5.66f),new Vector3(-10.25f,.86f,-7.12f)),
                ("Act5","courtyard",new Vector3(.18f,1.76f,-9.88f),new Vector3(1.6f,.08f,-17.5f))
            };
            const int frames = 180;
            var bytes = new long[frames];
            var usage = new long[frames];
            var wall = new double[frames];
            var timings = new FrameTiming[1];
            var main = new double[frames];
            var gpu = new double[frames];
            var draws = new long[frames];
            var passes = new long[frames];
            var triangles = new long[frames];
            long Read(ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;
            foreach (var (scene,region,eye,point) in views)
            {
                for (int sample=0; sample<4; sample++)
                {
                    bool dressed = sample == 1 || sample == 2;
                    string variant = dressed ? "after" : "before";
                    string folder = dressed ? "Assets/_Project/Scenes" : "Assets/LivingBefore";
                    string path = $"{folder}/{scene}.unity";
                    int buildIndex = SceneUtility.GetBuildIndexByScenePath(path);
                    if (buildIndex < 0)
                    {
                        Debug.LogError($"The QA build is missing {path}.");
                        Application.Quit(1);
                        yield break;
                    }
                    yield return SceneManager.LoadSceneAsync(buildIndex);
                    var loaded = SceneManager.GetActiveScene();
                    if (loaded.path != path || (GameObject.Find("Keeper Goods") != null) != dressed)
                    {
                        Debug.LogError($"Unexpected QA scene {loaded.path} while loading {path}.");
                        Application.Quit(1);
                        yield break;
                    }
                    yield return new WaitForSecondsRealtime(2f);
                    var source = Camera.main;
                    var view = new GameObject("QA allocation viewpoint").AddComponent<Camera>();
                    if (source) view.CopyFrom(source);
                    view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(point-eye));
                    // The unmodified actor retains its own rendering and story authority. Compare the same
                    // additional world view in both scenes while observing the native managed allocator.
                    view.depth = source ? source.depth + 1f : 1f;
                    view.clearFlags = CameraClearFlags.Skybox;
                    view.enabled = true;
                    yield return new WaitForSecondsRealtime(2f);
                    using (var counter = ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame"))
                    using (var submissions = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"))
                    using (var states = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"))
                    using (var primitives = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"))
                    {
                        double previous = Time.realtimeSinceStartupAsDouble;
                        for (int i=0;i<frames;i++)
                        {
                            FrameTimingManager.CaptureFrameTimings();
                            yield return null;
                            double now = Time.realtimeSinceStartupAsDouble;
                            wall[i] = 1000 * (now - previous);
                            previous = now;
                            bool valid = FrameTimingManager.GetLatestTimings(1, timings) == 1;
                            main[i] = valid ? timings[0].cpuMainThreadFrameTime : -1;
                            gpu[i] = valid ? timings[0].gpuFrameTime : -1;
                            draws[i] = Read(submissions);
                            passes[i] = Read(states);
                            triangles[i] = Read(primitives);
                            bytes[i] = Read(counter);
                            usage[i] = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
                        }
                    }
                    for (int i=0;i<frames;i++)
                        writer.WriteLine(string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3},{4},{5},{6:F3},{7:F3},{8:F3},{9},{10},{11}",
                            variant,region,sample/2+1,i,bytes[i],usage[i],wall[i],main[i],gpu[i],draws[i],passes[i],triangles[i]));
                    writer.Flush();
                    Destroy(view.gameObject);
                    Debug.Log($"LIVING ALLOCATION {variant} {region} sample {sample+1} complete");
                }
            }
            Application.Quit(0);
        }
    }
}
