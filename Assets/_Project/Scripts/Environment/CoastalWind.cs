using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    [DisallowMultipleComponent]
    public sealed class CoastalWind : MonoBehaviour
    {
        [SerializeField, Range(0,2)] float crownLean = .76f;
        [SerializeField, Range(0,14)] float grassLean = 7f;
        [SerializeField, Min(5)] float range = 48f;

        struct Plant
        {
            public Transform pivot;
            public Quaternion rest;
            public Vector3 position;
            public float phase;
            public bool grass;
        }

        readonly List<Plant> plants = new();
        AtmosphereController weather;
        Transform eye;

        void Start()
        {
            weather = GetComponent<AtmosphereController>();
            var renderers = new List<MeshRenderer>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, renderers);
                foreach (var mesh in renderers)
                {
                    if (mesh.isPartOfStaticBatch) continue;
                    var pivot = mesh.transform;
                    bool grass = pivot.name is "Coastal Grass" or "grass_medium_01" or "fern_02";
                    if (grass && !pivot.TryGetComponent<LODGroup>(out _) && pivot.name != "Coastal Grass") continue;
                    if (!grass && pivot.name != "Pine needle crown") continue;
                    var p = pivot.position;
                    plants.Add(new Plant { pivot = pivot, rest = pivot.localRotation, position = p,
                        phase = .36f*p.x - .18f*p.z, grass = grass });
                }
            }
        }

        void LateUpdate()
        {
            if (!weather || Time.deltaTime <= 0) return;
            if (!eye && Camera.main) eye = Camera.main.transform;
            if (!eye) return;
            var cameraPosition = eye.position;
            float gust = weather.Gust;
            foreach (var plant in plants)
            {
                float radius = plant.grass ? range*.42f : range;
                float distance = (plant.position-cameraPosition).sqrMagnitude;
                if (distance >= radius*radius || !plant.pivot) continue;
                float strength = Mathf.Clamp01((1-distance/(radius*radius))*3);
                float wave = Mathf.Sin(plant.phase+Time.time*(plant.grass ? 2.8f : 1.4f));
                float lean = (plant.grass ? grassLean : crownLean) * gust * strength * (.45f+.55f*wave);
                plant.pivot.localRotation = plant.rest * Quaternion.Euler(lean*.35f,0,lean);
            }
        }

        void OnDisable()
        {
            foreach (var plant in plants)
                if (plant.pivot) plant.pivot.localRotation = plant.rest;
        }
    }
}
