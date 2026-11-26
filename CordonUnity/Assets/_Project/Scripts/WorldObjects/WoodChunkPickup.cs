using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// A single buck lying by the chopping stump. E takes it into the hands.
    /// </summary>
    public class WoodChunkPickup : MonoBehaviour, IInteractable
    {
        public int chunks = 1;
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

            hands.Add(WoodKind.Chunk, chunks);
            Debug.Log("Чурбак подобран.");
            gameObject.SetActive(false);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
