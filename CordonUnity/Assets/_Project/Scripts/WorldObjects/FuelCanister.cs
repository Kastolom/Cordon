using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Twenty litre canister: E refuels the lamp standing nearby. The tank is
    /// bottomless in the prototype; it becomes a measured 20 L later.
    /// </summary>
    public class FuelCanister : MonoBehaviour, IInteractable
    {
        public KeroseneLamp lamp;

        [Tooltip("How much of the lamp tank one refill adds.")]
        public float refill = 0.5f;

        public Highlightable highlight;

        public bool CanInteract => lamp != null;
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
            if (lamp == null)
                return;

            if (lamp.fuel >= 0.99f)
            {
                Debug.Log("Канистра: лампа полна.");
                return;
            }

            lamp.Refuel(refill);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
