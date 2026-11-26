using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Physical matchbox pickup. Adds matches to the player's ignition state
    /// and removes the prop from the world.
    /// </summary>
    public class MatchboxPickup : MonoBehaviour, IInteractable
    {
        public int matches = 5;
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
            if (source == null)
                return;

            var ignition = source.GetComponent<PlayerIgnition>();
            if (ignition == null)
                ignition = source.GetComponentInParent<PlayerIgnition>();
            if (ignition == null)
                return;

            ignition.AddMatches(matches);
            Debug.Log("Спички подобраны.");
            gameObject.SetActive(false);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Pickup is tap-only.
        }
    }
}
