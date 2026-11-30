using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TheLightHouse
{
    [RequireComponent(typeof(NoiseEmitter), typeof(FootstepSurface))]
    public sealed class FootstepSystem : MonoBehaviour
    {
        [SerializeField, Min(1f)] float referenceRadius = 40f;
        [SerializeField] Vector2 pitchRange = new(.91f, 1.09f);
        [SerializeField] Vector2 gainVariation = new(.94f, 1.06f);
        [SerializeField, Range(0f, 1f)] float clothGain = .12f;
        NoiseEmitter emitter;
        FootstepSurface surface;
        string previousClip;

        public void Initialize()
        {
            emitter = GetComponent<NoiseEmitter>();
            surface = GetComponent<FootstepSurface>();
        }

        public void Step(bool crouching, bool sprinting, PlayerMovementSettings settings)
        {
            string mode = crouching ? "crouch" : sprinting ? "sprint" : "walk";
            Emit(mode, crouching ? settings.crouchLoudness : sprinting ? settings.sprintLoudness : settings.walkLoudness);
            if (sprinting) GameEvents.RaiseAudioCue(new("movement.cloth", transform.position, clothGain));
        }

        public void Takeoff(PlayerMovementSettings settings) => Emit("takeoff", settings.jumpLoudness);
        public void Land(float fallSpeed, PlayerMovementSettings settings)
        {
            if (fallSpeed < settings.minimumLandingSpeed) return;
            Emit("land", Mathf.Min(settings.maximumLandingLoudness,
                settings.landingLoudness * fallSpeed / settings.referenceLandingSpeed));
        }

        public float GainForRadius(float radius) => Mathf.Clamp01(radius / referenceRadius);

        void Emit(string mode, float baseRadius)
        {
            if (!emitter || !surface) Initialize();
            float multiplier = surface.Multiplier * Random.Range(gainVariation.x, gainVariation.y);
            float radius = Mathf.Max(0f, baseRadius * multiplier);
            emitter.Emit(radius);

            string bank = $"footstep.{surface.AudioSurface}.{mode}.";
            string first = bank + "01", second = bank + "02";
            string id = Random.value < .5f ? first : second;
            if (string.Equals(previousClip, id, StringComparison.Ordinal)) id = id == first ? second : first;
            var audio = SpatialAudio.Instance;
            if (audio && !audio.HasClip(id) && audio.HasClip(id == first ? second : first))
                id = id == first ? second : first;
            previousClip = id;
            var settings = GameSettingsManager.Instance;
            float gain = GainForRadius(radius) * (settings ? settings.CurrentOptions.footstepsVolume : 1f);
            GameEvents.RaiseAudioCue(new(id, transform.position, gain, Random.Range(pitchRange.x, pitchRange.y)));
        }
    }
}
