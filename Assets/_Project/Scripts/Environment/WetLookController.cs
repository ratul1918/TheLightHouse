using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class WetLookController : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float maximumWetness = .85f;
        [SerializeField, Range(0f, 1f)] float maximumSmoothnessBoost = .35f;
        [SerializeField, Min(.01f)] float responseSpeed = .2f;
        [SerializeField] string wetnessProperty = "_GlobalWetness";
        [SerializeField] string smoothnessProperty = "_GlobalWetSmoothnessBoost";

        [SerializeField] Renderer[] exposedSurfaces = System.Array.Empty<Renderer>();

        static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        readonly List<(Renderer renderer, float dry)> surfaces = new();
        MaterialPropertyBlock properties;
        int wetnessId, smoothnessId;
        float wetness, lastSurfaceWetness = -1f;
        bool bound;

        void BindSurfaces()
        {
            bound = true;
            wetnessId = Shader.PropertyToID(wetnessProperty);
            smoothnessId = Shader.PropertyToID(smoothnessProperty);
            properties = new MaterialPropertyBlock();
            foreach (var renderer in exposedSurfaces) Bind(renderer);

            var dock = GameObject.Find("Dock Jetty");
            if (!dock || dock.scene != gameObject.scene) return;
            foreach (var renderer in dock.GetComponentsInChildren<MeshRenderer>())
                if (renderer.name is "Dock Plank" or "Dock Bearer" or "Dock Mooring Pile") Bind(renderer);
        }

        void Bind(Renderer renderer)
        {
            if (!renderer) return;
            var material = renderer.sharedMaterial;
            if (material && material.HasProperty(Smoothness))
                surfaces.Add((renderer, material.GetFloat(Smoothness)));
        }

        internal void ApplyWeather(float weather, bool immediate)
        {
            if (!bound) BindSurfaces();
            float target = weather * maximumWetness;
            wetness = immediate ? target : Mathf.MoveTowards(wetness, target, responseSpeed * Time.deltaTime);
            Shader.SetGlobalFloat(wetnessId, wetness);
            Shader.SetGlobalFloat(smoothnessId, wetness * maximumSmoothnessBoost);
            if (Mathf.Abs(wetness - lastSurfaceWetness) < .02f && !immediate) return;
            SetSurfaceSmoothness(wetness);
        }

        void SetSurfaceSmoothness(float amount)
        {
            lastSurfaceWetness = amount;
            foreach (var (renderer, dry) in surfaces)
            {
                if (!renderer) continue;
                renderer.GetPropertyBlock(properties);
                properties.SetFloat(Smoothness, Mathf.Min(1f, dry + amount * maximumSmoothnessBoost));
                renderer.SetPropertyBlock(properties);
            }
        }

        void OnDisable()
        {
            if (!bound) return;
            Shader.SetGlobalFloat(wetnessId, 0f);
            Shader.SetGlobalFloat(smoothnessId, 0f);
            SetSurfaceSmoothness(0f);
        }
    }
}
