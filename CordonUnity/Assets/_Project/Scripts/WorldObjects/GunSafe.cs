using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// The ranger's gun safe: E hands over the IZH-27 and its first shells.
    /// </summary>
    public class GunSafe : MonoBehaviour, IInteractable
    {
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
            audioSource.minDistance = 0.5f;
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

            if (hands.hasShotgun)
            {
                Debug.Log("Сейф: пусто.");
                return;
            }

            hands.PickShotgun();
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Latch, 0.5f);
            Debug.Log("Сейф: ИЖ-27, 2 патрона в стволах и 4 запасных.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
