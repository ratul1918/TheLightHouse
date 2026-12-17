using System.Collections.Generic;
using UnityEngine;

namespace TheLightHouse
{
    public sealed class AudioOcclusion : MonoBehaviour
    {
        [SerializeField] LayerMask blockingLayers = Physics.DefaultRaycastLayers;
        [SerializeField, Min(1)] int nearestSources = 12;
        [SerializeField, Min(1)] int frameInterval = 4;
        [SerializeField] Vector2 stone = new(.40f, 900f);
        [SerializeField] Vector2 wood = new(.63f, 2600f);
        [SerializeField] Vector2 closedDoor = new(.53f, 1600f);
        [SerializeField] Vector2 floor = new(.65f, 1800f);
        [SerializeField, Min(.1f)] float floorHeightDifference = 2.3f;
        [SerializeField, Range(.01f, 1f)] float craneGainFloor = .16f;
        [SerializeField, Min(.01f)] float smoothing = 12f;
        const float OpenCutoff = 22000f;

        sealed class Tracked
        {
            public AudioSource source;
            public AudioLowPassFilter filter;
            public bool crane;
            public float baseGain, appliedGain;
            public float gain = 1f, cutoff = OpenCutoff, targetGain = 1f, targetCutoff = OpenCutoff;
        }

        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly List<Tracked> tracked = new();
        readonly List<Tracked> nearest = new();
        Transform listener;
        public float MixCutoff { get; set; } = OpenCutoff;

        public bool IsTracked(AudioSource source) => tracked.Exists(entry => entry.source == source);

        public float NearestGain { get; private set; } = 1f;

        public void Track(AudioSource source, bool crane)
        {
            if (!source) return;
            foreach (var entry in tracked)
            {
                if (entry.source != source) continue;
                // A pooled source can change rooms or become a UI source between samples.
                entry.crane = crane;
                entry.gain = entry.targetGain = 1f;
                entry.cutoff = entry.targetCutoff = entry.filter.cutoffFrequency = OpenCutoff;
                entry.appliedGain = entry.baseGain = source.volume;
                return;
            }
            if (source.spatialBlend <= 0f) return;

            if (!source.TryGetComponent<AudioLowPassFilter>(out var filter))
                filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = OpenCutoff;
            tracked.Add(new Tracked
            {
                source = source, filter = filter, crane = crane,
                baseGain = source.volume, appliedGain = source.volume
            });
        }

        public void SetListener(Transform target) => listener = target;

        public Vector2 Measure(Vector3 from, Vector3 to, Transform source, Transform ear, bool crane)
        {
            Vector3 offset = to - from;
            float length = offset.magnitude;
            float gain = 1f, cutoff = OpenCutoff;
            if (length <= .01f) return new(gain, cutoff);
            int count = Physics.RaycastNonAlloc(from, offset / length, hits, length, blockingLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i].collider;
                if (!hit || hit is CharacterController || hit is TerrainCollider) continue;
                var obstacle = hit.transform;
                if ((source && obstacle.IsChildOf(source)) || (ear && obstacle.IsChildOf(ear))) continue;

                Vector2 material;
                var door = hit.GetComponentInParent<Door>();
                if (door)
                {
                    if (door.IsOpen) continue;
                    material = closedDoor;
                }
                else if (hit.GetComponentInParent<LockedRoomDoor>() is { } lockedRoomDoor)
                {
                    if (lockedRoomDoor.IsOpen) continue;
                    material = closedDoor;
                }
                else
                {
                    string tag = hit.tag;
                    var physicsMaterial = hit.sharedMaterial;
                    bool wooden = tag == "Wood" || (physicsMaterial && physicsMaterial.name.Contains("Wood",
                        System.StringComparison.OrdinalIgnoreCase));
                    material = wooden ? wood : stone;
                }
                gain *= material.x;
                cutoff = Mathf.Max(220f, Mathf.Min(cutoff, material.y) * (cutoff < OpenCutoff ? .85f : 1f));
            }
            if (crane && Mathf.Abs(offset.y) >= floorHeightDifference)
            {
                gain *= floor.x;
                cutoff = Mathf.Min(cutoff, floor.y);
            }
            return new(crane ? Mathf.Max(gain, craneGainFloor) : gain, cutoff);
        }

        void LateUpdate()
        {
            if (Time.frameCount % Mathf.Max(1, frameInterval) == 0)
            {
                tracked.RemoveAll(entry => !entry.source);
                nearest.Clear();
                if (listener)
                {
                    foreach (var entry in tracked)
                    {
                        if (entry.source.isPlaying && entry.source.spatialBlend > 0f) nearest.Add(entry);
                        else { entry.targetGain = 1f; entry.targetCutoff = OpenCutoff; }
                    }
                    nearest.Sort(CompareDistance);
                    Transform ear = listener.GetComponentInParent<FirstPersonController>() is { } player
                        ? player.transform : listener;
                    for (int i = 0; i < nearest.Count; i++)
                    {
                        var entry = nearest[i];
                        var result = i < nearestSources
                            ? Measure(listener.position, entry.source.transform.position, entry.source.transform, ear, entry.crane)
                            : new Vector2(1f, OpenCutoff);
                        entry.targetGain = result.x;
                        entry.targetCutoff = result.y;
                    }
                }
                NearestGain = nearest.Count == 0 ? 1f : nearest[0].targetGain;
            }
            float fraction = 1f - Mathf.Exp(-smoothing * Time.unscaledDeltaTime);
            foreach (var entry in tracked)
            {
                if (!entry.source || !entry.filter || entry.source.spatialBlend <= 0f) continue;
                if (!Mathf.Approximately(entry.source.volume, entry.appliedGain))
                    entry.baseGain = entry.source.volume;
                entry.gain = Mathf.Lerp(entry.gain, entry.targetGain, fraction);
                entry.cutoff = Mathf.Lerp(entry.cutoff, entry.targetCutoff, fraction);
                entry.appliedGain = entry.baseGain * entry.gain;
                entry.source.volume = entry.appliedGain;
                if (entry.source.spatialBlend > 0f) entry.filter.cutoffFrequency = Mathf.Min(entry.cutoff, MixCutoff);
            }
        }

        int CompareDistance(Tracked a, Tracked b)
        {
            Vector3 position = listener.position;
            return (a.source.transform.position - position).sqrMagnitude
                .CompareTo((b.source.transform.position - position).sqrMagnitude);
        }
    }
}
