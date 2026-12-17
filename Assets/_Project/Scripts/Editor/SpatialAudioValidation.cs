using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

namespace TheLightHouse.Editor
{
    public static class SpatialAudioValidation
    {
        [MenuItem("TheLightHouse/Audio/Validate")]
        public static void Run()
        {
            var issues = new List<string>();
            if (Application.isPlaying)
            {
                ValidateLiveSources(issues);
            }
            else
            {
                ValidateCatalog(issues);
                TestAcousticsAndFootsteps(issues);
                TestMaterialBank(issues);
                TestBeatOrder(issues);
                Debug.Log("Audio validation: real-world playback, source counts and DSP require a Play Mode run.");
            }
            foreach (string issue in issues) Debug.LogError("Audio validation: " + issue);
            if (issues.Count != 0) throw new InvalidOperationException($"Audio validation found {issues.Count} issue(s).");
            Debug.Log("Audio validation completed with no issues in the checks run.");
        }

        public static void RunBatch()
        {
            try { Run(); EditorApplication.Exit(0); }
            catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        }

        static void ValidateCatalog(List<string> issues)
        {
            var catalog = AudioCueCatalog.Load();
            var mixer = Resources.Load<AudioMixer>("GameAudioMixer");
            if (catalog.entries.Length == 0) issues.Add("Catalog is empty.");
            if (!mixer) { issues.Add("GameAudioMixer is missing."); return; }
            var groups = new HashSet<string>(mixer.FindMatchingGroups("").Select(group => group.name));
            foreach (string group in new[] { "Master", "Voice", "Radio", "SFX", "Ambience", "Music", "UI" })
                if (!groups.Contains(group)) issues.Add($"Missing mixer group {group}.");
            foreach (string name in new[] { "Normal", "Hiding", "Reading", "Storm", "Finale", "Underwater-muffle" })
                if (!mixer.FindSnapshot(name)) issues.Add($"Missing mixer snapshot {name}.");

            var ids = new HashSet<string>();
            var paths = new HashSet<string>();
            var registry = Resources.Load<AudioCueBindings>("AudioCueBindings");
            var bindings = registry ? registry.entries.ToDictionary(entry => entry.id, entry => entry.clip) :
                new Dictionary<string, AudioClip>();
            var audioConfiguration = new GameObject("Audio Validation Settings") { hideFlags = HideFlags.HideAndDontSave };
            audioConfiguration.SetActive(false);
            var configuration = audioConfiguration.AddComponent<SpatialAudio>();
            int unmeasured = 0;
            long bytes = 0;
            try
            {
                if (AudioSettings.GetConfiguration().numRealVoices > configuration.VoiceCap)
                    issues.Add("Unity's real voice limit exceeds the spatial audio cap.");
                foreach (var cue in catalog.entries)
                {
                    if (!ids.Add(cue.id) || !paths.Add(cue.DeliveryPath) || string.IsNullOrWhiteSpace(cue.id))
                        issues.Add($"Duplicate or empty cue slot {cue.id}.");
                    if (!groups.Contains(cue.bus)) issues.Add($"{cue.id} has no mixer group.");
                    var preset = AudioSourceProfile.Resolve(cue.profile);
                    if (!preset) issues.Add($"{cue.id} has no source profile.");
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(cue.DeliveryPath);
                    if (!clip || cue.protectedClip) continue;
                    if (!bindings.TryGetValue(cue.id, out var binding) || binding != clip)
                        issues.Add($"{cue.id} has an unbound delivery. Run Import Sounds.");
                    bytes += Profiler.GetRuntimeMemorySizeLong(clip);

                    var importer = AssetImporter.GetAtPath(cue.DeliveryPath);
                    if (TryPeak(importer, out float peak))
                    {
                        Vector2 range = configuration.AllowedPeak;
                        if (peak < range.x || peak > range.y)
                            issues.Add($"{cue.id} peak {peak:F3} is outside {range.x:F3}–{range.y:F3}.");
                    }
                    else unmeasured++;
                }
            }
            finally { Object.DestroyImmediate(audioConfiguration); }
            Debug.Log($"Catalog: {ids.Count} slots. Imported clip objects: {bytes / 1048576d:F2} MiB of an 8192 MiB target. " +
                $"{unmeasured} clips had no waveform data. Streaming buffers and live DSP require profiler measurement.");
        }

        static void TestMaterialBank(List<string> issues)
        {
            var bindings = Resources.Load<AudioCueBindings>("AudioCueBindings");
            if (!bindings) { issues.Add("Missing cue bindings."); return; }
            var clips = bindings.entries.ToDictionary(entry => entry.id, entry => entry.clip);
            string[] materials = { "wood", "plank", "grass", "mud", "gravel", "stone", "concrete",
                "metal", "wetstone", "water", "sand" };
            string[] motions = { "walk", "sprint", "crouch", "takeoff", "land" };
            foreach (var material in materials)
            foreach (var motion in motions)
            {
                string id = $"footstep.{material}.{motion}.";
                if (!clips.TryGetValue(id + "01", out var a) || !clips.TryGetValue(id + "02", out var b) ||
                    !a || !b || a == b || a.channels != 1 || b.channels != 1)
                    issues.Add($"Expected two distinct mono contacts for {material} {motion}.");
            }
            foreach (var slot in AudioCueCatalog.Load().entries)
            {
                if (AssetImporter.GetAtPath(slot.DeliveryPath) is not AudioImporter importer ||
                    importer.userData != "Harrow Foley") continue;
                var settings = importer.defaultSampleSettings;
                if (slot.seconds > 9 && settings.loadType != AudioClipLoadType.Streaming)
                    issues.Add($"Long recording {slot.id} should stream.");
                if (slot.seconds <= 1.6f && (!settings.preloadAudioData ||
                    settings.compressionFormat != AudioCompressionFormat.PCM))
                    issues.Add($"Short contact {slot.id} should use preloaded PCM.");
            }
            Debug.Log($"Checked {materials.Length * motions.Length} contact pairs and recorded cue import settings.");
        }

        static bool TryPeak(AssetImporter importer, out float peak)
        {
            peak = 0f;
            var type = typeof(AudioImporter).Assembly.GetType("UnityEditor.AudioUtil") ??
                typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.AudioUtil");
            var method = type?.GetMethod("GetMinMaxData", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(AudioImporter) }, null);
            if (method == null || importer is not AudioImporter || method.Invoke(null, new object[] { importer }) is not float[] samples || samples.Length == 0)
                return false;
            foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
            return true;
        }

        static void TestAcousticsAndFootsteps(List<string> issues)
        {
            var fixture = new GameObject("Audio Validation Fixture") { hideFlags = HideFlags.HideAndDontSave };
            var door = new GameObject("Acoustic Test Door") { hideFlags = HideFlags.HideAndDontSave };
            var settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            try
            {
                fixture.transform.position = new Vector3(9500f, 9500f, 9500f);
                var occlusion = fixture.AddComponent<AudioOcclusion>();
                door.AddComponent<BoxCollider>();
                var controller = door.AddComponent<Door>();
                door.transform.position = fixture.transform.position + 2f * Vector3.forward;
                Physics.SyncTransforms();
                Vector3 from = fixture.transform.position;
                Vector3 to = from + 4f * Vector3.forward;
                Vector2 closed = occlusion.Measure(from, to, null, null, false);
                typeof(Door).GetField("open", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(controller, true);
                Vector2 open = occlusion.Measure(from, to, null, null, false);
                if (!(closed.x < open.x && closed.y < open.y && Mathf.Approximately(1f, open.x)))
                    issues.Add($"Closed and open door occlusion differs incorrectly. Closed {closed}, open {open}.");
                Vector2 floor = occlusion.Measure(from, from + Vector3.up * 4f, null, null, true);
                if (!(floor.x > 0f && floor.x < 1f && floor.y < 22000f))
                    issues.Add($"Crane across-floor filter must leave an audible, dull signal. Measured {floor}.");

                var step = fixture.AddComponent<FootstepSystem>();
                float radius = -1f, gain = -1f;
                string played = null;
                void Noise(NoiseEmittedEvent value) { if (value.Source == fixture) radius = value.Loudness; }
                void Cue(AudioCueEvent value)
                {
                    if (!value.Id.StartsWith("footstep.", StringComparison.Ordinal)) return;
                    gain = value.Gain;
                    played = value.Id;
                }
                void Movement(string mode, Action run)
                {
                    radius = gain = -1f;
                    run();
                    if (radius <= 0f || !Mathf.Approximately(gain, step.GainForRadius(radius)) ||
                        played == null || !played.Contains("." + mode + "."))
                        issues.Add($"{mode} step gain {gain} did not match emitted radius {radius}.");
                }
                GameEvents.NoiseEmitted += Noise;
                GameEvents.AudioCueRequested += Cue;
                try
                {
                    Movement("walk", () => step.Step(false, false, settings));
                    Movement("sprint", () => step.Step(false, true, settings));
                    Movement("crouch", () => step.Step(true, false, settings));
                    Movement("takeoff", () => step.Takeoff(settings));
                    Movement("land", () => step.Land(settings.referenceLandingSpeed, settings));
                    radius = -1f;
                    step.Land(0f, settings);
                    if (radius >= 0f) issues.Add("Sub-threshold landings should be silent.");

                    fixture.SetActive(false);
                    var runtime = fixture.AddComponent<SpatialAudio>();
                    const string MissingId = "validation.missing";
                    var slots = (Dictionary<string, AudioCue>)typeof(SpatialAudio)
                        .GetField("cues", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(runtime);
                    slots.Add(MissingId, new AudioCue { id = MissingId, fallback = "" });
                    runtime.Play(new(MissingId, from));
                    runtime.Loop(MissingId, fixture, from, 1f);
                }
                finally
                {
                    GameEvents.NoiseEmitted -= Noise;
                    GameEvents.AudioCueRequested -= Cue;
                }
            }
            finally
            {
                Object.DestroyImmediate(door);
                Object.DestroyImmediate(fixture);
                Object.DestroyImmediate(settings);
            }
        }

        static void TestBeatOrder(List<string> issues)
        {
            const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
            var method = typeof(StoryDirector).GetMethod("TryTrigger", Private);
            var signal = typeof(StoryDirector).GetMethod("Signal", Private);
            var documented = Regex.Matches(File.ReadAllText("docs/story-beats.md"), @"(?m)^\| (A\d-B\d\d) \|")
                .Cast<Match>().Select(match => match.Groups[1].Value).ToArray();
            for (int act = 1; act <= 5; act++)
            {
                var preview = EditorSceneManager.OpenPreviewScene($"Assets/_Project/Scenes/Act{act}.unity");
                var fired = new List<string>();
                void Beat(StoryBeatTriggeredEvent value) => fired.Add(value.Id);
                GameEvents.StoryBeatTriggered += Beat;
                try
                {
                    var director = preview.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StoryDirector>(true))
                        .SingleOrDefault();
                    if (!director) { issues.Add($"Act {act} has no unique StoryDirector."); continue; }
                    var core = (StoryBeat[])typeof(StoryDirector).GetField("beats", Private).GetValue(director);
                    var optional = (StoryBeat[])typeof(StoryDirector).GetField("optionalBeats", Private).GetValue(director);
                    var dictionary = core.Concat(optional ?? Array.Empty<StoryBeat>()).Where(beat => beat)
                        .ToDictionary(beat => beat.id);
                    var expected = documented.Where(id => id.StartsWith($"A{act}-", StringComparison.Ordinal)).ToArray();
                    foreach (string id in expected)
                    {
                        if (!dictionary.TryGetValue(id, out var beat)) { issues.Add($"Act {act} lacks {id}."); continue; }
                        if (beat.trigger == StoryTrigger.Signal) signal.Invoke(director, new object[] { beat.triggerId });
                        else method.Invoke(director, new object[] { beat.trigger, beat.triggerId });
                    }
                    if (!fired.SequenceEqual(expected))
                        issues.Add($"Act {act} beat sequence was {string.Join(", ", fired)}.");
                }
                finally
                {
                    GameEvents.StoryBeatTriggered -= Beat;
                    EditorSceneManager.ClosePreviewScene(preview);
                }
            }
        }

        static void ValidateLiveSources(List<string> issues)
        {
            var runtime = SpatialAudio.Instance;
            if (!runtime) { issues.Add("Spatial Audio runtime is missing."); return; }
            var active = Object.FindObjectsByType<AudioSource>().Where(source => source.isPlaying).ToArray();
            if (active.Length > runtime.VoiceCap)
                issues.Add($"Active sources {active.Length} exceed the cap of {runtime.VoiceCap}.");
            foreach (var source in active)
            {
                if (!source.outputAudioMixerGroup) issues.Add($"{source.name} has no mixer group.");
                if (source.spatialBlend > 0f && !runtime.HasWorldProfile(source)) issues.Add($"{source.name} has no world profile.");
            }
            long bytes = active.Select(source => source.clip).Where(clip => clip).Distinct().Sum(clip => Profiler.GetRuntimeMemorySizeLong(clip));
            Debug.Log($"Active audio clips: {bytes / 1048576d:F2} MiB of an 8192 MiB target, {active.Length} active sources.");
        }
    }
}
