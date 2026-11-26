using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Axe pickup: E takes the axe into the ranger's hands and removes the prop.
    /// </summary>
    public class AxePickup : MonoBehaviour, IInteractable
    {
        public Highlightable highlight;

        public bool CanInteract => true;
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
            var hands = source != null ? source.GetComponent<PlayerHands>() : null;
            if (hands == null)
                return;

            hands.PickAxe();
            Debug.Log("Колун взят.");
            gameObject.SetActive(false);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
