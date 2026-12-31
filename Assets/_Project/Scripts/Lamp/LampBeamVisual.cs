using UnityEngine;
using UnityEngine.Rendering;

namespace TheLightHouse
{
    public sealed class LampBeamVisual : MonoBehaviour
    {
        [SerializeField] Transform beamPivot;
        [SerializeField] Light spotLight;
        [SerializeField] Renderer coneRenderer;
        [SerializeField] SpriteRenderer glowSprite;
        [SerializeField, Min(0f)] float rotationDegreesPerSecond = 24f;
        [SerializeField, Min(0f)] float minimumIntensity = .2f;
        [SerializeField, Min(0f)] float maximumIntensity = 18f;
        [SerializeField, Min(.01f)] float responseSpeed = 4f;
        [SerializeField, Min(1f)] float throwDistance = 175f;
        [SerializeField, Range(0, 12)] float depression = 4f;
        [SerializeField, Min(0)] float lensRadius = 4.65f;
        [SerializeField, Min(0)] float lensHeight = 2.2f;
        [SerializeField, Range(1, 10)] float halfAngle = 4f;
        [SerializeField, Min(.1f)] float haloRadius = 3.4f;
        [SerializeField, Min(.1f)] float sourceHalfWidth = 1.15f;

        [SerializeField, Range(0, 360)] float startingBearing = 115f;
        bool lit, burning;
        LampController lamp;
        float targetCharge, displayedCharge;
        Material haze;
        Mesh shaft;
        Renderer sweep, reverse;
        Quaternion parkedRotation;
        float parkedIntensity;
        bool priming;
        static readonly int Output = Shader.PropertyToID("_BeamIntensity");

        void OnEnable()
        {
            GameEvents.FuelChanged += Fuel;
            GameEvents.LampChargeChanged += ChargeChanged;
            GameEvents.LampStateChanged += StateChanged;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= PrimeCookie;
            RestoreParkedLight();
            GameEvents.FuelChanged -= Fuel;
            GameEvents.LampChargeChanged -= ChargeChanged;
            GameEvents.LampStateChanged -= StateChanged;
            if (spotLight) spotLight.enabled = false;
            if (sweep) sweep.enabled = reverse.enabled = false;
        }

        void Start()
        {
            if (spotLight.cookie && LoadingScreenUI.Instance && LoadingScreenUI.Instance.FullyCovered)
                RenderPipelineManager.beginCameraRendering += PrimeCookie;
        }

        // URP first allocates the cookie atlas when the rotating beam enters the
        // frustum. Exercise that path once under the opaque chapter cover. Only
        // the existing, unlit spotlight participates, never the visible shafts.
        void PrimeCookie(ScriptableRenderContext context, Camera eye)
        {
            if (!LoadingScreenUI.Instance || !LoadingScreenUI.Instance.FullyCovered || lit || spotLight.enabled)
            {
                RenderPipelineManager.beginCameraRendering -= PrimeCookie;
                return;
            }
            if (eye.cameraType != CameraType.Game || eye != Camera.main) return;
            RenderPipelineManager.beginCameraRendering -= PrimeCookie;
            var direction = eye.transform.position + eye.transform.forward * 3f - spotLight.transform.position;
            if (direction.sqrMagnitude < .01f) return;
            parkedRotation = spotLight.transform.localRotation;
            parkedIntensity = spotLight.intensity;
            priming = true;
            spotLight.transform.forward = direction;
            spotLight.intensity = .001f;
            spotLight.enabled = true;
            RenderPipelineManager.endCameraRendering += FinishPrime;
        }

        void FinishPrime(ScriptableRenderContext context, Camera eye) => RestoreParkedLight();

        void RestoreParkedLight()
        {
            if (!priming) return;
            priming = false;
            RenderPipelineManager.endCameraRendering -= FinishPrime;
            if (!spotLight) return;
            spotLight.enabled = false;
            spotLight.intensity = parkedIntensity;
            spotLight.transform.localRotation = parkedRotation;
        }

        void Awake()
        {
            if (!beamPivot || !spotLight) { enabled = false; return; }
            if (glowSprite) glowSprite.enabled = false;
            if (coneRenderer) coneRenderer.enabled = false;
            beamPivot.position = Vector3.up * (LighthouseLayoutSettings.LanternDeckHeight + lensHeight);
            beamPivot.localRotation = Quaternion.Euler(0, startingBearing, 0);
            spotLight.enabled = false;
            spotLight.transform.localPosition = Vector3.forward * lensRadius;
            Tilt(depression);
            spotLight.range = throwDistance;
            spotLight.innerSpotAngle = halfAngle * 2;
            spotLight.spotAngle = halfAngle * 4;
            spotLight.shadows = LightShadows.None;

            // The authored cone is static batched. Keep both optical surfaces on the moving light.
            var optics = new GameObject("Rotating Fresnel shaft");
            optics.transform.SetParent(spotLight.transform, false);
            shaft = Shaft(throwDistance, halfAngle, sourceHalfWidth, haloRadius);
            optics.AddComponent<MeshFilter>().sharedMesh = shaft;
            sweep = optics.AddComponent<MeshRenderer>();
            sweep.shadowCastingMode = ShadowCastingMode.Off;
            sweep.enabled = false;
            haze = new Material(Resources.Load<Shader>("BeaconSweep"));
            sweep.sharedMaterial = haze;

            // A second Fresnel panel faces seaward as the first passes behind the tower.
            reverse = Instantiate(sweep, beamPivot, false);
            reverse.name = "Opposed Fresnel shaft";
            reverse.transform.localPosition = Vector3.back * lensRadius;
            reverse.transform.localRotation = Quaternion.Euler(depression, 180, 0);
        }

        /// <summary>The beam and the glow at the lens. The mesh belongs to the caller.</summary>
        internal static Mesh Shaft(float throwDistance, float halfAngle, float sourceHalfWidth, float haloRadius)
        {
            float w = throwDistance * Mathf.Tan(halfAngle * Mathf.Deg2Rad) * 1.5f + sourceHalfWidth;
            float h = haloRadius;
            var shaft = new Mesh { name = "Beam and lens halo" };
            shaft.vertices = new Vector3[] {
                new(-sourceHalfWidth,0,0), new(sourceHalfWidth,0,0), new(-w,0,throwDistance), new(w,0,throwDistance),
                new(-h,-h,0), new(h,-h,0), new(-h,h,0), new(h,h,0) };
            shaft.SetUVs(0, new Vector3[] {
                new(-1,0,0), new(1,0,0), new(-1,1,0), new(1,1,0),
                new(-1,-1,1), new(1,-1,1), new(-1,1,1), new(1,1,1) });
            shaft.triangles = new[] { 0,2,1, 1,2,3, 4,6,5, 5,6,7 };
            shaft.bounds = new Bounds(Vector3.forward * throwDistance * .5f,
                new Vector3(2*w, 2*w, throwDistance + 2*h));
            return shaft;
        }

        void OnDestroy()
        {
            if (sweep) Destroy(sweep.gameObject);
            if (reverse) Destroy(reverse.gameObject);
            if (shaft) Destroy(shaft);
            if (haze) Destroy(haze);
        }

        void ChargeChanged(float value)
        {
            if (lit && !burning) targetCharge = Mathf.Clamp01(value);
        }

        void Fuel(FuelChangedEvent value)
        {
            if (burning && value.Capacity > 0) targetCharge = Mathf.Clamp01(value.Current / value.Capacity);
        }

        void StateChanged(LampStateChangedEvent change)
        {
            lit = change.IsLit;
            if (!lamp) lamp = FindFirstObjectByType<LampController>();
            burning = lit && (lamp ? !lamp.ChargeMode : change.Current == LampState.FuelLit);
            targetCharge = lit ? Mathf.Clamp01(change.IntensityNormalized) : 0f;
        }

        /// <summary>Where the lens is being turned by hand. Left empty, it goes round.</summary>
        internal static Vector3? Aim { get; set; }
        internal static float AimSpeed { get; set; } = 60;
        internal static float AimError { get; private set; } = 180;
        float tilt;

        void Tilt(float degrees)
        {
            tilt = degrees;
            spotLight.transform.localRotation = Quaternion.Euler(tilt, 0, 0);
        }

        void Follow(Vector3 mark)
        {
            var way = mark - beamPivot.position;
            float bearing = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            float reach = Mathf.Max(.5f, new Vector2(way.x, way.z).magnitude - lensRadius);
            float down = Mathf.Clamp(Mathf.Atan2(-way.y, reach) * Mathf.Rad2Deg, -20, 75);
            float facing = Mathf.MoveTowardsAngle(beamPivot.eulerAngles.y, bearing, AimSpeed * Time.deltaTime);
            beamPivot.rotation = Quaternion.Euler(0, facing, 0);
            Tilt(Mathf.MoveTowards(tilt, down, AimSpeed * .7f * Time.deltaTime));
            AimError = Mathf.Max(Mathf.Abs(Mathf.DeltaAngle(facing, bearing)), Mathf.Abs(tilt - down));
        }

        void Update()
        {
            if (priming) RestoreParkedLight();
            displayedCharge = Mathf.MoveTowards(displayedCharge, targetCharge, responseSpeed * Time.deltaTime);
            reverse.enabled = sweep.enabled = spotLight.enabled = displayedCharge > 0;
            if (!sweep.enabled) return;
            if (Aim is { } mark) Follow(mark);
            else
            {
                AimError = 180;
                beamPivot.Rotate(Vector3.up, rotationDegreesPerSecond * Time.deltaTime, Space.World);
                if (tilt != depression) Tilt(Mathf.MoveTowards(tilt, depression, 20 * Time.deltaTime));
            }
            spotLight.intensity = Mathf.Lerp(minimumIntensity, maximumIntensity, displayedCharge);
            haze.SetFloat(Output, Mathf.Sqrt(displayedCharge));
        }
    }
}
