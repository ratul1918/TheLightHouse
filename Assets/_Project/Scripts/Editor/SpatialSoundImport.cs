using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace TheLightHouse.Editor
{
    public static class SpatialSoundImport
    {
        const string Root = "Assets/_Project/Audio";
        const string ManifestPath = Root + "/generated-placeholders.json";
        const string BindingPath = "Assets/_Project/Resources/AudioCueBindings.asset";
        static readonly string[] Directories = { Root + "/SFX", Root + "/Ambience", Root + "/Music",
            Root + "/Weather", Root + "/Ocean", Root + "/Footsteps", Root + "/Interactions",
            Root + "/Enemies", Root + "/Foley", Root + "/Machinery", Root + "/MiniGames" };
        static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { ".wav", ".ogg", ".mp3" };

        [Serializable] sealed class Manifest
        {
            public Entry[] entries = Array.Empty<Entry>();
        }

        [Serializable] sealed class Entry
        {
            public string path, checksum;
        }

        [MenuItem("TheLightHouse/Audio/Export Sound List")]
        public static void Export()
        {
            string[] headers = { "ID", "Category", "Description", "Loop", "Length hint", "Where it plays", "Delivery file", "Search terms" };
            var lines = AudioCueCatalog.Load().entries.Select(cue => new[]
            {
                cue.id, cue.category, cue.description, cue.loop ? "yes" : "no",
                cue.seconds.ToString("0.##", CultureInfo.InvariantCulture) + " s", cue.where,
                cue.directory + "/" + cue.filename, cue.search
            }).ToArray();
            string MarkdownRow(IEnumerable<string> cells) => "| " + string.Join(" | ", cells.Select(cell => cell.Replace("|", "\\|"))) + " |";
            string CsvRow(IEnumerable<string> cells) => string.Join(",", cells.Select(cell => "\"" + cell.Replace("\"", "\"\"") + "\""));
            Directory.CreateDirectory("docs/audio");
            File.WriteAllLines("docs/audio/sound-list.csv", new[] { CsvRow(headers) }.Concat(lines.Select(CsvRow)));
            File.WriteAllLines("docs/audio/sound-list.md", new[]
            {
                "# Sound list", "",
                "Paths are relative to `Assets/_Project/Audio/`. Existing protected voice cues keep their shipped recordings.", "",
                MarkdownRow(headers), MarkdownRow(headers.Select(_ => "---"))
            }.Concat(lines.Select(MarkdownRow)));
            Debug.Log($"Exported {lines.Length} sound cues.");
        }

        [MenuItem("TheLightHouse/Audio/Import Sounds")]
        public static void Import()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            GameAudioMixerBuilder.BuildMixer(false);
            CreateProfiles();
            var bindings = AssetDatabase.LoadAssetAtPath<AudioCueBindings>(BindingPath);
            if (!bindings)
            {
                bindings = ScriptableObject.CreateInstance<AudioCueBindings>();
                AssetDatabase.CreateAsset(bindings, BindingPath);
            }
            var entries = new List<AudioCueBindings.Binding>();
            foreach (var cue in AudioCueCatalog.Load().entries)
            {
                if (cue.protectedClip || !File.Exists(cue.DeliveryPath)) continue;
                string path = cue.DeliveryPath;
                if (AssetImporter.GetAtPath(path) is not AudioImporter importer) continue;
                // Keep the bank's per-clip PCM, compressed and streaming settings on a rebind.
                if (importer.userData == "Harrow Foley")
                {
                    var recording = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (recording) entries.Add(new AudioCueBindings.Binding { id = cue.id, clip = recording });
                    continue;
                }
                var settings = importer.defaultSampleSettings;
                settings.loadType = cue.loop || cue.seconds >= 15f ? AudioClipLoadType.Streaming :
                    AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .4f;
                settings.preloadAudioData = settings.loadType == AudioClipLoadType.CompressedInMemory &&
                    cue.seconds < 3f && (cue.category == "Footsteps" || cue.category == "UI");
                importer.defaultSampleSettings = settings;
                importer.forceToMono = !(cue.bus == "Music" || (cue.bus == "Ambience" && cue.profile == "Screen"));
                importer.loadInBackground = cue.loop || cue.seconds >= 3f;
                importer.SaveAndReimport();
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip) entries.Add(new AudioCueBindings.Binding { id = cue.id, clip = clip });
            }
            bindings.entries = entries.ToArray();
            EditorUtility.SetDirty(bindings);
            AssetDatabase.SaveAssets();
            Coverage();
        }

        static void CreateProfiles()
        {
            const string folder = "Assets/_Project/Resources/AudioProfiles";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/_Project/Resources", "AudioProfiles");
            foreach (var name in AudioCueCatalog.Load().entries.Select(cue => cue.profile).Distinct())
            {
                string path = folder + "/" + name + ".asset";
                if (AssetDatabase.LoadAssetAtPath<AudioSourceProfile>(path)) continue;
                var profile = UnityEngine.Object.Instantiate(AudioSourceProfile.Resolve(name));
                profile.name = name;
                profile.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(profile, path);
            }
        }

        [MenuItem("TheLightHouse/Audio/Coverage Report")]
        public static void Coverage()
        {
            var cues = AudioCueCatalog.Load().entries;
            var manifest = ReadManifest().entries.ToDictionary(entry => entry.path, StringComparer.Ordinal);
            var expected = new HashSet<string>(StringComparer.Ordinal);
            var missing = new List<string>();
            var placeholders = new List<string>();
            int matched = 0, shipped = 0;
            foreach (var cue in cues)
            {
                string path = cue.DeliveryPath;
                bool fallback = !string.IsNullOrEmpty(cue.fallback) && Resources.Load<AudioClip>(cue.fallback);
                if (!cue.protectedClip) expected.Add(path);
                if (!cue.protectedClip && File.Exists(path))
                {
                    if (manifest.TryGetValue(path, out var entry) && Checksum(path) == entry.checksum)
                        placeholders.Add(path);
                    else matched++;
                }
                else if (fallback) shipped++;
                else missing.Add(path);
            }
            var unmatched = Directories.Where(Directory.Exists)
                .SelectMany(path => Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                .Select(path => path.Replace('\\', '/')).Where(path => Extensions.Contains(Path.GetExtension(path)) && !expected.Contains(path));
            Debug.Log($"Audio coverage: {matched} delivered, {placeholders.Count} placeholders, {shipped} shipped fallbacks, {missing.Count} missing.\n" +
                "Missing:\n" + string.Join("\n", missing) + "\nUnmatched:\n" + string.Join("\n", unmatched));
        }

        [MenuItem("TheLightHouse/Audio/Generate Placeholder Sounds")]
        public static void Generate()
        {
            var entries = ReadManifest().entries.ToDictionary(entry => entry.path, StringComparer.Ordinal);
            int generated = 0;
            foreach (var cue in AudioCueCatalog.Load().entries)
            {
                string path = cue.DeliveryPath;
                if (cue.protectedClip || File.Exists(path) ||
                    (!string.IsNullOrEmpty(cue.fallback) && Resources.Load<AudioClip>(cue.fallback))) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                WriteWav(cue, path);
                entries[path] = new Entry { path = path, checksum = Checksum(path) };
                generated++;
            }
            File.WriteAllText(ManifestPath, JsonUtility.ToJson(new Manifest { entries = entries.Values.ToArray() }, true));
            Debug.Log($"Generated {generated} procedural audio placeholders.");
            Import();
        }

        static Manifest ReadManifest() => File.Exists(ManifestPath) ?
            JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath)) : new Manifest();

        static string Checksum(string path)
        {
            using var stream = File.OpenRead(path);
            using var hash = SHA256.Create();
            return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        static void WriteWav(AudioCue cue, string path)
        {
            const int SampleRate = 22050;
            float seconds = cue.loop ? Mathf.Clamp(cue.seconds, 2f, 6f) : Mathf.Clamp(cue.seconds, .15f, 2f);
            int samples = Mathf.RoundToInt(seconds * SampleRate);
            uint random = 2166136261;
            foreach (char character in cue.id) random = unchecked((random ^ character) * 16777619);
            using var stream = new FileStream(path, FileMode.CreateNew);
            using var writer = new BinaryWriter(stream);
            void FourCC(string value) => writer.Write(System.Text.Encoding.ASCII.GetBytes(value));
            FourCC("RIFF"); writer.Write(36 + samples * 2); FourCC("WAVE"); FourCC("fmt ");
            writer.Write(16); writer.Write((short)1); writer.Write((short)1); writer.Write(SampleRate);
            writer.Write(SampleRate * 2); writer.Write((short)2); writer.Write((short)16);
            FourCC("data"); writer.Write(samples * 2);
            float low = 0f;
            bool hum = cue.id == "device.generator.hum" || cue.id == "device.glass" || cue.bus == "Music";
            for (int i = 0; i < samples; i++)
            {
                float progress = (float)i / samples;
                random = unchecked(random * 1664525 + 1013904223);
                low = Mathf.Lerp(low, (random >> 8) / 8388608f - 1f, cue.loop ? .03f : .22f);
                float envelope = cue.loop ? Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * 50f) :
                    Mathf.Clamp01(progress * 45f) * Mathf.Pow(1f - progress, 3f);
                float frequency = cue.bus == "Music" ? 83f : 55f;
                float signal = hum ? Mathf.Sin(i * frequency * (2f * Mathf.PI / SampleRate)) * .55f + low * .1f : low;
                writer.Write((short)(envelope * signal * (cue.loop ? 4500f : 11000f)));
            }
        }
    }
}
