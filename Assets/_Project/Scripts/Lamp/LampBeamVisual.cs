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
        [SerializeField, Min(.1f)] float haloRadius = 2.8f;

        [SerializeField, Range(0, 360)] float startingBearing = 115f;
        bool lit, burning;
        LampController lamp;
        float targetCharge, displayedCharge;
        Material haze;
        Mesh shaft;
        Renderer sweep, reverse;
        static readonly int Output = Shader.PropertyToID("_BeamIntensity");

        void OnEnable()
        {
            GameEvents.FuelChanged += Fuel;
            GameEvents.LampChargeChanged += ChargeChanged;
            GameEvents.LampStateChanged += StateChanged;
        }

        void OnDisable()
        {
            GameEvents.FuelChanged -= Fuel;
            GameEvents.LampChargeChanged -= ChargeChanged;
            GameEvents.LampStateChanged -= StateChanged;
            if (spotLight) spotLight.enabled = false;
            if (sweep) sweep.enabled = reverse.enabled = false;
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
            spotLight.transform.localRotation = Quaternion.Euler(depression, 0, 0);
            spotLight.range = throwDistance;
            spotLight.innerSpotAngle = halfAngle * 2;
            spotLight.spotAngle = halfAngle * 4;
            spotLight.shadows = LightShadows.None;

            // The authored cone is static batched. Keep both optical surfaces on the moving light.
            var optics = new GameObject("Rotating Fresnel shaft");
            optics.transform.SetParent(spotLight.transform, false);
            float w = throwDistance * Mathf.Tan(halfAngle * Mathf.Deg2Rad) + .65f;
            float h = haloRadius;
            shaft = new Mesh { name = "Beam and lens halo" };
            shaft.vertices = new Vector3[] {
                new(-.65f,0,0), new(.65f,0,0), new(-w,0,throwDistance), new(w,0,throwDistance),
                new(-h,-h,0), new(h,-h,0), new(-h,h,0), new(h,h,0) };
            shaft.SetUVs(0, new Vector3[] {
                new(-1,0,0), new(1,0,0), new(-1,1,0), new(1,1,0),
                new(-1,-1,1), new(1,-1,1), new(-1,1,1), new(1,1,1) });
            shaft.triangles = new[] { 0,2,1, 1,2,3, 4,6,5, 5,6,7 };
            shaft.bounds = new Bounds(Vector3.forward * throwDistance * .5f,
                new Vector3(2*w, 2*w, throwDistance + 2*h));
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

        void Update()
        {
            displayedCharge = Mathf.MoveTowards(displayedCharge, targetCharge, responseSpeed * Time.deltaTime);
            reverse.enabled = sweep.enabled = spotLight.enabled = displayedCharge > 0;
            if (!sweep.enabled) return;
            beamPivot.Rotate(Vector3.up, rotationDegreesPerSecond * Time.deltaTime, Space.World);
            spotLight.intensity = Mathf.Lerp(minimumIntensity, maximumIntensity, displayedCharge);
            haze.SetFloat(Output, Mathf.Sqrt(displayedCharge));
        }
    }
}
