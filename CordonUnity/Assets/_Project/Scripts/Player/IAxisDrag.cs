namespace Cordon.Player
{
    /// <summary>
    /// A part the player can pull with the mouse: press E, move the mouse
    /// vertically, the value goes from 0 to 1 continuously.
    /// </summary>
    public interface IAxisDrag
    {
        bool CanDrag { get; }
        string DragLabel { get; }
        float Value { get; set; }
    }
}
