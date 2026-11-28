using UnityEngine;

namespace TheLightHouse
{
    [RequireComponent(typeof(Collider))]
    public sealed class AudioSubmersionZone : MonoBehaviour
    {
        [SerializeField] float waterlineOffset;
        static int occupiedZones;
        bool submerged;
        Collider volume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession() => occupiedZones = 0;

        void Awake() => volume = GetComponent<Collider>();

        void Update()
        {
            var listener = SpatialAudio.Instance ? SpatialAudio.Instance.Listener : null;
            if (!listener || listener.gameObject.scene != gameObject.scene)
            {
                SetSubmerged(false);
                return;
            }
            var bounds = volume.bounds;
            SetSubmerged(bounds.Contains(listener.position) && listener.position.y < bounds.max.y + waterlineOffset);
        }

        void OnDisable() => SetSubmerged(false);

        void SetSubmerged(bool next)
        {
            if (next == submerged) return;
            bool wasUnderwater = occupiedZones > 0;
            submerged = next;
            occupiedZones = Mathf.Max(0, occupiedZones + (next ? 1 : -1));
            bool underwater = occupiedZones > 0;
            if (underwater != wasUnderwater) GameEvents.RaiseAudioSubmersionChanged(underwater);
        }
    }
}
