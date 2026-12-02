namespace TheLightHouse
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool RequiresHold { get; }
        void Interact();
        void StopInteract();
    }

    public interface IReachInteraction : IInteractable
    {
        bool CanReach { get; }
    }

    public interface IWorldPickup : IReachInteraction { }

    internal readonly struct InteractionProgress
    {
        public readonly float Fraction;
        public readonly string Caption;

        public InteractionProgress(float fraction, string caption)
        {
            Fraction = fraction;
            Caption = caption;
        }
    }

    internal interface IInteractionProgress
    {
        InteractionProgress? Progress { get; }
    }
}
