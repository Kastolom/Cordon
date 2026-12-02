using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>A part for the meteorological post lying in a cache; E takes it.</summary>
    public class MeteoPartPickup : MonoBehaviour, IInteractable
    {
        public MeteoPart part;
        public string label = "деталь";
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
            audioSource.maxDistance = 4f;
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
            var parts = source != null ? source.GetComponent<MeteoParts>() : null;
            if (parts == null)
                return;

            parts.Add(part);
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Latch, 0.4f);

            Debug.Log("Метеопост: " + label + " взят.");
            Destroy(gameObject);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
