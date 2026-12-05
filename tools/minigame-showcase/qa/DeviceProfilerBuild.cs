// Install only in the disposable native QA project.
using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse.Editor
{
    public static class DeviceProfilerBuild
    {
        public static void Build()
        {
            if (!PlayerSettings.productName.EndsWith(" Native Campaign QA",StringComparison.Ordinal))
                throw new InvalidOperationException("Use an isolated Native Campaign QA project.");
            EditorUserBuildSettings.SetPlatformSettings("Standalone","Architecture","arm64");
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX,new[] { GraphicsDeviceType.Metal });
            var output = Environment.GetEnvironmentVariable("LIGHTHOUSE_QA_PLAYER");
            if (string.IsNullOrWhiteSpace(output)) throw new InvalidOperationException("Specify the temporary player path.");
            var result = BuildPipeline.BuildPlayer(new[] {"Assets/_Project/Scenes/MainMenu.unity"},
                output,BuildTarget.StandaloneOSX,BuildOptions.Development);
            if (result.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(result.summary.result.ToString());
        }
    }
}
