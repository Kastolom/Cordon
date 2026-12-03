using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Fixed ladder of the labaz: E moves the player between the ground and the
    /// raised deck. The visual ladder is a child mesh; this component sits on
    /// the small interaction boxes at the bottom and the top.
    /// </summary>
    public class Ladder : MonoBehaviour, IInteractable
    {
        public Transform destination;
        public float yaw;
        public string label = "Лестница";
        public Highlightable highlight;

        public bool CanInteract => destination != null;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public void OnFocusEnter()
        {
            highlight?.SetHighlight(true);
        }

        public void OnFocusExit()
        {
            highlight?.SetHighlight(false);
        }

        public void Interact(InteractionSystem source)
        {
            if (source == null || destination == null)
                return;

            var controller = source.GetComponent<FirstPersonController>();
            if (controller == null)
                return;

            controller.Teleport(destination.position, yaw);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
