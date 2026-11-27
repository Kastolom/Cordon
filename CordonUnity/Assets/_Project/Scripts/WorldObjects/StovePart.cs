using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    public enum StovePartType
    {
        FireDoor,
        Ashpit,
        Damper
    }

    /// <summary>
    /// Physical stove part that reacts to E. The fire door loads a log,
    /// the ashpit and damper toggle their state.
    /// </summary>
    public class StovePart : MonoBehaviour, IInteractable
    {
        public StoveController stove;
        public StovePartType part;
        public Highlightable highlight;

        public bool CanInteract => stove != null;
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
            if (stove == null)
                return;

            switch (part)
            {
                case StovePartType.FireDoor:
                    InteractFireDoor(source);
                    break;
                case StovePartType.Ashpit:
                    stove.ToggleAshpit();
                    break;
                case StovePartType.Damper:
                    stove.ToggleDamper();
                    break;
            }
        }

        /// <summary>
        /// Firebox sequence: open the door, load a log, light it with a match.
        /// Wood can only be added while the door is open.
        /// </summary>
        private void InteractFireDoor(InteractionSystem source)
        {
            var hands = source != null ? source.GetComponent<PlayerHands>() : null;

            if (!stove.doorOpen)
            {
                stove.SetDoor(true);
                Debug.Log("Печь: дверца открыта.");
                return;
            }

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

            stove.SetDoor(false);
            Debug.Log("Печь: дверца закрыта.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Stove parts are tap-only.
        }
    }
}
