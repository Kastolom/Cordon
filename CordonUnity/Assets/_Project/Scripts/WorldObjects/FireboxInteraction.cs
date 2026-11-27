using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Firebox throat just behind the open fire door. Loads wood from the hands
    /// or lights the fire with a match. The stove body colliders make it
    /// reachable only through the open door.
    /// </summary>
    public class FireboxInteraction : MonoBehaviour, IInteractable
    {
        public StoveController stove;

        public bool CanInteract =>
            stove != null && stove.doorOpen && stove.DoorOpenAmount > 0.9f;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public void OnFocusEnter()
        {
            // No highlight: the open fire door and the ember light already
            // mark the firebox.
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            if (stove == null || !stove.doorOpen || stove.DoorOpenAmount <= 0.9f)
                return;

            var hands = source != null ? source.GetComponent<PlayerHands>() : null;

            if (hands != null && (hands.Has(WoodKind.DryLog) || hands.Has(WoodKind.WetLog)))
            {
                bool dry = hands.Has(WoodKind.DryLog);
                if (stove.AddFuel(dry))
                    hands.Take(dry ? WoodKind.DryLog : WoodKind.WetLog, 1);
                return;
            }

            if (!stove.IsLit && stove.FuelLogs > 0)
            {
                stove.TryIgnite();
                return;
            }

            Debug.Log(stove.FuelLogs > 0
                ? "Топка: дрова уже лежат."
                : "Топка: пусто, сначала положите полено.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
