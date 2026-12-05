using UnityEngine;

namespace TheLightHouse
{
    public interface IPhysicalControls
    {
        string Describe(int control);
        bool CanOperate(int control);
        void Operate(int control);
        DanielCue Pose(int control);
    }

    public sealed class PhysicalControl : MonoBehaviour, IInteractable, IDanielInteractionPose, IInteractionProgress
    {
        [SerializeField] MonoBehaviour owner;
        [SerializeField] int control;
        [SerializeField] Transform grip;

        IPhysicalControls Target => owner && owner.isActiveAndEnabled ? owner as IPhysicalControls : null;
        internal MonoBehaviour DeviceOwner => Target != null ? owner : null;
        internal int Index => control;
        internal bool IsFuseControl => Target is FusePanel;
        internal bool HasAction => Target is { } target && target.CanOperate(control);
        internal string InterfaceName => Target switch
        {
            FusePanel => "Auxiliary circuit",
            FuelStorageLock => "Reserve cabinet",
            RecordedTransmitter => "Reel-to-reel",
            _ => null
        };
        public string Prompt => Target?.Describe(control);
        InteractionProgress? IInteractionProgress.Progress => (Target as IInteractionProgress)?.Progress;
        public bool RequiresHold => false;
        public void Interact()
        {
            if (Target is { } target && target.CanOperate(control)) target.Operate(control);
        }
        public void StopInteract() { }
        DanielCue IDanielInteractionPose.ViewmodelCue => Target?.Pose(control) ?? DanielCue.Reach;
        Transform IDanielInteractionPose.ViewmodelAnchor => grip ? grip : transform;
    }

    public interface IInteractionRelease
    {
        void ReleaseInteract();
    }
}
