using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Deadfall in the yard: with the bow saw, holding E cuts one chunk off
    /// the trunk. The supply is limited; the trunk stays as scenery.
    /// </summary>
    public class DeadfallStation : MonoBehaviour, IInteractable
    {
        public int chunksLeft = 6;
        public float sawSeconds = 2.0f;
        public Highlightable highlight;

        private AudioSource audioSource;
        private AudioClip rasp;

        public bool CanInteract => true;
        public bool IsHold => true;
        public float HoldDuration => sawSeconds;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 8f;
            rasp = CreateRasp();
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
            // Cutting is a hold action; a tap just explains what to do.
            Debug.Log(Describe());
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            var hands = source != null ? source.GetComponent<PlayerHands>() : null;
            if (hands == null)
                return;

            if (!hands.hasSaw)
            {
                Debug.Log("Валежник: нужна пила.");
                return;
            }

            if (chunksLeft <= 0)
            {
                Debug.Log("Валежник: больше нечего пилить.");
                return;
            }

            if (hands.held != WoodKind.None && hands.held != WoodKind.Chunk)
            {
                Debug.Log("Валежник: руки заняты — освободите их под чурбак.");
                return;
            }

            chunksLeft--;
            hands.Add(WoodKind.Chunk, 1);
            if (audioSource != null && rasp != null)
                audioSource.PlayOneShot(rasp, 0.8f);
            Debug.Log("Спилен чурбак (" + chunksLeft + " осталось).");
        }

        public string Describe()
        {
            if (chunksLeft <= 0)
                return "Валежник: больше нечего пилить.";
            return "Валежник: удерживай E, чтобы спилить чурбак (осталось " +
                   chunksLeft + ").";
        }

        private static AudioClip CreateRasp()
        {
            const int rate = 22050;
            const float duration = 0.7f;
            int count = Mathf.CeilToInt(duration * rate);
            var data = new float[count];
            var rng = new System.Random(43);
            float lowPass = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float stroke = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.6f));
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass += (white - lowPass) * 0.30f;
                data[i] = lowPass * envelope * (0.35f + 0.65f * stroke) * 0.9f;
            }

            var clip = AudioClip.Create("SawRasp", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
