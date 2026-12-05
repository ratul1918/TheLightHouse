using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using UnityEngine;

namespace TheLightHouse
{
    internal struct PhaseEightCOperation : IDisposable
    {
        static readonly string DirectoryName = Environment.GetEnvironmentVariable("LIGHTHOUSE_8C_PROFILE");
        static readonly string[] Names = { "local-save-json", "cloud-snapshot-json", "socket-receive-dispatch", "socket-json", "telemetry-json", "qa-stance-search" };
        static readonly List<(double elapsed, string context, double ms)>[] Samples = Array.ConvertAll(Names, _ => new List<(double, string, double)>());
        static readonly ProfilerMarker[] Markers = Array.ConvertAll(Names, name => new ProfilerMarker("Lighthouse." + name));
        int index;
        long start;
        string context;

        internal static PhaseEightCOperation Measure(int id, string context = "")
        {
            if (string.IsNullOrEmpty(DirectoryName)) return default;
            Markers[id].Begin();
            return new PhaseEightCOperation { index = id, context = context, start = Stopwatch.GetTimestamp() };
        }

        public void Dispose()
        {
            if (start == 0) return;
            double ms = (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;
            Markers[index].End();
            Samples[index].Add((Time.realtimeSinceStartupAsDouble, context, ms));
        }

        internal static string TelemetryJson(object payload)
        {
            using var sample = Measure(4);
            return JsonUtility.ToJson(payload);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (string.IsNullOrEmpty(DirectoryName)) return;
            Application.quitting += () =>
            {
                using var writer = File.CreateText(Path.Combine(DirectoryName, "operation-samples.tsv"));
                writer.WriteLine("operation\tcount\tcall_ms\tstartup_s\tcontext");
                for (int i = 0; i < Names.Length; i++)
                {
                    if (Samples[i].Count == 0) writer.WriteLine($"{Names[i]}\t0\t");
                    foreach (var item in Samples[i])
                        writer.WriteLine($"{Names[i]}\t{Samples[i].Count}\t{item.ms.ToString("F5", CultureInfo.InvariantCulture)}\t{item.elapsed:F3}\t{item.context}");
                }
            };
        }
    }
}
