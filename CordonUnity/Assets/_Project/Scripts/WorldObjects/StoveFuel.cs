using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Stove top fuel point: E puts the wood from the hands into the firebox.
    /// Dry wood burns hot, wet wood gives half the heat and more smoke.
    /// </summary>
    public class StoveFuel : MonoBehaviour, IInteractable
    {
        public StoveController stove;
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
            if (hands == null || stove == null)
                return;

            bool dry;
            if (hands.Has(WoodKind.DryLog))
                dry = true;
            else if (hands.Has(WoodKind.WetLog))
                dry = false;
            else
            {
                Debug.Log("В руках нет полена.");
                return;
            }

            if (!stove.AddFuel(dry))
            {
                Debug.Log("Топка полна.");
                return;
            }

            hands.Take(dry ? WoodKind.DryLog : WoodKind.WetLog, 1);
            Debug.Log(dry ? "Печь: заложено сухое полено." : "Печь: заложено сырое полено.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
