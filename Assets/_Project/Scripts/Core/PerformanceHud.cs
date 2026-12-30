using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLightHouse
{
    public sealed class PerformanceHud : MonoBehaviour
    {
        [SerializeField] bool visibleByDefault;
        [SerializeField, Min(.05f)] float refreshInterval = .25f;
        [SerializeField] Rect panelRect = new(16f, 16f, 310f, 150f);
        [SerializeField, Min(8)] int fontSize = 14;

        bool visible;
        float nextRefresh;
        GUIStyle style;
        string description;
        ProfilerRecorder totalMemoryRecorder, drawCallRecorder;

        public bool IsVisible => visible;

        void OnEnable() { useGUILayout = false; SetVisible(visibleByDefault); }

        void OnDisable() => SetVisible(false);

        void SetVisible(bool value)
        {
            if (visible == value) return;
            visible = value;
            if (visible)
            {
                totalMemoryRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
                drawCallRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
                nextRefresh = 0f;
            }
            else
            {
                totalMemoryRecorder.Dispose();
                drawCallRecorder.Dispose();
            }
        }

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f4Key.wasPressedThisFrame) SetVisible(!visible);
            if (!visible || Time.unscaledTime < nextRefresh) return;

            nextRefresh = Time.unscaledTime + refreshInterval;
            float frameMs = Time.unscaledDeltaTime * 1000f;
            float fps = frameMs > 0f ? 1000f / frameMs : 0f;
            long managedBytes = GC.GetTotalMemory(false);
            long totalBytes = totalMemoryRecorder.Valid ? totalMemoryRecorder.LastValue : 0;
            long drawCalls = drawCallRecorder.Valid ? drawCallRecorder.LastValue : 0;
            int realtimeLights = 0;
            foreach (Light light in FindObjectsByType<Light>())
                if (light.enabled && light.bakingOutput.lightmapBakeType != LightmapBakeType.Baked)
                    realtimeLights++;

            description = $"Performance (F4)\nFPS {fps:0}  Frame {frameMs:0.0} ms\n" +
                $"Managed {ToMb(managedBytes):0.0} MB\nTotal {ToMb(totalBytes):0.0} MB\n" +
                $"Realtime lights {realtimeLights}\nDraw calls {drawCalls}";
        }

        void OnGUI()
        {
            if (!visible) return;
            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = fontSize };
            GUI.Box(panelRect, description, style);
        }

        static float ToMb(long bytes) => bytes / (1024f * 1024f);
    }
}
