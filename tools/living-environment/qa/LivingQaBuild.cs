// Install in an isolated QA project. Two players share one driver and differ only by authored scene inputs.
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
namespace TheLightHouse.Editor
{
    public static class LivingQaBuild
    {
        public static void Build()
        {
            if (!PlayerSettings.productName.EndsWith(" Native Campaign QA",StringComparison.Ordinal))
                throw new InvalidOperationException("Use the disposable campaign project.");
            var sceneFolder = Environment.GetEnvironmentVariable("LIGHTHOUSE_VIEW_SCENES") ?? "Assets/_Project/Scenes";
            string output = Environment.GetEnvironmentVariable("LIGHTHOUSE_QA_PLAYER");
            var scenes = new[]{"Assets/_Project/Scenes/MainMenu.unity"}.Concat(Enumerable.Range(1,5)
                .Select(i=>$"{sceneFolder}/Act{i}.unity")).ToArray();
            EditorUserBuildSettings.SetPlatformSettings("Standalone","Architecture","arm64");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "org.harrowrock.qa.living");
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneOSX,new[]{GraphicsDeviceType.Metal});
            bool allocationProbe = Environment.GetEnvironmentVariable("LIGHTHOUSE_LIVING_DEVELOPMENT") == "1";
            if (allocationProbe)
                scenes = scenes.Concat(Enumerable.Range(1,5).Select(i=>$"Assets/LivingBefore/Act{i}.unity")).ToArray();
            var options = allocationProbe ? BuildOptions.Development : BuildOptions.None;
            var result = BuildPipeline.BuildPlayer(scenes,output,BuildTarget.StandaloneOSX,options);
            if(result.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException(result.summary.result.ToString());
        }
    }
}
