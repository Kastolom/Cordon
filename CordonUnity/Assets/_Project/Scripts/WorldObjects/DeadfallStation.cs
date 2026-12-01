using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Deadfall in the yard: with the bow saw, holding E cuts the log. The trunk
    /// is made of sections; each cut takes one section off and drops a chunk on
    /// the snow, the last cut leaves two (the piece and the remaining stub).
    /// </summary>
    public class DeadfallStation : MonoBehaviour, IInteractable
    {
        [Tooltip("Chunks still inside the log; also the number of visible sections.")]
        public int chunksLeft = 6;
        public float sawSeconds = 2.0f;
        public Highlightable highlight;

        [Tooltip("Trunk sections, near end first. Hidden as the log gets shorter.")]
        public Transform[] sections;

        [Tooltip("Configured chunk prop cloned on every cut.")]
        public GameObject chunkTemplate;

        private AudioSource audioSource;
        private AudioClip rasp;

        public bool CanInteract => true;
        public bool IsHold => true;
        public float HoldDuration =>
            sawSeconds * (ToolWear.Instance != null ? ToolWear.Instance.SawTimeFactor : 1f);

        private void Start()
        {
            Sync();
        }

        private void Sync()
        {
            if (sections == null)
                return;

            int visible = Mathf.Clamp(chunksLeft, 0, sections.Length);
            for (int i = 0; i < sections.Length; i++)
            {
                if (sections[i] == null)
                    continue;

                bool active = i < visible;
                if (sections[i].gameObject.activeSelf != active)
                    sections[i].gameObject.SetActive(active);
            }
        }

        /// <summary>Put the saved log back: how many chunks are still inside.</summary>
        public void Restore(int left)
        {
            int max = sections != null && sections.Length > 0 ? sections.Length : 6;
            chunksLeft = Mathf.Clamp(left, 0, max);
            Sync();
        }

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

            var wear = ToolWear.Instance;
            if (wear != null && !wear.SawUsable)
            {
                Debug.Log("Пила не берёт — затупилась, нужна заточка на точиле.");
                return;
            }

            if (audioSource != null && rasp != null)
            {
                audioSource.pitch = wear != null
                    ? Mathf.Lerp(0.85f, 1.05f, wear.sawSharpness)
                    : 1f;
                audioSource.PlayOneShot(rasp, 0.8f);
            }

            if (chunksLeft > 2)
            {
                // A regular cut: one piece drops off.
                SpawnChunk(sections[chunksLeft - 1]);
                chunksLeft--;
                Debug.Log("Спилен чурбак (" + chunksLeft + " в стволе).");
            }
            else
            {
                // Two pieces left: the cut-off piece and the stub both drop.
                SpawnChunk(sections[1]);
                SpawnChunk(sections[0]);
                chunksLeft = 0;
                Debug.Log("Ствол распилен: последние 2 чурбака на снегу.");
            }

            wear?.WearSaw();
            Sync();
        }

        private void SpawnChunk(Transform section)
        {
            if (chunkTemplate == null || section == null)
                return;

            Vector3 position = section.position + new Vector3(0f, 0f, -0.55f);
            position.y = 0f;
            var chunk = Instantiate(
                chunkTemplate, position,
                Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            chunk.name = "WoodChunk";
            chunk.SetActive(true);
        }

        public string Describe()
        {
            if (chunksLeft <= 0)
                return "Валежник: распилен, чурбаки на снегу.";
            return "Валежник: удерживай E — спилить чурбак (в стволе " +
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
