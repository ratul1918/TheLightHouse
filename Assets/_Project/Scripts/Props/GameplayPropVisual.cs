using UnityEngine;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class GameplayPropVisual : MonoBehaviour
    {
        [SerializeField] Transform tuningKnob, volumeKnob, powerSwitch, bandSelector, frequencyNeedle;
        [SerializeField] Transform cap, fuseDoor, crankShaft, gaugeNeedle, lensAssembly, valveWheel;
        [SerializeField] Transform[] fuses = System.Array.Empty<Transform>(), switches = System.Array.Empty<Transform>();
        [SerializeField] Renderer lensGlass, warningIndicator;
        [SerializeField] float needleTravel = .17f;
        [SerializeField] Vector3 crankAxis = new(-.65f, 0, .76f);
        [SerializeField] float lensDegreesPerSecond = 24f;
        [SerializeField] Color healthyEmission = new(1.1f, .67f, .24f);
        Quaternion tuningRest, volumeRest, powerRest, bandRest, capRest, doorRest, crankRest, gaugeRest, valveRest, lensRest;
        float lensAngle;
        Quaternion[] switchRest;
        Vector3 needleRest;
        Vector3[] fuseRest;
        MaterialPropertyBlock properties;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        internal Vector3 CrankFacing(Transform grip)
        {
            Vector3 axis = transform.TransformDirection(crankAxis.normalized);
            return crankShaft && grip && Vector3.Dot(grip.position - crankShaft.position, axis) < 0f ? -axis : axis;
        }

        void Awake()
        {
            tuningRest = Rotation(tuningKnob);
            volumeRest = Rotation(volumeKnob);
            powerRest = Rotation(powerSwitch);
            bandRest = Rotation(bandSelector);
            capRest = Rotation(cap);
            doorRest = Rotation(fuseDoor);
            crankRest = Rotation(crankShaft);
            gaugeRest = Rotation(gaugeNeedle);
            valveRest = Rotation(valveWheel);
            lensRest = Rotation(lensAssembly);
            if (frequencyNeedle) needleRest = frequencyNeedle.localPosition;
            switchRest = System.Array.ConvertAll(switches, Rotation);
            fuseRest = System.Array.ConvertAll(fuses, fuse => fuse ? fuse.localPosition : Vector3.zero);
        }

        static Quaternion Rotation(Transform part) => part ? part.localRotation : Quaternion.identity;

        void Rotate(Transform part, Quaternion rest, Vector3 axis, float degrees)
        {
            if (!part) return;
            var parentAxis = part.parent.InverseTransformDirection(transform.TransformDirection(axis));
            part.localRotation = Quaternion.AngleAxis(degrees, parentAxis) * rest;
        }

        void Move(Transform part, Vector3 rest, Vector3 offset)
        {
            // Imported FBX intermediate nodes retain their unit and axis conversions.
            part.localPosition = rest + part.parent.InverseTransformVector(transform.TransformVector(offset));
        }

        public void SetFrequency(float value)
        {
            value = Mathf.Clamp01(value);
            Rotate(tuningKnob, tuningRest, Vector3.forward, Mathf.Lerp(-135f, 135f, value));
            if (frequencyNeedle)
                Move(frequencyNeedle, needleRest, new Vector3(-1f, 0f, -.16f) * (needleTravel * (value - .5f)));
        }

        public void SetVolume(float value) => Rotate(volumeKnob, volumeRest, Vector3.forward,
            Mathf.Lerp(-120f, 120f, Mathf.Clamp01(value)));
        public void SetRadioPower(bool on) => Rotate(powerSwitch, powerRest, Vector3.forward, on ? 28f : 0);
        public void SetRadioBand(bool alternate) => Rotate(bandSelector, bandRest, Vector3.forward, alternate ? 50f : 0);
        public void SetCap(float opening) => Rotate(cap, capRest, new Vector3(.35f, .94f, 0), 100f * Mathf.Clamp01(opening));
        public void SetDoor(float opening) => Rotate(fuseDoor, doorRest, Vector3.up, -100f * (1f - Mathf.Clamp01(opening)));
        public void SetFuse(int index, float extraction)
        {
            if (index < 0 || index >= fuses.Length || !fuses[index]) return;
            Move(fuses[index], fuseRest[index], Vector3.forward * (.09f * Mathf.Clamp01(extraction)));
        }

        public void SetSwitch(int index, bool on)
        {
            if (index >= 0 && index < switches.Length)
                Rotate(switches[index], switchRest[index], Vector3.right, on ? 28f : 0);
        }

        public void SetWarning(bool on) => SetEmission(warningIndicator, on ? Color.red : Color.black);

        public void SetCrank(float degrees, float charge)
        {
            Rotate(crankShaft, crankRest, crankAxis, degrees);
            Rotate(gaugeNeedle, gaugeRest, Vector3.forward, Mathf.Lerp(-120f, 120f, Mathf.Clamp01(charge)));
        }

        public void SetValve(float turns) => Rotate(valveWheel, valveRest, Vector3.forward, turns * 360f);

        public void SetBeacon(float visiblePower, float elapsedSeconds)
        {
            if (lensAssembly && visiblePower > 0)
            {
                lensAngle = Mathf.Repeat(lensAngle + lensDegreesPerSecond * elapsedSeconds, 360f);
                Rotate(lensAssembly, lensRest, Vector3.up, lensAngle);
            }
            SetEmission(lensGlass, healthyEmission * Mathf.Clamp01(visiblePower));
        }

        void SetEmission(Renderer target, Color color)
        {
            if (!target) return;
            properties ??= new MaterialPropertyBlock();
            target.GetPropertyBlock(properties);
            properties.SetColor(Emission, color);
            target.SetPropertyBlock(properties);
        }

        public Transform Anchor(string anchorName)
        {
            foreach (var child in GetComponentsInChildren<Transform>(true))
                if (child.name == anchorName) return child;
            return null;
        }
    }
}
