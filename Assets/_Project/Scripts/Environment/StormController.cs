using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class StormController : MonoBehaviour
    {
        [SerializeField] StormSettings settings;
        [SerializeField] ParticleSystem rain;
        [SerializeField] WindZone wind;
        [SerializeField] Light skyLight;
        [SerializeField] AccessibilityOptions accessibility;
        [SerializeField] AudioClip thunder;
        [SerializeField] Vector2 flashDistance = new(180f, 850f);
        [SerializeField, Min(1f)] float speedOfSound = 343f;
        [SerializeField, Range(0f, .5f)] float maximumRemoteVariation = .12f;
        [SerializeField, Min(.01f)] float remoteBlendSpeed = 1.5f;
        [SerializeField, Range(.01f, 1f)] float minimumFrequency = .08f;
        [Tooltip("With reduced storm on, which is the default, the sky swells and fades over this long instead of flashing.")]
        [SerializeField, Min(.5f)] float calmGlowSeconds = 1.3f;

        AudioSource source;
        bool managed, localStorm, remoteAllowed, pendingMask;
        float flashRemaining, flashLength, thunderRemaining, nextFlash;
        bool calm;
        float localStarted, remoteTarget = 1f;
        float baseLight;
        public float RemoteGain { get; private set; } = 1f;
        public bool IsActive => localStorm || remoteAllowed;
        public bool IsFlashing => flashRemaining > 0f;
        public float Intensity { get; private set; }
        internal float FlashIntensity
        {
            get
            {
                if (!settings || !IsFlashing) return 0f;
                float tail = Mathf.Clamp01(flashRemaining / Mathf.Max(.01f, flashLength));
                if (calm)
                {
                    float swell = Mathf.Sin(tail * Mathf.PI);
                    return Mathf.Min(settings.safeFlashIntensity, settings.flashIntensity) * swell * swell * Intensity;
                }
                // One discharge, with a longer, dim sky afterglow. Keep the masking window intact.
                return settings.flashIntensity * tail * (.42f + .58f*tail*tail) * Intensity;
            }
        }

        public void ApplyServerIntensity(float value)
        {
            if (IsActive) remoteTarget = 1f + (Mathf.Clamp01(value) * 2f - 1f) * maximumRemoteVariation;
        }

        public void ClearServerIntensity() => remoteTarget = 1f;

        internal void BindAtmosphere()
        {
            managed = true;
            localStorm = false;
            if (rain) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            enabled = true;
        }

        void Awake()
        {
            baseLight = skyLight ? skyLight.intensity : 0f;
            if (rain)
            {
                var main = rain.main;
                main.playOnAwake = false;
                rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            SpatialAudio.Route(source, "Ambience", "Screen");
        }

        void OnEnable()
        {
            GameEvents.GameStateChanged += StateChanged;
            GameEvents.StoryBeatTriggered += Beat;
        }

        void OnDisable()
        {
            GameEvents.GameStateChanged -= StateChanged;
            GameEvents.StoryBeatTriggered -= Beat;
            flashRemaining = thunderRemaining = nextFlash = 0f;
            if (!managed && skyLight) skyLight.intensity = baseLight;
        }

        void StateChanged(GameStateChangedEvent change)
        {
            if (managed || change.Current != GameState.Storm || localStorm) return;
            localStorm = true;
            localStarted = Time.time;
            if (rain) rain.Play();
        }

        void Beat(StoryBeatTriggeredEvent beat)
        {
            if (managed || beat.Id != "A3-B09") return;
            localStorm = false;
            if (rain) rain.Stop();
            if (wind) wind.windMain = 0f;
        }

        void Update()
        {
            if (managed || !settings) return;
            float intensity = localStorm ? Mathf.Clamp01((Time.time - localStarted) / Mathf.Max(.01f, settings.rampDuration)) : 0f;
            Present(intensity, localStorm, Time.deltaTime);
            if (rain && localStorm)
            {
                var emission = rain.emission;
                emission.rateOverTime = settings.rainRate * intensity * (accessibility && accessibility.Reduced ? settings.rainReduction : 1f);
            }
            if (wind && localStorm) wind.windMain = settings.windStrength * intensity;
            if (skyLight) skyLight.intensity = baseLight + FlashIntensity;
            if (localStorm) GameEvents.RaiseStormAudioChanged(transform, intensity, intensity, intensity, 0f);
        }

        internal void Present(float intensity, bool allowMasking, float dt)
        {
            if (!settings) return;
            Intensity = intensity;
            remoteAllowed = allowMasking;
            if (!remoteAllowed) ClearServerIntensity();
            RemoteGain = Mathf.MoveTowards(RemoteGain, remoteTarget, dt * remoteBlendSpeed);
            flashRemaining = Mathf.Max(0f, flashRemaining - dt);

            if (thunderRemaining > 0f)
            {
                thunderRemaining -= dt;
                if (thunderRemaining <= 0f) PlayThunder(allowMasking && pendingMask);
            }

            if (intensity < minimumFrequency)
            {
                nextFlash = 0f;
                return;
            }

            if (nextFlash <= 0f)
                nextFlash = Random.Range(settings.lightningInterval.x, settings.lightningInterval.y);
            nextFlash -= dt * intensity;
            if (nextFlash > 0f) return;
            calm = accessibility ? accessibility.Reduced :
                GameSettingsManager.Instance && GameSettingsManager.Instance.CurrentOptions.reducedStorm;
            flashRemaining = flashLength = calm ? calmGlowSeconds : settings.flashDuration;
            thunderRemaining = Random.Range(flashDistance.x, flashDistance.y) / speedOfSound;
            pendingMask = allowMasking;
            GameEvents.RaiseLightningAudio(thunderRemaining);
        }

        void PlayThunder(bool mask)
        {
            var audio = SpatialAudio.Instance;
            if (thunder && source && (!audio || !audio.HasClip(audio.Rooms.Indoors ? "ambience.thunder.in" : "ambience.thunder.out")))
                source.PlayOneShot(thunder);
            if (!mask) return;
            GameEvents.RequestDialogue(new("", "(thunder)") { duration = 1f });
            GameEvents.RaiseThunder();
        }
    }
}
