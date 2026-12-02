using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using TheLightHouse.Voice;

namespace TheLightHouse.Editor
{
    public static class GameAudioMixerBuilder
    {
        public const string MixerPath = "Assets/_Project/Resources/GameAudioMixer.mixer";
        public const string SpeakersFolder = "Assets/_Project/Audio/Voice/Speakers";

        [MenuItem("TheLightHouse/Audio/Build Game Audio Mixer")]
        public static AudioMixer BuildMixer() => BuildMixer(true);

        public static AudioMixer BuildMixer(bool configureSpeakers)
        {

            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var controllerType = mixer ? mixer.GetType() : AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UnityEditor.Audio.AudioMixerController")).First(type => type != null);
            var asm = controllerType.Assembly;
            var groupType = asm.GetType("UnityEditor.Audio.AudioMixerGroupController");
            var paramType = asm.GetType("UnityEditor.Audio.ExposedAudioParameter");

            if (mixer == null)
            {
                var createMethod = controllerType.GetMethod("CreateMixerControllerAtPath", BindingFlags.Public | BindingFlags.Static);
                mixer = (AudioMixer)createMethod.Invoke(null, new object[] { MixerPath });
                AssetDatabase.ImportAsset(MixerPath);
            }

            // Inspect or create child groups
            var masterProp = controllerType.GetProperty("masterGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var masterGroup = masterProp.GetValue(mixer);

            var createGroupMethod = controllerType.GetMethod("CreateNewGroup", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { typeof(string), typeof(bool) }, null);
            var addChildMethod = controllerType.GetMethod("AddChildToParent", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new[] { groupType, groupType }, null);
            var getAllGroupsMethod = controllerType.GetMethod("GetAllAudioGroupsSlow", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var allGroups = (System.Collections.IList)getAllGroupsMethod.Invoke(mixer, null);

            string[] requiredGroups = { "Voice", "Radio", "SFX", "Ambience", "Music", "UI", "Thomas Crane", "The Drowned", "Body" };
            var children = groupType.GetProperty("children", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            object Find(string name) => ((System.Collections.IList)getAllGroupsMethod.Invoke(mixer, null))
                .Cast<UnityEngine.Object>().FirstOrDefault(group => group.name == name);
            foreach (var name in requiredGroups)
            {
                object child = Find(name);
                object parent = name == "Body" ? Find("SFX") :
                    name is "Thomas Crane" or "The Drowned" ? Find("Voice") : masterGroup;
                if (child == null)
                {
                    child = createGroupMethod.Invoke(mixer, new object[] { name, false });
                    addChildMethod.Invoke(mixer, new[] { child, parent });
                }
                else if (parent != masterGroup)
                {
                    var current = (Array)children.GetValue(masterGroup);
                    var remaining = current.Cast<object>().Where(group => group != child).ToArray();
                    if (remaining.Length != current.Length)
                    {
                        var updated = Array.CreateInstance(groupType, remaining.Length);
                        Array.Copy(remaining, updated, remaining.Length);
                        children.SetValue(masterGroup, updated);
                        addChildMethod.Invoke(mixer, new[] { child, parent });
                    }
                }
                if (name is "UI" or "Body")
                {
                    const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
                    var effects = (Array)groupType.GetProperty("effects", Instance).GetValue(child);
                    foreach (UnityEngine.Object effect in effects)
                    {
                        if (!string.IsNullOrEmpty(effect.name)) continue;
                        effect.name = "Attenuation";
                        EditorUtility.SetDirty(effect);
                    }
                }
            }

            // Expose volume parameters
            var exposedProp = controllerType.GetProperty("exposedParameters", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var currentExposed = (Array)exposedProp.GetValue(mixer);
            var exposedList = currentExposed != null ? currentExposed.Cast<object>().ToList() : new System.Collections.Generic.List<object>();

            allGroups = (System.Collections.IList)getAllGroupsMethod.Invoke(mixer, null);
            var getGuidMethod = groupType.GetMethod("GetGUIDForVolume", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

            var paramMap = new System.Collections.Generic.Dictionary<string, string>
            {
                { "Master", "MasterVolume" },
                { "Voice", "VoiceVolume" },
                { "Radio", "RadioVolume" },
                { "SFX", "SfxVolume" },
                { "Ambience", "AmbienceVolume" },
                { "Music", "MusicVolume" },
                { "UI", "UIVolume" }
            };

            foreach (var kvp in paramMap)
            {
                object targetGroup = null;
                foreach (var g in allGroups)
                {
                    var nameProp = groupType.GetProperty("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if ((string)nameProp.GetValue(g) == kvp.Key) { targetGroup = g; break; }
                }

                if (targetGroup != null)
                {
                    var guid = (GUID)getGuidMethod.Invoke(targetGroup, null);
                    bool alreadyExposed = false;
                    foreach (var exp in exposedList)
                    {
                        var expNameField = paramType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                        if ((string)expNameField.GetValue(exp) == kvp.Value) { alreadyExposed = true; break; }
                    }

                    if (!alreadyExposed)
                    {
                        var newParam = Activator.CreateInstance(paramType);
                        paramType.GetField("guid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(newParam, guid);
                        paramType.GetField("name", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(newParam, kvp.Value);
                        exposedList.Add(newParam);
                    }
                }
            }

            var newArray = Array.CreateInstance(paramType, exposedList.Count);
            for (int i = 0; i < exposedList.Count; i++) newArray.SetValue(exposedList[i], i);
            exposedProp.SetValue(mixer, newArray);

            ConfigureSnapshots(mixer, controllerType, groupType);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();

            if (configureSpeakers)
            {
                Directory.CreateDirectory(SpeakersFolder);
                BuildSpeakers(mixer);
            }
            Debug.Log($"[GameAudioMixerBuilder] Audio mixer successfully configured at {MixerPath}.");
            return mixer;
        }

        static void ConfigureSnapshots(AudioMixer mixer, Type controller, Type groupType)
        {
            const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var start = controller.GetProperty("startSnapshot", Instance);
            var target = controller.GetProperty("TargetSnapshot", Instance);
            var clone = controller.GetMethod("CloneNewSnapshotFromTarget", Instance);
            var snapshots = controller.GetProperty("snapshots", Instance);
            var normal = (AudioMixerSnapshot)start.GetValue(mixer);
            normal.name = "Normal";
            EditorUtility.SetDirty(normal);
            foreach (string name in new[] { "Hiding", "Reading", "Storm", "Finale", "Underwater-muffle" }
                .Concat(AudioMixState.CampaignSnapshots.Select(item => item.Name)))
            {
                var list = (Array)snapshots.GetValue(mixer);
                if (list.Cast<AudioMixerSnapshot>().Any(item => item.name == name)) continue;
                target.SetValue(mixer, normal);
                object result = clone.Invoke(mixer, new object[] { false });
                var snapshot = result as AudioMixerSnapshot ?? (AudioMixerSnapshot)target.GetValue(mixer);
                if (!snapshot || snapshot == normal)
                    throw new InvalidOperationException($"Unity did not create audio snapshot {name}.");
                snapshot.name = name;
                EditorUtility.SetDirty(snapshot);
            }
            target.SetValue(mixer, normal);

            var setVolume = groupType.GetMethod("SetValueForVolume", Instance);
            void Set(string groupName, string snapshotName, float decibels)
            {
                var group = mixer.FindMatchingGroups(groupName).First(item => item.name == groupName);
                var snapshot = mixer.FindSnapshot(snapshotName);
                setVolume.Invoke(group, new object[] { mixer, snapshot, decibels });
                EditorUtility.SetDirty(snapshot);
            }
            Set("Body", "Hiding", 3f);
            Set("Body", "Storm", 1.5f);
            Set("Body", "Finale", 2f);
            Set("Thomas Crane", "Reading", -2f);
            Set("Thomas Crane", "Underwater-muffle", -6f);
            Set("The Drowned", "Storm", 2f);
            Set("The Drowned", "Finale", 3f);
            Set("The Drowned", "Underwater-muffle", -6f);
            foreach (var preset in AudioMixState.CampaignSnapshots)
            {
                Set("Body", preset.Name, preset.Body);
                Set("Thomas Crane", preset.Name, preset.Crane);
                Set("The Drowned", preset.Name, preset.Drowned);
            }
        }

        private static void BuildSpeakers(AudioMixer mixer)
        {
            var groups = mixer.FindMatchingGroups("");
            AudioMixerGroup FindGroup(string name) => groups.FirstOrDefault(g => g.name == name) ?? groups.FirstOrDefault(g => g.name == "Master");

            CreateOrUpdateSpeaker(SpeakerId.DanielHale, "Daniel Hale", FindGroup("Voice"), 0f, new Vector2(0.99f, 1.01f));
            CreateOrUpdateSpeaker(SpeakerId.Boatman, "The Boatman", FindGroup("Voice"), 1.0f, new Vector2(0.97f, 1.01f));
            CreateOrUpdateSpeaker(SpeakerId.Marta, "Marta", FindGroup("Radio"), 0.5f, new Vector2(1.0f, 1.0f));
            CreateOrUpdateSpeaker(SpeakerId.ThomasCrane, "Thomas Crane", FindGroup("Thomas Crane"), 1.5f, new Vector2(0.95f, 1.03f));
            CreateOrUpdateSpeaker(SpeakerId.TheDrowned, "The Drowned", FindGroup("The Drowned"), -1.0f, new Vector2(0.92f, 1.04f));

            AssetDatabase.SaveAssets();
        }

        private static void CreateOrUpdateSpeaker(SpeakerId id, string displayName, AudioMixerGroup group, float trimDb, Vector2 pitchRange)
        {
            string path = $"{SpeakersFolder}/Speaker_{id}.asset";
            var speaker = AssetDatabase.LoadAssetAtPath<VoiceSpeaker>(path);
            if (!speaker)
            {
                speaker = ScriptableObject.CreateInstance<VoiceSpeaker>();
                AssetDatabase.CreateAsset(speaker, path);
            }

            speaker.SpeakerId = id;
            speaker.DisplayName = displayName;
            speaker.OutputGroup = group;
            speaker.VolumeTrimDb = trimDb;
            speaker.PitchRandomRange = pitchRange;
            EditorUtility.SetDirty(speaker);
        }
    }
}
