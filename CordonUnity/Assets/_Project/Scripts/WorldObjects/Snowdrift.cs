using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Snow drift by the door: E scoops snow into the carried bucket.
    /// Scene helper until the exterior exists.
    /// </summary>
    public class Snowdrift : MonoBehaviour, IInteractable
    {
        public Bucket bucket;

        [Tooltip("How much of the bucket one scoop fills.")]
        public float scoop = 0.34f;

        public bool CanInteract =>
            bucket != null && bucket.held && !bucket.HasWater && bucket.snow < 0.999f;
        public bool IsHold => false;
        public float HoldDuration => 0f;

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
                Debug.Log("Сугроб: сначала возьмите ведро.");
                return;
            }

            if (bucket.HasWater)
            {
                Debug.Log("Сугроб: в ведре уже вода.");
                return;
            }

            bucket.AddSnow(scoop);
            Debug.Log("Сугроб: снега " + Mathf.RoundToInt(bucket.snow * 100f) + "%.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
