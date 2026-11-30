using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    [CreateAssetMenu(menuName = "TheLightHouse/Audio/Source Profile")]
    public sealed class AudioSourceProfile : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] float spatialBlend = 1f;
        [SerializeField, Min(.01f)] float minimumDistance = 1f;
        [SerializeField, Min(1f)] float maximumDistance = 25f;
        [SerializeField, Range(0f, 360f)] float spread = 8f;

        static readonly Dictionary<string, AudioSourceProfile> Profiles = new();
        public static AudioSourceProfile Resolve(string id)
        {
            if (Profiles.TryGetValue(id, out var preset) && preset) return preset;
            preset = Resources.Load<AudioSourceProfile>("AudioProfiles/" + id);
            if (!preset)
            {
                preset = CreateInstance<AudioSourceProfile>();
                preset.name = id;
                preset.hideFlags = HideFlags.HideAndDontSave;
                preset.maximumDistance = id switch
                {
                    "Footstep" => 18f, "Crank" => 40f, "Slam" => 45f, "Shanty" => 30f,
                    _ => 25f
                };
                preset.spatialBlend = id == "Screen" ? 0f : 1f;
                if (id == "Footstep") preset.spread = 0f;
            }
            Profiles[id] = preset;
            return preset;
        }

        public void Apply(AudioSource source)
        {
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = minimumDistance;
            source.maxDistance = Mathf.Max(minimumDistance, maximumDistance);
            source.spread = spread;
            source.dopplerLevel = 0f;
        }
    }
}
