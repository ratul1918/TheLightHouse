using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLightHouse
{
    /// <summary>
    /// One small cold light that models whichever threat is nearest the lens. Without it
    /// Crane reads as a flat black shape at arm's length. It uses its own rendering layer,
    /// so it never brightens the room, and no gameplay system reads it.
    /// </summary>
    public sealed class ThreatLight : MonoBehaviour
    {
        const uint Layer = 1u << 6;
        [SerializeField] Color moon = new(.60f, .72f, .92f);
        [SerializeField, Min(0)] float intensity = 1.5f;
        // Crane's soaked black coat returns far less light than the pale Drowned.
        [SerializeField, Min(0)] float craneIntensity = 6;
        [SerializeField, Min(1)] float reach = 11, full = 6;
        [SerializeField] Vector3 offset = new(1.25f, 2.05f, .75f);
        [SerializeField, Range(.05f, 1)] float nightAmbient = .26f;

        readonly List<Transform> threats = new();
        Light key;
        Transform subject;
        readonly HashSet<Transform> cranes = new();
        float nextLook, level;

        void Start()
        {
            foreach (var crane in FindObjectsByType<StalkerAI>(FindObjectsInactive.Include)) Add(crane);
            foreach (var figure in FindObjectsByType<DrownedFigure>(FindObjectsInactive.Include)) Add(figure);
            if (threats.Count == 0) { enabled = false; return; }
            var lamp = new GameObject("Threat Key Light");
            lamp.transform.SetParent(transform, false);
            key = lamp.AddComponent<Light>();
            key.type = LightType.Point;
            key.shadows = LightShadows.None;
            key.range = 4.5f;
            key.color = moon;
            key.enabled = false;
            key.GetUniversalAdditionalLightData().renderingLayers = Layer;
        }

        void Add(Component threat)
        {
            if (threat.gameObject.scene != gameObject.scene) return;
            threats.Add(threat.transform);
            if (threat is StalkerAI) cranes.Add(threat.transform);
            foreach (var renderer in threat.GetComponentsInChildren<Renderer>(true))
                if (renderer is SkinnedMeshRenderer or MeshRenderer) renderer.renderingLayerMask |= Layer;
        }

        void LateUpdate()
        {
            var lens = Camera.main ? Camera.main.transform : null;
            if (!lens) { key.enabled = false; return; }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + .2f;
                var nearest = Nearest(lens);
                // Fade out before moving to another figure, so the light never jumps.
                if (nearest != subject && level <= .01f) subject = nearest;
                wanted = nearest && nearest == subject;
            }
            float target = 0;
            if (wanted && subject && subject.gameObject.activeInHierarchy)
            {
                float night = 1 - Mathf.InverseLerp(nightAmbient, nightAmbient * 1.6f, RenderSettings.ambientEquatorColor.maxColorComponent);
                target = night * Mathf.InverseLerp(reach, full, Vector3.Distance(lens.position, subject.position));
            }
            level = Mathf.MoveTowards(level, target, Time.deltaTime * 3.5f);
            key.enabled = level > .01f && subject;
            if (!key.enabled) return;
            key.intensity = (cranes.Contains(subject) ? craneIntensity : intensity) * level;
            var toLens = lens.position - subject.position;
            toLens.y = 0;
            toLens = toLens.sqrMagnitude > .01f ? toLens.normalized : -lens.forward;
            key.transform.position = subject.position + Vector3.Cross(Vector3.up, toLens) * offset.x +
                Vector3.up * offset.y + toLens * offset.z;
        }
        bool wanted;

        Transform Nearest(Transform lens)
        {
            Transform best = null;
            float closest = reach * reach;
            foreach (var threat in threats)
            {
                if (!threat || !threat.gameObject.activeInHierarchy) continue;
                var delta = threat.position + Vector3.up - lens.position;
                float distance = delta.sqrMagnitude;
                // A figure already lit keeps the light until another is clearly nearer.
                if (threat == subject) distance *= .7f;
                if (distance >= closest || Vector3.Dot(delta, lens.forward) < -.5f) continue;
                closest = distance;
                best = threat;
            }
            return best;
        }
    }
}
