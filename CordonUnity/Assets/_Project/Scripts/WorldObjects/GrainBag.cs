using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Sack of grain by the wall: E takes one handful, the player carries up to
    /// three. The handfuls go into the pot on the stove.
    /// </summary>
    public class GrainBag : MonoBehaviour, IInteractable
    {
        public int portions = 4;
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

            if (portions <= 0)
            {
                Debug.Log("Мешок крупы: пуст.");
                return;
            }

            if (hands.grain >= 3)
            {
                Debug.Log("В руках уже три горсти крупы.");
                return;
            }

            portions--;
            hands.AddGrain(1);
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.GrainRustle, 0.50f);

            Debug.Log("Мешок крупы: взял горсть, осталось " + portions + ".");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public string Describe()
        {
            return portions > 0
                ? "Мешок крупы: " + portions + " горстей"
                : "Мешок крупы: пуст";
        }
    }
}
