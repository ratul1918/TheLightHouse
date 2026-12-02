using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLightHouse.EditorTests
{
    public static class PerformanceProfilingHarness
    {
        [MenuItem("TheLightHouse/Verification/Check Active URP Quality")]
        public static void RunProfiling()
        {
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset pipeline)
            {
                Debug.LogWarning("No active URP quality asset.");
                return;
            }

            Debug.Log(
                $"Active URP quality: {pipeline.name}. MSAA {pipeline.msaaSampleCount}x, " +
                $"{pipeline.shadowCascadeCount} shadow cascades, {pipeline.shadowDistance:0} m shadow distance, " +
                $"render scale {pipeline.renderScale:0.00}. " +
                "Frame time and memory require a standalone capture during gameplay on the target Mac.");
        }
    }
}
