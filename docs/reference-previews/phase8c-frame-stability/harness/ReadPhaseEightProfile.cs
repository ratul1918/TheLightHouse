using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditorInternal;
namespace TheLightHouse.Editor
{
    public static class ReadPhaseEightProfile
    {
        public static void Run()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string dir = Environment.GetEnvironmentVariable("LIGHTHOUSE_8C_PROFILE");
            string input = Environment.GetEnvironmentVariable("LIGHTHOUSE_8C_CAPTURE");
            ProfilerDriver.LoadProfile(Path.Combine(dir, input + ".raw"), false);
            var frames = new List<(int frame, float ms)>();
            using var all = File.CreateText(Path.Combine(dir, input + "-frames.tsv"));
            all.WriteLine("index\tmain_thread_frame_ms\tstart_ms");
            for (int f = ProfilerDriver.firstFrameIndex; f <= ProfilerDriver.lastFrameIndex; f++)
            {
                using var v = ProfilerDriver.GetRawFrameDataView(f, 0);
                if (v == null || !v.valid) continue;
                frames.Add((f,v.frameTimeMs));
                all.WriteLine($"{f}\t{v.frameTimeMs:F3}\t{v.frameStartTimeMs:F3}");
            }
            using var audio = File.CreateText(Path.Combine(dir, input + "-audio.tsv"));
            audio.WriteLine("frame\tclip_bytes\taudio_used_bytes\taudio_reserved_bytes\tthread\tmarker\tms");
            foreach (var item in frames.Where((_,i)=>i%30==0))
            {
                using var main = ProfilerDriver.GetRawFrameDataView(item.frame,0);
                long Counter(string key)
                {
                    int id = main.GetMarkerId(key);
                    return id >= 0 ? main.GetCounterValueAsLong(id) : -1;
                }
                string prefix = $"{item.frame}\t{Counter("AudioClip Memory")}\t{Counter("Audio Used Memory")}\t{Counter("Audio Reserved Memory")}";
                audio.WriteLine(prefix + "\tMain Thread\tmemory\t");
                for (int t = 0; t < 256; t++)
                {
                    using var v = ProfilerDriver.GetRawFrameDataView(item.frame,t);
                    if (v == null || !v.valid) break;
                    if (t != 0 && v.threadName.IndexOf("Audio", StringComparison.OrdinalIgnoreCase)<0 && v.threadName.IndexOf("FMOD", StringComparison.OrdinalIgnoreCase)<0) continue;
                    for (int i = 0; i < v.sampleCount; i++)
                    {
                        string n = v.GetSampleName(i);
                        if (n == "MasterDSP" || n == "AudioManager.Update" || n == "DSPGraph.RootProcess")
                            audio.WriteLine($"{prefix}\t{v.threadName}\t{n}\t{v.GetSampleTimeMs(i):F4}");
                    }
                }
            }
            using var writer = File.CreateText(Path.Combine(dir, input + "-slow-frames.tsv"));
            writer.WriteLine("frame\tframe_ms\tsample_ms\tpath");
            foreach (var item in frames.OrderByDescending(x=>x.ms).Take(15))
            {
                using var v = ProfilerDriver.GetRawFrameDataView(item.frame, 0);
                var stack = new Stack<(int last,string name)>();
                for (int i = 0; i < v.sampleCount; i++)
                {
                    while (stack.Count > 0 && stack.Peek().last < i) stack.Pop();
                    string name = v.GetSampleName(i);
                    float ms = v.GetSampleTimeMs(i);
                    if (ms >= 0.8f)
                        writer.WriteLine($"{item.frame}\t{item.ms:F3}\t{ms:F3}\t{string.Join("/", stack.Reverse().Select(x=>x.name))}/{name}");
                    int children = v.GetSampleChildrenCountRecursive(i);
                    if (children > 0) stack.Push((i + children,name));
                }
            }
        }
    }
}
