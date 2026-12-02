using UnityEngine;

namespace TheLightHouse
{
    public sealed class ReserveFuel : MonoBehaviour
    {
        [SerializeField] GameObject fuelCan;
        [SerializeField] string beatId = "A2-B01";
        [SerializeField] FuelStorageLock storage;
        bool requested;

        void OnEnable() => GameEvents.StoryBeatTriggered += Beat;
        void OnDisable() => GameEvents.StoryBeatTriggered -= Beat;
        void Start() => RefreshAccess();

        internal void Restore()
        {
            requested = true;
            RefreshAccess();
        }

        internal void RefreshAccess()
        {
            if (fuelCan && (!fuelCan.TryGetComponent<Pickup>(out var pickup) || !pickup.WasTaken))
                fuelCan.SetActive(requested && (!storage || storage.Unlocked));
        }

        void Beat(StoryBeatTriggeredEvent e)
        {
            if (e.Id != beatId) return;
            requested = true;
            RefreshAccess();
        }
    }
}
