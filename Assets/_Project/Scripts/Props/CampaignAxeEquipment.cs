using UnityEngine;

namespace TheLightHouse
{
    // Compatibility shim for serialized player prefabs and legacy checkpoint IDs.
    [DisallowMultipleComponent]
    public sealed class CampaignAxeEquipment : MonoBehaviour
    {
        public const string ItemId = "FireAxe";
        void Awake()
        {
            if (TryGetComponent<AxeCombat>(out var combat)) combat.enabled=false;
            enabled=false;
        }
        internal bool Carrying => false;
        internal bool IsEquipped => false;
        internal bool BeginHandling() => true;
        internal void EndHandling() {}
        internal bool TryHolster() => true;
        internal bool TryToggle(JournalUI journal) => false;
        internal void RestoreEquipped(bool held=true) {}
    }
}
