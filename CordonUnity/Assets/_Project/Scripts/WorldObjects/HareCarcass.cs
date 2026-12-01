using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Frozen hare in a snare: with the knife in hand, E butchers it into meat.
    /// </summary>
    public class HareCarcass : MonoBehaviour, IInteractable
    {
        public int meatPerCarcass = 2;
        public Highlightable highlight;

        private AudioSource audioSource;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.4f;
            audioSource.maxDistance = 5f;
        }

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

            if (!hands.hasKnife)
            {
                Debug.Log("Заяц: нужен нож — он лежит на столе в избе.");
                return;
            }

            hands.AddMeat(meatPerCarcass);
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Slice, 0.65f);

            Debug.Log("Заяц: разделал тушку, мяса +" + meatPerCarcass + ".");
            Destroy(gameObject);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
