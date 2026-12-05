using System;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using System.Collections.Generic;

namespace TheLightHouse
{
    public sealed class PhaseEightCTrace : MonoBehaviour
    {
        string output;
        double stopAt;
        bool inActTwo;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Create()
        {
            string directory = Environment.GetEnvironmentVariable("LIGHTHOUSE_8C_PROFILE");
            if (string.IsNullOrEmpty(directory)) return;
            var go = new GameObject("Phase 8C profiler");
            DontDestroyOnLoad(go);
            var trace = go.AddComponent<PhaseEightCTrace>();
            trace.output = directory;
            trace.Record("startup", 7);
            GameEvents.StoryBeatTriggered += trace.Beat;
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            using var writer = File.CreateText(Path.Combine(directory,"counters.txt"));
            foreach (var handle in handles)
            {
                var d = ProfilerRecorderHandle.GetDescription(handle);
                writer.WriteLine(d.Category.Name + "|" + d.Name + "|" + d.UnitType);
            }
        }
        void Record(string name, double seconds)
        {
            Profiler.logFile = Path.Combine(output, name + ".raw");
            Profiler.enableBinaryLog = true;
            Profiler.enabled = true;
            stopAt = Time.realtimeSinceStartupAsDouble + seconds;
        }
        void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id == "A2-B02") { inActTwo = true; Record("act2", 28); }
            if (e.Id == "A2-B05") stopAt = Time.realtimeSinceStartupAsDouble + 2;
        }
        void LateUpdate()
        {
            if (stopAt <= 0 || Time.realtimeSinceStartupAsDouble < stopAt) return;
            Profiler.enabled = false;
            Profiler.enableBinaryLog = false;
            stopAt = 0;
            if (inActTwo) Application.Quit(0);
        }
    }
}
