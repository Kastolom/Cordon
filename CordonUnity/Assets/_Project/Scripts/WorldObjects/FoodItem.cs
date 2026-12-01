using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// One serving of food: E eats it, restores satiety (and a little thirst)
    /// and the prop disappears. Used for the cans of stew on the table.
    /// </summary>
    public class FoodItem : MonoBehaviour, IInteractable
    {
        public string label = "Банка тушёнки";
        [Range(0f, 1f)] public float satietyGain = 0.5f;
        [Range(0f, 1f)] public float thirstGain = 0.05f;
        public bool destroyOnUse = true;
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
            var survival = source != null ? source.GetComponent<SurvivalSystem>() : null;
            if (survival == null)
                return;

            survival.Eat(satietyGain, thirstGain);

            if (audioSource != null)
            {
                audioSource.PlayOneShot(SoundBank.CanOpen, 0.45f);
                audioSource.PlayOneShot(SoundBank.Eat, 0.55f);
            }

            Debug.Log(label + ": съедено, сытость +" +
                      Mathf.RoundToInt(satietyGain * 100f) + "%.");

            if (destroyOnUse)
                Destroy(gameObject);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
