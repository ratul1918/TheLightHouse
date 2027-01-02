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

        [SerializeField, Range(0,40)] float impactsPerSecond = 28f;
        [SerializeField, Range(1,10)] float impactRange = 6f;
        float nextImpact;
        int scatterIndex;
        ParticleSystem splash;
        internal Vector2 Direction => horizontalVelocity.normalized;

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

        [SerializeField, Range(0, .6f)] float gustSpread = .28f;
        [SerializeField, Range(0, .5f)] float sizeVariation = .38f;

        void Awake()
        {
            particles = GetComponent<ParticleSystem>();
            rainRenderer = GetComponent<ParticleSystemRenderer>();
            accessibility = FindAnyObjectByType<AccessibilityOptions>();
            var qualityNames = QualitySettings.names;
            mediumQuality = System.Array.IndexOf(qualityNames, "Mac");
            highQuality = System.Array.IndexOf(qualityNames, "PC");
            ultraQuality = System.Array.IndexOf(qualityNames, "Ultra");
            Soften(rainRenderer);
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.playOnAwake = false;
            main.prewarm = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.52f,.73f);
            if (rainRenderer) rainRenderer.velocityScale = .013f;
            main.maxParticles = 320;
            main.startSize = new ParticleSystem.MinMaxCurve(dropWidth*(1-sizeVariation), dropWidth*(1+sizeVariation*.5f));
            var fine = dropTint;
            fine.a *= .42f;
            main.startColor = new ParticleSystem.MinMaxGradient(fine, dropTint);
            var fade = particles.colorOverLifetime;
            var tint = new Gradient();
            tint.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.19f),new GradientAlphaKey(.82f,.72f),new GradientAlphaKey(0,1)});
            fade.enabled = true;
            fade.color = tint;
            var shape = particles.shape;
            shape.scale = new Vector3(emitterArea.x, .4f, emitterArea.y);
            var emission = particles.emission;
            emission.rateOverTime = 0f;
        }

        /// <summary>Drops close to the eye used to stand there as flat grey bars. This water fades before it gets that near.</summary>
        internal static void Soften(ParticleSystemRenderer rain)
        {
            var shader = Resources.Load<Shader>("HarrowRain");
            if (!rain || !shader || !rain.sharedMaterial) return;
            var water = new Material(shader) { name = "Harrow rain", renderQueue = rain.sharedMaterial.renderQueue };
            if (rain.sharedMaterial.HasProperty("_BaseColor"))
            {
                // The soft edges take about half of the light away again.
                var color = rain.sharedMaterial.GetColor("_BaseColor");
                color.a = Mathf.Min(1, color.a * 1.9f);
                water.SetColor("_BaseColor", color);
            }
            rain.sharedMaterial = water;
        }

        void OnDestroy()
        {
            if (rainRenderer && rainRenderer.sharedMaterial && rainRenderer.sharedMaterial.name == "Harrow rain") Destroy(rainRenderer.sharedMaterial);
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

            if (intensity > 0f && (Time.time >= checkAt || (!covered && Time.frameCount%3==0)))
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
                if (splash && splash.particleCount>0) splash.Clear();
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
            float gust = wind;
            float scatter = gustSpread * Mathf.Abs(wind);
            float x = horizontalVelocity.x * gust;
            float z = horizontalVelocity.y * gust;
            velocity.x = new ParticleSystem.MinMaxCurve(x-scatter,x+scatter);
            velocity.y = new ParticleSystem.MinMaxCurve(-fallSpeed*1.14f,-fallSpeed*.84f);
            velocity.z = new ParticleSystem.MinMaxCurve(z-scatter,z+scatter);
            if (!particles.isPlaying) particles.Play(false);
            if (Time.deltaTime>0 && impactsPerSecond>0 && Time.time>=nextImpact)
            {
                nextImpact = Time.time + 1f/Mathf.Max(1,impactsPerSecond*intensity*density);
                Impact(horizontal);
            }
        }

        void Impact(Vector3 forward)
        {
            // A bounded sampling sequence never consumes the campaign random stream.
            int i = ++scatterIndex;
            float depth = Mathf.Repeat(i*.618034f,1);
            float spread = Mathf.Repeat(i*.414214f,1)*2-1;
            Vector3 point = view.position + (forward + Vector3.Cross(Vector3.up,forward)*spread) *
                Mathf.Lerp(.8f,impactRange,depth);
            if (!Physics.Raycast(point,Vector3.down,out var hit,4f,shelterLayers,QueryTriggerInteraction.Ignore) ||
                hit.normal.y<.67f || hit.collider.transform.IsChildOf(player) ||
                Physics.Raycast(hit.point+Vector3.up*.06f,Vector3.up,roofCheckDistance,shelterLayers,QueryTriggerInteraction.Ignore))
                return;
            if (!splash)
            {
                var node = new GameObject("Rain scatter");
                node.transform.SetParent(transform,false);
                splash = node.AddComponent<ParticleSystem>();
                splash.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = splash.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 24;
                main.gravityModifier = 1;
                main.playOnAwake = false;
                var emission = splash.emission;
                emission.enabled = false;
                var shape = splash.shape;
                shape.enabled = false;
                var renderer = node.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = rainRenderer.sharedMaterial;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .026f;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (!splash.isPlaying) splash.Play(false);
            Vector3 side = new Vector3(spread,0,depth-.5f).normalized;
            for (int j=-1; j<=1; j+=2)
            {
                float speed = .47f + .32f*depth;
                splash.Emit(new ParticleSystem.EmitParams {
                    position = hit.point+hit.normal*.012f,
                    velocity = hit.normal*speed+side*(j*.43f),
                    startLifetime = speed*.19f, startSize = dropWidth*(.51f+.26f*depth), startColor = dropTint
                },1);
            }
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
