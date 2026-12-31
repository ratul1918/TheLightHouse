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

        [Header("Lamplight behind Crane")]
        [SerializeField] Color ember = new(1f, .66f, .34f);
        [SerializeField, Min(0)] float outline = 9;
        [SerializeField, Min(1)] float outlineReach = 20, outlineFull = 13;
        [SerializeField] Vector3 outlineOffset = new(-.75f, 2.35f, -1.15f);

        readonly List<Transform> threats = new();
        Light key, back;
        Transform subject;
        readonly HashSet<Transform> cranes = new();
        float nextLook, level;

        void Start()
        {
            foreach (var crane in FindObjectsByType<StalkerAI>(FindObjectsInactive.Include)) Add(crane);
            foreach (var figure in FindObjectsByType<DrownedFigure>(FindObjectsInactive.Include)) Add(figure);
            if (threats.Count == 0) { enabled = false; return; }
            key = Lamp("Threat Key Light", moon);
            if (cranes.Count > 0) back = Lamp("Crane Outline Light", ember);
        }

        Light Lamp(string label, Color color)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform, false);
            var made = node.AddComponent<Light>();
            made.type = LightType.Point;
            made.shadows = LightShadows.None;
            made.range = 4.5f;
            made.color = color;
            made.enabled = false;
            made.GetUniversalAdditionalLightData().renderingLayers = Layer;
            return made;
        }

        // Warm edge on the side away from the lens, so his shape separates from the dark before he is close.
        void Outline(Transform lens)
        {
            if (!back) return;
            Transform crane = null;
            float gap = outlineReach;
            foreach (var body in cranes)
            {
                if (!body || !body.gameObject.activeInHierarchy) continue;
                float away = Vector3.Distance(lens.position, body.position);
                if (away < gap) { gap = away; crane = body; }
            }
            float night = 1 - Mathf.InverseLerp(nightAmbient, nightAmbient * 1.6f, RenderSettings.ambientEquatorColor.maxColorComponent);
            back.enabled = crane && night > .01f;
            if (!back.enabled) return;
            back.intensity = outline * night * Mathf.InverseLerp(outlineReach, outlineFull, gap);
            var toLens = Vector3.ProjectOnPlane(lens.position - crane.position, Vector3.up).normalized;
            back.transform.position = crane.position + Vector3.Cross(Vector3.up, toLens) * outlineOffset.x +
                Vector3.up * outlineOffset.y + toLens * outlineOffset.z;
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
            if (!lens) { key.enabled = false; if (back) back.enabled = false; return; }
            Outline(lens);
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
