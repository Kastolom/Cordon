using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Chopping stump: with the axe and a buck in hand, E splits it into
    /// wet logs. Knock is generated procedurally, no audio assets.
    /// </summary>
    public class ChoppingBlock : MonoBehaviour, IInteractable
    {
        public int logsPerChunk = 2;
        public Highlightable highlight;

        private AudioSource audioSource;
        private AudioClip knock;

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
            audioSource.maxDistance = 6f;

            knock = CreateKnock();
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

            if (!hands.hasAxe || !hands.Has(WoodKind.Chunk))
            {
                Debug.Log("Для колки нужен колун и чурбак.");
                return;
            }

            hands.Take(WoodKind.Chunk, 1);
            hands.Add(WoodKind.WetLog, logsPerChunk);
            if (audioSource != null && knock != null)
                audioSource.PlayOneShot(knock, 0.9f);
            Debug.Log("Чурбак расколот на " + logsPerChunk + " полена.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        private static AudioClip CreateKnock()
        {
            const int rate = 44100;
            const float duration = 0.18f;
            int count = Mathf.CeilToInt(duration * rate);
            var data = new float[count];
            var rng = new System.Random(4241);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float envelope = Mathf.Exp(-t / 0.045f);
                float body = Mathf.Sin(2f * Mathf.PI * 160f * t) * 0.6f;
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) *
                              Mathf.Exp(-t / 0.012f) * 0.5f;
                data[i] = (body + crack) * envelope * 0.7f;
            }

            var clip = AudioClip.Create("ChopKnock", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
