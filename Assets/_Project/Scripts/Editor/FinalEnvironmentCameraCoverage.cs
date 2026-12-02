using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    internal static class FinalEnvironmentCameraCoverage
    {
        internal static void Capture(string phase, Action<string> capture)
        {
            if (Environment.GetEnvironmentVariable("LIGHTHOUSE_FINAL_ENVIRONMENT_CAPTURE") != "1") return;
            var actor = Object.FindAnyObjectByType<FirstPersonController>();
            var camera = actor.GetComponentInChildren<Camera>();
            Vector3 originalPosition = actor.transform.position;
            Quaternion originalRotation = camera.transform.rotation;

            void Frame(string name, Vector3 eye, Vector3 target)
            {
                actor.transform.position += eye - camera.transform.position;
                camera.transform.rotation = Quaternion.LookRotation(target - eye);
                Physics.SyncTransforms();
                capture("final-" + name);
            }

            void Prop(string name, Component prop, Vector3 eyeOffset, Vector3 targetOffset)
            {
                if (!prop) return;
                Vector3 point = prop.transform.position;
                Frame(name, point + eyeOffset, point + targetOffset);
            }

            try
            {
                switch (phase)
                {
                    case "02-daylight":
                        Frame("02-dock", new(-3.18f, 1.77f, -35.7f), new(-3.1f, .8f, -25.2f));
                        Frame("03-coastal-approach", new(-.80f, 1.79f, -25.3f), new(-8f, .8f, -14f));
                        Frame("04-lighthouse-exterior", new(.68f, 1.85f, -20.6f), new(0, 11.6f, 0));
                        Frame("05-main-entrance", new(1.65f, 1.68f, -9.05f), new(0, 1.60f, -5.4f));
                        Frame("06-interior-corridor", new(-8.20f, -.75f, -.75f), new(-8f, -3.1f, 5.5f));
                        break;
                    case "05-midnight-storm":
                        Frame("15-nighttime-coastline", new(-2.4f, 1.75f, -24f), new(-14.80f, -.20f, -28.4f));
                        float deck = LighthouseLayoutSettings.LanternDeckHeight;
                        Frame("10-lantern-room", new(1.84f, deck + 1.64f, -1.75f), new(0, deck + 1.36f, 0));
                        Frame("11-window-rain", new(-1.92f, deck + 1.75f, 1.95f), new(-3.43f, deck + 1.52f, 2.17f));
                        var ramp = MovementCheck.TowerFlights().First();
                        Frame("07-staircase", ramp[8] + Vector3.up * 1.62f, ramp[29] + Vector3.up * .46f);
                        break;
                    case "06-generator-failure":
                        var dynamo = Object.FindAnyObjectByType<CrankStation>();
                        Prop("09-dynamo", dynamo, new(.13f, .79f, -1.45f), new(0, .12f, 0));
                        break;
                    case "07-quiet-investigation":
                        var table = GameObject.Find("Radio & Ledger Workbench");
                        if (table)
                        {
                            Vector3 point = table.transform.position;
                            Frame("13-radio-investigation", new(-8.10f, -2.70f, 9.1f), point + Vector3.up * .32f);
                        }
                        Frame("14-keepers-quarters", new(.03f, 8.18f, -.74f), new(1.19f, 7.35f, 1.34f));
                        break;
                    case "08-predawn-finale":
                        Frame("17-flooded-courtyard", new(.18f, 1.76f, -9.88f), new(1.6f, .08f, -17.5f));
                        break;
                    case "09-final-sunrise":
                        Frame("19-shoreline-farewell", new(-.15f, 1.77f, -24f), new(-10f, .13f, -32f));
                        break;
                    case "04-night-rain":
                        var storage = GameObject.Find("Reserve storage padlock");
                        if (storage) Prop("12-reserve-storage", storage.transform, new(1.30f, .62f, -.12f), Vector3.zero);
                        break;
                }
                Debug.Log($"FINAL ENVIRONMENT CAMERA STAGE {SceneManager.GetActiveScene().name}: {phase}");
            }
            finally
            {
                actor.transform.position = originalPosition;
                camera.transform.rotation = originalRotation;
                Physics.SyncTransforms();
            }
        }
    }
}
