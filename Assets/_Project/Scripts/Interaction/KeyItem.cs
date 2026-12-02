using UnityEngine;

namespace TheLightHouse
{
    public sealed class KeyItem : MonoBehaviour, IWorldPickup
    {
        static readonly Vector3 legacyPosition = new(10f, .65f, -14f);
        const float LegacyPlacementTolerance = .03f;
        const float ShedEntranceInset = 1.35f;
        const float ShedAisleOffset = .95f;
        [SerializeField] string itemId="CraneRoomKey";
        [SerializeField] string prompt="Take Crane's room key";
        [SerializeField, Min(0f)] float floorClearance = .015f;
        bool available,held,taken;
        public string Prompt=>available?prompt:"Nothing useful here yet";
        public bool RequiresHold=>false;
        public bool CanReach => isActiveAndEnabled && available && !taken && !held;
        void Awake()
        {
            if (gameObject.scene.name == "Act4" && itemId == "CraneRoomKey" &&
                (transform.position - legacyPosition).sqrMagnitude <= LegacyPlacementTolerance * LegacyPlacementTolerance &&
                TryGetComponent<Collider>(out var key) && TryGetShedEvidenceSpot(out var position))
            {
                transform.position = position + Vector3.up * (key.bounds.extents.y + floorClearance);
                key.isTrigger = true;
            }
            ItemDropAudio.Bind(this, ItemDropAudio.ItemKind.Key);
        }

        internal static bool TryGetShedEvidenceSpot(out Vector3 position)
        {
            position = default;
            var floor = GameObject.Find("Boat Shed Plank Floor");
            if (!floor || !floor.TryGetComponent<Collider>(out var surface)) return false;

            var bounds = surface.bounds;
            position = new Vector3(bounds.min.x + ShedEntranceInset, bounds.max.y, bounds.center.z + ShedAisleOffset);
            return true;
        }
        void OnEnable()=>GameEvents.StoryBeatTriggered+=Beat;
        void OnDisable()=>GameEvents.StoryBeatTriggered-=Beat;
        void Beat(StoryBeatTriggeredEvent e){if(e.Id=="A4-B04")available=true;}
        public void Interact(){if(held||taken||!available)return;held=true;taken=true;GameEvents.RaiseAudioCue(new("item.key.pickup",transform.position,.6f));GameEvents.RaiseItemCollected(new(itemId));GameEvents.RaiseStorySignal("crane-key-found");GameEvents.RaiseObjectiveChanged("Open Crane's room");gameObject.SetActive(false);}
        internal void Restore(bool canTake, System.Collections.Generic.HashSet<string> inventory)
        {
            available = canTake;
            taken = inventory.Contains(itemId);
            if (taken) gameObject.SetActive(false);
        }
        public void StopInteract()=>held=false;
    }
}
