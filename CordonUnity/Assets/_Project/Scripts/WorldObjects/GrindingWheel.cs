using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Hand-cranked grindstone in the shed. Holding E sharpens the axe and the
    /// saw by one pass; both tools are always carried.
    /// </summary>
    public class GrindingWheel : MonoBehaviour, IInteractable
    {
        public float sharpenSeconds = 2f;
        public Highlightable highlight;

        private AudioSource audioSource;

        public bool CanInteract => true;
        public bool IsHold => true;
        public float HoldDuration => sharpenSeconds;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.4f;
            audioSource.maxDistance = 7f;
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
            Debug.Log("Точило: удерживай E — заточить колун и пилу.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            var wear = ToolWear.Instance;
            if (wear == null)
                return;

            wear.Sharpen();

            if (audioSource != null)
            {
                audioSource.pitch = Random.Range(0.95f, 1.05f);
                audioSource.PlayOneShot(SoundBank.Grind, 0.70f);
            }

            Debug.Log("Точило: колун " +
                      Mathf.RoundToInt(wear.axeSharpness * 100f) + "%, пила " +
                      Mathf.RoundToInt(wear.sawSharpness * 100f) + "%.");
        }

        public string Describe()
        {
            var wear = ToolWear.Instance;
            if (wear == null)
                return "Точило: удерживай E — заточить инструмент";

            return "Точило: колун " + Mathf.RoundToInt(wear.axeSharpness * 100f) +
                   "%, пила " + Mathf.RoundToInt(wear.sawSharpness * 100f) +
                   "% — удерживай E";
        }
    }
}
