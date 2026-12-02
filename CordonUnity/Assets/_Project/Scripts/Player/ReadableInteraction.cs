using Cordon.Player;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Hold-E readable object. The actual text must live on a physical prop
    /// (a plate, note or journal); this component only exposes its state.
    /// </summary>
    public class ReadableInteraction : MonoBehaviour, IInteractable
    {
        public string title = "Записка";
        [TextArea(3, 12)] public string body = "";
        public GameObject readableObject;
        public Highlightable highlight;
        public bool showOverlay;

        /// <summary>True while a long text is open in the reading overlay.</summary>
        public bool IsReading { get; private set; }

        public bool CanInteract => true;
        public bool IsHold => true;
        public float HoldDuration => 1f;

        public void OnFocusEnter()
        {
            highlight?.SetHighlight(true);
        }

        public void OnFocusExit()
        {
            highlight?.SetHighlight(false);
            IsReading = false;
        }

        public void Interact(InteractionSystem source)
        {
            // Reading is a hold action.
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            if (readableObject != null)
                readableObject.SetActive(!readableObject.activeSelf);

            if (showOverlay)
                IsReading = !IsReading;

            Debug.Log(title + "\n" + body);
        }
    }
}
