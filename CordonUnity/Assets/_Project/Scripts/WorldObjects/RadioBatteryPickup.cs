using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// A spare radio battery lying in the cabin: E puts it aside for the radio.
    /// </summary>
    public class RadioBatteryPickup : MonoBehaviour, IInteractable
    {
        public FieldRadio radio;
        public Highlightable highlight;

        public bool CanInteract => radio != null;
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
            if (radio == null)
                return;

            if (radio.hasBattery && radio.battery > 0.9f)
            {
                Debug.Log("Батарея: в рации и так свежая.");
                return;
            }

            radio.StoreBattery();
            gameObject.SetActive(false);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
