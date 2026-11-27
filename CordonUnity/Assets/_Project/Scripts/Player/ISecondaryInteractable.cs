namespace Cordon.Player
{
    /// <summary>
    /// Optional second action on the focused object, bound to R. Objects that
    /// do not implement it simply ignore the key.
    /// </summary>
    public interface ISecondaryInteractable
    {
        bool CanSecondary { get; }
        void SecondaryInteract(InteractionSystem source);
    }
}
