using System;
using UnityEngine;

namespace TheLightHouse
{
    [Serializable]
    public sealed class AudioCue
    {
        public string id, category, description, where, filename, directory, search, profile, bus, fallback;
        public float seconds;
        public bool loop, protectedClip;
        public string DeliveryPath => "Assets/_Project/Audio/" + directory + "/" + filename;
    }

    public readonly struct AudioCueEvent
    {
        public readonly string Id;
        public readonly Vector3 Position;
        public readonly float Gain, Pitch;
        public AudioCueEvent(string id, Vector3 position, float gain = 1f, float pitch = 1f)
        {
            Id = id;
            Position = position;
            Gain = gain;
            Pitch = pitch;
        }
    }

    [Serializable]
    public sealed class AudioCueCatalog
    {
        public AudioCue[] entries = Array.Empty<AudioCue>();
        public static AudioCueCatalog Load()
        {
            var asset = Resources.Load<TextAsset>("AudioCueCatalog");
            return asset ? JsonUtility.FromJson<AudioCueCatalog>(asset.text) : new AudioCueCatalog();
        }
    }
}
