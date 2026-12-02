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
}
