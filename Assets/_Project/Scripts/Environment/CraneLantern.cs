using UnityEngine;

namespace TheLightHouse
{
    /// <summary>
    /// Acts IV and V. Crane wears the keeper's lamp at his hip. The dead carry no light, so the one warm flame in the
    /// dark is always him, and it is seen round a corner before he is. It goes out at dawn.
    /// </summary>
    public sealed class CraneLantern : MonoBehaviour
    {
        [SerializeField, Min(0)] float strength = 4.6f;
        [SerializeField, Min(.1f)] float reach = 5.2f;
        [SerializeField] Color flame = new(1, .56f, .24f);
        [SerializeField] Vector3 hang = new(-.27f, -.10f, .07f);
        [SerializeField, Range(0, 40)] float swing = 15;
        CraneAnimation crane;
        GameObject worn;
        Animator rig;
        Transform hips;
        Light glow;
        Vector2 sway, speed;
        Vector3 last, lastStep;
        Material fire;
        float burn = 1;
        bool dawn;

        internal Transform Pin { get; private set; }

        internal void Wear(CraneAnimation owner)
        {
            crane = owner;
            Pin = new GameObject("Lamp at his hip").transform;
            Pin.SetParent(transform, false);
            glow = new GameObject("Lamp flame").AddComponent<Light>();
            glow.transform.SetParent(Pin, false);
            glow.transform.localPosition = new(0, -.15f, 0);
            glow.type = LightType.Point;
            glow.color = flame;
            glow.range = reach;
            glow.shadows = LightShadows.None;
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (!unlit) return;
            // The flame itself, so he can be told from the dead across the whole yard.
            var wick = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(wick.GetComponent<Collider>());
            wick.name = "Wick";
            wick.transform.SetParent(Pin, false);
            wick.transform.localPosition = new(0, -.16f, 0);
            wick.transform.localScale = new(.040f, .062f, .040f);
            fire = new Material(unlit);
            wick.GetComponent<MeshRenderer>().sharedMaterial = fire;
            wick.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnEnable() => GameEvents.DawnReached += Out;
        void OnDisable() => GameEvents.DawnReached -= Out;
        void OnDestroy() { if (fire) Destroy(fire); }
        void Out(DawnReachedEvent _) => dawn = true;

        void LateUpdate()
        {
            if (!Pin) return;
            var body = crane && crane.isActiveAndEnabled && !crane.Remembering ? crane.PresentedVisual ? crane.PresentedVisual : crane.HumanVisual : null;
            bool shown = body && body.activeInHierarchy && !(dawn && burn <= 0);
            if (Pin.gameObject.activeSelf != shown) Pin.gameObject.SetActive(shown);
            if (!shown) return;
            if (worn != body)
            {
                worn = body;
                rig = body.GetComponentInChildren<Animator>();
                hips = rig && rig.isHuman ? rig.GetBoneTransform(HumanBodyBones.Hips) : null;
                last = crane.transform.position;
            }
            if (!hips) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0) return;
            var step = (hips.position - last) / dt;
            last = hips.position;
            if (step.sqrMagnitude > 200) step = lastStep = Vector3.zero;
            var push = crane.transform.InverseTransformDirection(step - lastStep);
            lastStep = step;
            // A small weight on a ring, pushed by his hips and pulled back down.
            speed += (new Vector2(push.z, push.x) * 46 - sway * 62 - speed * 5) * dt;
            speed = Vector2.ClampMagnitude(speed, 120);
            sway = Vector2.ClampMagnitude(sway + speed * dt, swing);
            Pin.SetPositionAndRotation(hips.position + crane.transform.TransformDirection(hang), crane.transform.rotation * Quaternion.Euler(sway.x, 0, -sway.y));
            if (dawn) burn = Mathf.MoveTowards(burn, 0, dt / 3);
            bool steady = GameSettingsManager.Instance?.CurrentOptions.reducedFlashing == true;
            if (fire) fire.SetColor("_BaseColor", flame * (5 * burn));
            glow.intensity = strength * burn * (steady ? 1 : .92f + .08f * Mathf.PerlinNoise(Time.time * 5.3f, 3));
        }
    }
}
