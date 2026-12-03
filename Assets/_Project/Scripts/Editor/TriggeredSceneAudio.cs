using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace TheLightHouse.Editor
{
    internal static class TriggeredSceneAudio
    {
        private static readonly Type[] CampaignOwners =
        {
            typeof(StalkerAI), typeof(UiAudio), typeof(SubtitleUI), typeof(Radio), typeof(RadioSignalTracker),
            typeof(CellarHum), typeof(DoorKnocker), typeof(SingingLure), typeof(StormController), typeof(Generator),
            typeof(GuiltFlashback)
        };

        internal static T Add<T>(GameObject target) where T : Component
        {
            var owner = target.AddComponent<T>();
            var source = target.GetComponent<AudioSource>();
            if (HasEmptyStartup(source))
                source.playOnAwake = false;
            return owner;
        }

        internal static bool HasUnexpectedCampaignStartup(AudioSource source) =>
            HasEmptyStartup(source) && CampaignOwners.Any(owner => source.GetComponent(owner));

        private static bool HasEmptyStartup(AudioSource source) =>
            source && source.playOnAwake && !source.clip && !source.loop &&
            !source.GetComponents<MonoBehaviour>().Any(behaviour => behaviour &&
                behaviour.GetType().GetMethod("OnAudioFilterRead",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null);
    }
}
