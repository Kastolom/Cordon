namespace Cordon.Player
{
    /// <summary>
    /// Diegetic interaction contract: no HUD text, only physical feedback.
    /// </summary>
    public interface IInteractable
    {
        bool CanInteract { get; }
        bool IsHold { get; }
        float HoldDuration { get; }
        void OnFocusEnter();
        void OnFocusExit();
        void Interact(InteractionSystem source);
        void OnHoldComplete(InteractionSystem source);
    }
}
