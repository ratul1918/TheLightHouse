using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class EnvironmentCampaignValidation
    {
        const string Session = "TheLightHouse.EnvironmentCampaign";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [InitializeOnLoadMethod]
        static void Subscribe() => EditorApplication.playModeStateChanged += PlayMode;

        public static void Run()
        {
            if (!PlayerSettings.productName.EndsWith(" Environment QA", StringComparison.Ordinal))
                throw new InvalidOperationException("Run in a project copy with a distinct product name ending in Environment QA. The fixture writes a New Game save.");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenu.unity");
            SessionState.SetBool(Session, true);
            EditorApplication.EnterPlaymode();
        }

        static async void PlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Session, false)) return;
            SessionState.EraseBool(Session);
            int exit = 0;
            try
            {
                await Awaitable.NextFrameAsync();
                Time.timeScale = 4f;
                var flow = Find<ActFlowController>();
                flow.StartNew();
                await Until(() => SceneManager.GetActiveScene().name == "Act1", "New Game opened Act 1");
                var initial = Find<AtmosphereController>();
                Check(Phase(initial, CampaignEnvironmentPhase.Arrival) && Mathf.Approximately(initial.FictionalHour, 6f),
                    "New Game starts at 06:00");
                Check(Value<float>(initial, "RainIntensity") == 0f, "opening ferry is dry");
                Time.timeScale = 1f;
                await Awaitable.NextFrameAsync();
                Capture("01-opening-dawn");
                Time.timeScale = 4f;
                await Until(() => Phase(initial, CampaignEnvironmentPhase.Morning), "ferry dock beat authorizes morning");
                if (SurfaceSurvey.Enabled) await SurfaceSurvey.Dock();
                SetExterior();
                Stage(initial, "A1-B04");
                Check(Value<bool>(initial, "IsBlending") && initial.FictionalHour < 12f, "daylight blends from the current sky");
                await Settled(initial);
                Capture("02-daylight");
                if (SurfaceSurvey.Enabled) SurfaceSurvey.Day();
                await Awaitable.WaitForSecondsAsync(5f);
                Check(Phase(initial, CampaignEnvironmentPhase.Daylight), "exploration time alone does not select a new phase");

                var second = await Load("Act2");
                SetExterior();
                Check(Phase(second, CampaignEnvironmentPhase.Sunset), "Act 2 begins fading towards sunset");
                await Until(() => second.FictionalHour >= 18f, "sunset progresses without entering the cellar");
                Capture("03-sunset");
                await Settled(second);
                Check(second.FictionalHour >= 21f, "night arrives independently of cellar clues");
                Stage(second, "A2-B01");
                Stage(second, "A2-B02");
                Check(Value<float>(second, "RainIntensity") == 0f, "twilight begins dry");
                Stage(second, "A2-B03");
                await Settled(second);
                Check(Value<float>(second, "RainIntensity") is > .2f and < .5f, "footprint milestone authorizes drizzle");
                Capture("04-night-rain");

                var third = await Load("Act3");
                SetExterior();
                var generator = Find<Generator>();
                var lamp = Find<LampController>();
                var flash = Find<StormController>();
                var mask = Find<NoiseMasking>();
                var rain = Find<ReferenceRain>();
                var options = Find<AccessibilityOptions>();
                await Until(() => Phase(third, CampaignEnvironmentPhase.MidnightStorm), "live generator failure authorizes peak storm");
                Check(Value<bool>(generator, "IsDead"), "generator authority commits failure");
                var bulbs = new SerializedObject(generator).FindProperty("electricLights");
                Check(bulbs.arraySize > 0 && Enumerable.Range(0, bulbs.arraySize).All(i =>
                    bulbs.GetArrayElementAtIndex(i).objectReferenceValue is not Light light || !light.enabled),
                    "generator electric lights are off");
                Check(lamp.CurrentState != LampState.FuelLit, "weather leaves beacon power with the lamp controller");
                await Settled(third);
                Check(Value<float>(third, "RainIntensity") > .95f, "Act 3 reaches peak rain");
                if (SurfaceSurvey.Enabled) await SurfaceSurvey.Storm();
                bool finalArt = GameObject.Find("Final Environment Geometry");
                if (finalArt)
                {
                    Check(Shader.GetGlobalFloat("_HarrowWindowRain") > .9f, "peak weather feeds the window material");
                    Check(GameObject.Find("Single-surface storm pane"), "the lantern deck has authored rain glass");
                    Check(GameObject.Find("Diesel generator assembly") && generator.GetComponent<Collider>().enabled &&
                        !generator.GetComponent<MeshRenderer>().enabled, "the diesel art retains the original interaction collider");
                    var stone = GameObject.Find("Jointed courtyard masonry").GetComponent<Renderer>();
                    var block = new MaterialPropertyBlock();
                    stone.GetPropertyBlock(block);
                    Check(block.GetFloat("_Smoothness") > stone.sharedMaterial.GetFloat("_Smoothness"),
                        "exposed masonry uses the existing wetness drive");
                }
                options.SetReduced(false);
                QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "PC"));
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                float normalRate = Value<float>(rain, "EmissionRate");
                Check(normalRate > 100f && !Value<bool>(rain, "IsSheltered"), "outdoor storm emits local rain");
                float thunderDelay = 0f;
                Action<float> listen = seconds =>
                {
                    if (mask.Reduction >= .99f) thunderDelay = seconds;
                };
                GameEvents.LightningAudioRequested += listen;
                try
                {
                    await Until(() => thunderDelay > 0f && flash.IsFlashing, "the storm produces a lightning flash");
                    Check(thunderDelay is > .4f and < 3f && mask.Reduction >= .99f, "thunder travel delay precedes noise masking");
                    float normalFlash = Value<float>(flash, "FlashIntensity");
                    Capture("05-midnight-storm");
                    options.SetReduced(true);
                    Check(normalFlash > Value<float>(flash, "FlashIntensity"), "reduced flashing lowers the same strike");
                    await Until(() => mask.Reduction < .99f, "audible thunder still activates the gameplay noise mask");
                }
                finally { GameEvents.LightningAudioRequested -= listen; }

                QualitySettings.SetQualityLevel(Array.IndexOf(QualitySettings.names, "Low"));
                await Awaitable.NextFrameAsync();
                await Awaitable.NextFrameAsync();
                Check(Value<float>(rain, "EmissionRate") < normalRate * .25f, "low quality and accessibility reduce rain density");
                SetInterior("generator-room", generator.transform.position);
                await Awaitable.WaitForSecondsAsync(.5f);
                Check(Value<bool>(rain, "IsSheltered") && Value<float>(rain, "EmissionRate") == 0f,
                    "sheltered generator room suppresses rain");
                FrameGenerator(generator);
                await Awaitable.NextFrameAsync();
                if (finalArt)
                {
                    await Awaitable.WaitForSecondsAsync(.3f);
                    Check(Value<bool>(rain, "IsSheltered"), "the new diesel roof shelters the restart stance");
                }
                Capture("06-generator-failure");
                var restoredStorm = await Load("Act3");
                Check(Phase(restoredStorm, CampaignEnvironmentPhase.MidnightStorm) && !Value<bool>(restoredStorm, "IsBlending"),
                    "generator checkpoint immediately restores the storm");
                var remote = Find<StormController>();
                remote.ApplyServerIntensity(0f);
                await Awaitable.WaitForSecondsAsync(1f);
                Check(remote.RemoteGain is > .85f and < 1f && Value<float>(restoredStorm, "RainIntensity") > .95f,
                    "remote weather stays inside the locally authorized phase");

                var fourth = await Load("Act4");
                Check(Phase(fourth, CampaignEnvironmentPhase.Investigation) && Value<float>(fourth, "RainIntensity") < .2f,
                    "Act 4 loads the eased, foggy investigation night");
                Find<HiddenCellarRoom>().Interact();
                await Awaitable.WaitForSecondsAsync(2f);
                var table = GameObject.Find("Radio & Ledger Workbench").transform.position;
                SetView(table + new Vector3(-.45f, .72f, 1.35f), table + Vector3.up * .37f);
                await Awaitable.NextFrameAsync();
                Capture("07-quiet-investigation");
                if (SurfaceSurvey.Enabled)
                {
                    SetView(new(1.3f,1.81f,-10.18f), new(0,1.5f,-6.5f));
                    await SurfaceSurvey.Torch();
                }

                var fifth = await Load("Act5");
                SetExterior();
                Check(Phase(fifth, CampaignEnvironmentPhase.Predawn) && fifth.FictionalHour < 5f, "Act 5 starts dark before dawn");
                var drowned = new SerializedObject(Find<DrownedManager>()).FindProperty("figures");
                Check(drowned.arraySize == 14, "the finale keeps its fourteen authored Drowned");
                Capture("08-predawn-finale");
                Stage(fifth, "A5-B03");
                await Settled(fifth);
                Check(Phase(fifth, CampaignEnvironmentPhase.DawnWatch) && fifth.FictionalHour < 6f,
                    "the countdown milestone still leaves the sun below the horizon");

                var director = Find<StoryDirector>();
                var restored = new HashSet<string> { "A5-B01", "A5-B02", "A5-B03" };
                Call(director, "RestoreCommitted", restored);
                bool retreat = false;
                Action<DawnReachedEvent> dawn = _ => retreat = true;
                GameEvents.DawnReached += dawn;
                try
                {
                    Call(Find<DawnController>(), "Restore", false, 0f);
                    await Until(() => retreat, "the existing countdown commits first light and publishes the Drowned retreat");
                }
                finally { GameEvents.DawnReached -= dawn; }
                await Settled(fifth);
                Check(Phase(fifth, CampaignEnvironmentPhase.Sunrise) && Value<float>(fifth, "RainIntensity") == 0f,
                    "authorized sunrise clears the storm");
                if (finalArt)
                    Check(Mathf.Approximately(Shader.GetGlobalFloat("_HarrowWindowRain"), 0),
                        "window streaks clear at authorized sunrise");
                SetExterior(lookToSea: true);
                await Awaitable.NextFrameAsync();
                Capture("09-final-sunrise");
                if (SurfaceSurvey.Enabled) SurfaceSurvey.Dawn();
                await VerifyDeparture();
                var sunrise = await Load("Act5");
                Check(Phase(sunrise, CampaignEnvironmentPhase.Sunrise) && !Value<bool>(sunrise, "IsBlending"),
                    "first-light checkpoint restores sunrise immediately");
                Debug.Log("ENVIRONMENT FIXTURE PASSED");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                exit = 1;
            }
            finally
            {
                Time.timeScale = 1f;
                if (Application.isBatchMode) EditorApplication.Exit(exit);
                else EditorApplication.ExitPlaymode();
            }
        }

        static async Awaitable<AtmosphereController> Load(string scene)
        {
            await SceneManager.LoadSceneAsync(scene);
            await Awaitable.NextFrameAsync();
            return Find<AtmosphereController>();
        }

        static async Awaitable VerifyDeparture()
        {
            var shoreline = Find<ShorelineEnding>();
            var player = Find<FirstPersonController>();
            var boatEnding = Find<BoatEnding>();
            var boatman = Find<Boatman>();
            var ferry = (Transform)new SerializedObject(boatman).FindProperty("boat").objectReferenceValue;
            var collider = shoreline.GetComponent<Collider>();
            Vector3 eye = collider.bounds.center;
            SetView(eye, eye + Vector3.back);
            player.GetComponent<CharacterController>().enabled = true;
            await Until(() => boatEnding.Prompt != null, "the shoreline farewell authorizes boarding", 65f);
            boatEnding.Interact();
            await Until(() => player.transform.parent == ferry, "the morning ferry seats the player for departure");
            await Awaitable.WaitForSecondsAsync(2f);
            var camera = player.GetComponentInChildren<Camera>();
            camera.transform.LookAt(new Vector3(0f, 8f, 0f));
            Capture("10-morning-ferry");
        }

        static T Find<T>() where T : Component
        {
            var component = Object.FindAnyObjectByType<T>();
            if (!component) throw new InvalidOperationException(typeof(T).Name + " is missing");
            return component;
        }

        static void SetExterior(bool lookToSea = false)
        {
            var dock = GameObject.Find("Dock Trigger");
            Vector3 at = dock ? dock.transform.position : new Vector3(-3.2f, 1.35f, -31.1f);
            Vector3 eye = at + new Vector3(-2.05f, 1.2f, -4.5f);
            SetView(eye, lookToSea ? eye + new Vector3(12f, .6f, .5f) : new Vector3(0f, 9.5f, 0f));
        }

        static void FrameGenerator(Generator generator)
        {
            Vector3 center = generator.GetComponent<Collider>().bounds.center;
            SetView(center + new Vector3(-.65f, .85f, -2.25f), center + Vector3.up * .2f);
        }

        static void SetInterior(string id, Vector3 target)
        {
            var room = Object.FindObjectsByType<RoomTrigger>().First(trigger => trigger.RoomId == id);
            var box = room.GetComponent<BoxCollider>();
            Vector3 eye = box.bounds.center;
            Vector3 offset = target - eye;
            if (offset.sqrMagnitude < .25f) eye -= Vector3.forward * .8f;
            SetView(eye, target);
        }

        static void SetView(Vector3 eye, Vector3 target)
        {
            var player = Find<FirstPersonController>();
            var camera = player.GetComponentInChildren<Camera>();
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            player.transform.position += eye - camera.transform.position;
            camera.transform.rotation = Quaternion.LookRotation(target - eye);
            Physics.SyncTransforms();
        }

        static void Stage(AtmosphereController owner, string beat) => Call(owner, "Beat", new StoryBeatTriggeredEvent(beat));

        static bool Phase(AtmosphereController owner, CampaignEnvironmentPhase phase) =>
            Value<CampaignEnvironmentPhase>(owner, "Phase") == phase;

        static T Value<T>(Component source, string name) => (T)source.GetType().GetProperty(name, Private).GetValue(source);

        static void Call(Component source, string method, params object[] arguments) =>
            source.GetType().GetMethod(method, Private).Invoke(source, arguments);

        static async Awaitable Settled(AtmosphereController controller) =>
            await Until(() => !Value<bool>(controller, "IsBlending"), "environment blend settled");

        static async Awaitable Until(Func<bool> condition, string message, float seconds = 28f)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
            Check(condition(), message);
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Debug.Log("ENVIRONMENT PASS " + message);
        }

        static void Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            SaveCameraFrame(name);
            FinalEnvironmentCameraCoverage.Capture(name, SaveCameraFrame);
        }

        static void SaveCameraFrame(string name)
        {
            var camera = Find<FirstPersonController>().GetComponentInChildren<Camera>();
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var target = new RenderTexture(1000, 560, 24);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
                string path = "evidence/campaign-environment";
                Directory.CreateDirectory(path);
                File.WriteAllBytes(Path.Combine(path, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                Object.Destroy(target);
                Object.Destroy(pixels);
            }
        }
    }
}
