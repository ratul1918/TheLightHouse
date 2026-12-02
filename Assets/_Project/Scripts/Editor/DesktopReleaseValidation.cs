using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class DesktopReleaseValidation
    {
        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Release QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Run in a disposable project with a product name ending in Release QA.");

            var failures = new List<string>();

            Check("voice and resource audio", () =>
            {
                var audio = AudioSystemValidationTest.RunAudioTests();
                Require(audio.AllPassed, string.Join("\n", audio.Errors));
            });
            Check("scene build", LevelBuildValidation.ValidateBatch);
            Check("interior routes", InteriorValidation.RunRoutes);
            Check("gameplay props", GameplayPropValidation.Run);
            Check("campaign", () =>
            {
                var campaign = CampaignPlaythroughVerifier.RunCampaignPlaythrough();
                Require(campaign.OverallSuccess && campaign.TotalBeatsChecked == 34, string.Join("\n", campaign.Issues));
            });
            Check("movement and AI", () =>
            {
                var movement = EditorTests.MovementAndAIBehaviourTest.RunAllTests();
                Require(movement.AllPassed, string.Join("\n", movement.Failures));
            });
            Check("saves", () =>
            {
                var saves = SaveSystemHardeningTest.RunAllTests();
                Require(saves.AllPassed, string.Join("\n", saves.Errors));
            });
            Check("spatial audio", SpatialAudioValidation.Run);
            Check("controls and settings", () =>
            {
                string report = EditorTests.SettingsControlsVerificationTest.RunTests();
                Require(report.StartsWith("=== ALL TESTS PASSED ===", StringComparison.Ordinal), report);
            });

            if (failures.Count != 0)
                throw new InvalidOperationException(string.Join("\n", failures));
            Debug.Log("Desktop release validation passed all nine checks.");

            void Check(string label, Action action)
            {
                try
                {
                    action();
                    Debug.Log($"Desktop release pass: {label}");
                }
                catch (Exception error)
                {
                    failures.Add($"{label}: {error.Message}");
                }
            }
        }

        static void Require(bool condition, string failure)
        {
            if (!condition) throw new InvalidOperationException(failure);
        }
    }
}
