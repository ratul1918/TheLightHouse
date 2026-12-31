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
        TidalFooting tide;
        string previousClip;
        FirstPersonController body;
        bool moving;
        float lastStep;
        // Precompute the two catalog keys only when the surface or gait changes.
        string lastBank,lastMode,left,right;
        [SerializeField,Min(.05f)] float settleDelay = .17f;

        public void Initialize()
        {
            body = GetComponent<FirstPersonController>();
            emitter = GetComponent<NoiseEmitter>();
            surface = GetComponent<FootstepSurface>();
            tide = GetComponent<TidalFooting>();
        }

        public void Step(bool crouching, bool sprinting, PlayerMovementSettings settings)
        {
            string mode = crouching ? "crouch" : sprinting ? "sprint" : "walk";
            Emit(mode, crouching ? settings.crouchLoudness : sprinting ? settings.sprintLoudness : settings.walkLoudness);
            if (sprinting && moving) GameEvents.RaiseAudioCue(new("movement.cloth", transform.position, clothGain));
        }

        public void Takeoff(PlayerMovementSettings settings) => Emit("takeoff", settings.jumpLoudness);
        public void Land(float fallSpeed, PlayerMovementSettings settings)
        {
            if (fallSpeed < settings.minimumLandingSpeed) return;
            Emit("land", Mathf.Min(settings.maximumLandingLoudness,
                settings.landingLoudness * fallSpeed / settings.referenceLandingSpeed));
        }

        // What Daniel hears of his own boots. A quiet step is lifted more than a loud one. What the monsters hear is the radius.
        public float GainForRadius(float radius) => Mathf.Pow(Mathf.Clamp01(radius / referenceRadius), .7f);

        void Emit(string mode, float baseRadius)
        {
            if (!emitter || !surface) Initialize();
            float multiplier = surface.Multiplier * Random.Range(gainVariation.x, gainVariation.y);
            float radius = Mathf.Max(0f, baseRadius * multiplier);
            if (tide && tide.Load > 0) tide.Emit(emitter,radius);
            else emitter.Emit(radius);

            bool stride = mode is "walk" or "sprint" or "crouch";
            moving = stride && CanSound();
            lastStep = Time.time;

            var audio = SpatialAudio.Instance;
            string contact = surface.AudioSurface;
            if (audio && audio.Rooms)
            {
                string room = audio.Rooms.Room;
                contact = contact switch
                {
                    "wood" when room is "dock" or "shoreline" => "plank",
                    "stone" when room is "generator-room" or "cellar" or "cellar-stair" => "concrete",
                    "stone" when audio.Grove > .16f => audio.Wet ? "mud" : "grass",
                    "stone" when room == "cliff-path" => "gravel",
                    "stone" when !audio.Rooms.Indoors && audio.Wet => "wetstone",
                    _ => contact
                };
            }
            if(contact!=lastBank || mode!=lastMode)
            {
                lastBank=contact;lastMode=mode;
                left=$"footstep.{contact}.{mode}.01";
                right=$"footstep.{contact}.{mode}.02";
            }
            string first=left,second=right;
            string id = Random.value < .5f ? first : second;
            if (string.Equals(previousClip, id, StringComparison.Ordinal)) id = id == first ? second : first;
            if (audio && !audio.HasClip(id) && audio.HasClip(id == first ? second : first))
                id = id == first ? second : first;
            previousClip = id;
            var settings = GameSettingsManager.Instance;
            float gain = GainForRadius(radius) * (settings ? settings.CurrentOptions.footstepsVolume : 1f);
            float pitch = Random.Range(pitchRange.x, pitchRange.y);
            if (stride && !moving) return;
            if (tide && tide.Load > 0 && body)
            {
                tide.Splash(body.Speed,mode=="land");
                pitch *= Mathf.Lerp(1.04f,.79f,tide.Load) + Mathf.Min(.12f,body.Speed*.025f);
            }
            GameEvents.RaiseAudioCue(new(id, transform.position, gain, pitch));
        }

        bool CanSound() => !body || (!body.Escape || !body.Escape.Active) && body.Grounded && body.MovementEnabled && body.Speed > body.Settings.movementThreshold &&
            (!CinematicView.Current || !CinematicView.Current.Busy);

        void LateUpdate()
        {
            if (!moving || !body || CanSound()) return;
            moving = false;
            if (!body.Grounded || !body.MovementEnabled || Time.timeScale <= 0 ||
                Time.time-lastStep < settleDelay || CinematicView.Current && CinematicView.Current.Busy) return;
            GameEvents.RaiseAudioCue(new("movement.cloth",transform.position,clothGain*.7f));
        }
    }
}
