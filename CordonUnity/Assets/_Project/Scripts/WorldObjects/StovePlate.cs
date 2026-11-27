using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Cooking plate of the stove: E sets the carried bucket of snow down
    /// on the burner, where the heat melts it.
    /// </summary>
    public class StovePlate : MonoBehaviour, IInteractable
    {
        public StoveController stove;
        public Bucket bucket;

        private BoxCollider zone;

        public bool CanInteract =>
            stove != null && bucket != null && bucket.held && !bucket.onPlate;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            zone = GetComponent<BoxCollider>();
        }

        private void Update()
        {
            // The zone only exists while the bucket is in hand, so the
            // bucket's own collider handles the interactions on the plate.
            if (zone != null)
                zone.enabled = CanInteract;
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            if (bucket == null)
                return;

            if (!bucket.held)
            {
                Debug.Log("Плита: ведро уже стоит.");
                return;
            }

            bucket.PlaceOnPlate();
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
