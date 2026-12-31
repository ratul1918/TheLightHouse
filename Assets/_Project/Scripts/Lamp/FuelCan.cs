using UnityEngine;

namespace TheLightHouse
{
    public sealed class FuelCan : Pickup, IDanielInteractionPose
    {
        [SerializeField] Transform carryGrip;
        internal void Grip(Transform grip) => carryGrip = grip ? grip : carryGrip;
        Inventory inventory;
        Inventory Owner => inventory ? inventory : inventory = FindAnyObjectByType<Inventory>();
        internal string SaveKey => "fuel-pickup-" + gameObject.name;
        public override bool CanReach => base.CanReach && Owner && !Owner.Contains(ItemId);

        protected override void PersistPickup(SaveSystem save)
        {
            save.WritePhysicalState(SaveKey, "1", ItemId);
            if (gameObject.scene.name == "Act1") GameEvents.RaiseStorySignal("lamp-service");
        }

        public override string Prompt =>
            Owner && Owner.Contains(ItemId)
                ? "Already carrying a fuel can" : base.Prompt;
        DanielCue IDanielInteractionPose.ViewmodelCue => DanielCue.Pickup;
        Transform IDanielInteractionPose.ViewmodelAnchor => carryGrip;
    }
}
