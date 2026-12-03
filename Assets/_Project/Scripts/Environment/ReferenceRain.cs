using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ReferenceRain : MonoBehaviour
    {
        [SerializeField, Min(1f)] float stormRate = 420f;
        [SerializeField, Min(.1f)] float emitterHeight = 5f;
        [SerializeField, Min(0f)] float forwardOffset = 2f;
        [SerializeField, Min(.005f)] float dropWidth = .028f;
        [SerializeField] Color dropTint = new(.65f, .76f, .86f, .62f);
        [SerializeField] Vector2 emitterArea = new(10f, 9f);
        [SerializeField, Min(.1f)] float roofCheckDistance = 42f;
        [SerializeField, Min(.01f)] float roofCheckInterval = .12f;
        [SerializeField] LayerMask shelterLayers = ~0;
        [SerializeField] Vector2 horizontalVelocity = new(-3.2f, 1.7f);
        [SerializeField, Min(1f)] float fallSpeed = 17f;
        [SerializeField, Range(0f, 1f)] float lowQualityDensity = .55f;
        [SerializeField, Range(0f, 1f)] float mediumQualityDensity = .8f;
        [SerializeField, Range(0f, 1f)] float reducedDensity = .30f;

        readonly RaycastHit[] roofHits = new RaycastHit[16];
        ParticleSystem particles;
        ParticleSystemRenderer rainRenderer;
        Transform view;
        Transform player;
        AccessibilityOptions accessibility;
        float intensity, wind, checkAt;
        bool covered;
        int mediumQuality, highQuality, ultraQuality;

        internal bool IsSheltered { get; private set; }
        internal float EmissionRate => particles ? particles.emission.rateOverTime.constant : 0f;

        void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            rainRenderer = GetComponent<ParticleSystemRenderer>();
            accessibility = FindAnyObjectByType<AccessibilityOptions>();
            var qualityNames = QualitySettings.names;
            mediumQuality = System.Array.IndexOf(qualityNames, "Mac");
            highQuality = System.Array.IndexOf(qualityNames, "PC");
            ultraQuality = System.Array.IndexOf(qualityNames, "Ultra");
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = .66f;
            main.maxParticles = 320;
            main.startSize = dropWidth;
            main.startColor = dropTint;
            var shape = particles.shape;
            shape.scale = new Vector3(emitterArea.x, .4f, emitterArea.y);
            var emission = particles.emission;
            emission.rateOverTime = 0f;
        }

        internal void SetWeather(float rain, float windStrength)
        {
            intensity = rain;
            wind = windStrength;
        }

        void LateUpdate()
        {
            var audio = SpatialAudio.Instance;
            var activeView = audio && audio.Listener ? audio.Listener : Camera.main ? Camera.main.transform : null;
            if (!activeView || activeView.gameObject.scene != gameObject.scene) return;
            if (view != activeView)
            {
                view = activeView;
                var controller = view.GetComponentInParent<FirstPersonController>();
                player = controller ? controller.transform : view.root;
                checkAt = 0f;
            }

            if (intensity > 0f && Time.time >= checkAt)
            {
                checkAt = Time.time + roofCheckInterval;
                covered = UnderRoof();
            }
            IsSheltered = covered || (audio && audio.Listener == view && audio.Rooms.Indoors);
            int quality = QualitySettings.GetQualityLevel();
            float density = (quality == highQuality || quality == ultraQuality) ? 1f : quality == mediumQuality ? mediumQualityDensity : lowQualityDensity;
            var options = GameSettingsManager.Instance ? GameSettingsManager.Instance.CurrentOptions : null;
            if (accessibility ? accessibility.Reduced : options?.reducedStorm == true) density *= reducedDensity;

            Vector3 horizontal = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
            transform.position = view.position + Vector3.up * emitterHeight + horizontal * forwardOffset;
            var emission = particles.emission;
            emission.rateOverTime = IsSheltered ? 0f : stormRate * intensity * density;
            if (rainRenderer) rainRenderer.enabled = !IsSheltered;
            if (IsSheltered)
            {
                if (particles.isPlaying) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                return;
            }
            if (emission.rateOverTime.constant <= 0f)
            {
                if (particles.isPlaying) particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }

            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = horizontalVelocity.x * wind;
            velocity.y = -fallSpeed;
            velocity.z = horizontalVelocity.y * wind;
            if (!particles.isPlaying) particles.Play();
        }

        bool UnderRoof()
        {
            int hits = Physics.RaycastNonAlloc(view.position, Vector3.up, roofHits, roofCheckDistance, shelterLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                Collider hit = roofHits[i].collider;
                if (hit && !hit.transform.IsChildOf(player)) return true;
            }
            return false;
        }
    }
}
