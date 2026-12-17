using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class SurfaceSurvey
    {
        static Camera View => Object.FindAnyObjectByType<FirstPersonController>().GetComponentInChildren<Camera>();
        static string Folder => Environment.GetEnvironmentVariable("HARROW_SURVEY");
        internal static bool Enabled => !string.IsNullOrEmpty(Folder);

        static void Frame(string name, Vector3 eye, Vector3 target)
        {
            var camera = View;
            var previous = (camera.transform.position, camera.transform.rotation);
            try
            {
                camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                Save(name);
            }
            finally { camera.transform.SetPositionAndRotation(previous.Item1, previous.Item2); }
        }

        static void Save(string name)
        {
            Directory.CreateDirectory(Folder);
            var camera = View;
            float oldFov = camera.fieldOfView;
            var sky = Object.FindAnyObjectByType<AtmosphereController>();
            Debug.Log($"SURVEY {name} {camera.transform.position:F4} {camera.transform.eulerAngles:F4} FOV=65 hour={sky.FictionalHour:F5} wet={Shader.GetGlobalFloat("_GlobalWetness")} {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            foreach (int width in new[] {1280, 1920})
            {
                int height = width * 9 / 16;
                var old = camera.targetTexture;
                var active = RenderTexture.active;
                var target = RenderTexture.GetTemporary(width, height, 24);
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    camera.fieldOfView = 65;
                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    File.WriteAllBytes($"{Folder}/{name}-{width}x{height}.jpg", image.EncodeToJPG(95));
                }
                finally
                {
                    camera.targetTexture = old;
                    RenderTexture.active = active;
                    RenderTexture.ReleaseTemporary(target);
                    Object.DestroyImmediate(image);
                    camera.fieldOfView = oldFov;
                }
            }
        }

        internal static async Awaitable Dock()
        {
            Debug.Log($"DOCK {View.transform.position:F4} {View.transform.eulerAngles:F4}");
            Save("01-dock");
            Frame("02-planks", new(-3.38f,1.50f,-33.5f), new(-3.8f,.16f,-32.5f));
            await Profile("dock");
        }

        internal static void Day()
        {
            Frame("03-tower", new(.68f,1.85f,-23.6f), new(0,11.4f,0));
            Frame("04-entry", new(1.65f,1.68f,-10.25f), new(0,1.60f,-5.4f));
            Frame("05-house", new(-6f,1.82f,-15.2f), new(-9f,2.2f,-8f));
            Frame("06-interior", new(-8.43f,1.68f,-8.14f), new(-10.45f,1.08f,-6.42f));
            Frame("07-shed", new(2.96f,1.85f,-18.8f), new(8.2f,1.85f,-14f));
            var land = GameObject.Find("Harrow Rock Island").GetComponent<MeshCollider>();
            Vector3 Eye(float x, float z)
            {
                if (!land.Raycast(new Ray(new(x,20,z), Vector3.down), out var hit, 50)) throw new Exception("Missing ground");
                return hit.point + Vector3.up * 1.64f;
            }
            Frame("08-trail", Eye(-20,4), Eye(-23.5f,15) - Vector3.up * 1.3f);
            Frame("09-pine", Eye(-22.6f,7.5f), new(-25f,4.4f,8.13f));
            var shelf = GameObject.Find("Tidal rock sector 3").transform.Find("Fractured tidal shelves");
            var ledge = shelf.GetComponent<MeshFilter>().sharedMesh.vertices.Select(shelf.TransformPoint)
                .OrderBy(p => Vector3.Distance(p, new(13, 1, -34)) - p.y).First();
            Frame("10-shore", ledge + new Vector3(-1.65f, 1.32f, 1.3f), ledge);
            Frame("11-ground", new(-.44f,1.65f,-24.5f), new(1.46f,.1f,-23.25f));
            Frame("13-court", new(3.8f,1.85f,-11.18f), new(-4f,.85f,-9f));
        }

        internal static async Awaitable Storm()
        {
            Frame("12-generator", new(4.45f,1.8f,-10f), new(5,1.21f,-7));
            Save("14-storm");
            await Profile("storm");
        }

        internal static async Awaitable Torch()
        {
            var flashlight = Object.FindAnyObjectByType<FPVFlashlightHandsController>();
            if (!flashlight.IsOn) flashlight.Toggle();
            await Awaitable.WaitForSecondsAsync(1.6f);
            if (!flashlight.IsOn) throw new InvalidOperationException("Survey torch did not equip");
            Save("15-torch");
        }

        internal static void Dawn() => Frame("16-dawn", new(-3.2f,1.85f,-33.5f), new(0,5,0));

        static async Awaitable Profile(string name)
        {
            var camera = View;
            var old = camera.targetTexture;
            var target = RenderTexture.GetTemporary(1280,720,24);
            var timing = new FrameTiming[1];
            using var batches = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Total Batches Count");
            var lines = new string[181];
            lines[0] = "wallMs,cpuMs,gpuMs,draws,batches,setPass,staticBatches,dynamicBatches,instancedBatches";
            var oldFov = camera.fieldOfView;
            var speed = Time.timeScale;
            try
            {
                Time.timeScale = 1;
                camera.fieldOfView = 65;
                camera.targetTexture = target;
                double last = Time.realtimeSinceStartupAsDouble;
                for (int i=-60; i<180; i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    await Awaitable.NextFrameAsync();
                    double now = Time.realtimeSinceStartupAsDouble;
                    if (i>=0)
                    {
                        bool ok = FrameTimingManager.GetLatestTimings(1,timing)>0;
                        lines[i+1] = $"{(now-last)*1000:F4},{(ok?timing[0].cpuFrameTime:0):F4},{(ok?timing[0].gpuFrameTime:0):F4},{UnityStats.drawCalls},{batches.LastValue},{UnityStats.setPassCalls},{UnityStats.staticBatches},{UnityStats.dynamicBatches},{UnityStats.instancedBatches}";
                    }
                    last = now;
                }
                File.WriteAllLines($"{Folder}/{name}.csv", lines);
                Debug.Log($"SAMPLE {name} {camera.pixelWidth}x{camera.pixelHeight} {SystemInfo.graphicsDeviceName} {QualitySettings.names[QualitySettings.GetQualityLevel()]} texture={Texture.currentTextureMemory} allocated={Profiler.GetTotalAllocatedMemoryLong()} materials={Resources.FindObjectsOfTypeAll<Material>().Length} {lines[100]}");
            }
            finally
            {
                camera.fieldOfView = oldFov;
                Time.timeScale = speed;
                camera.targetTexture = old;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
