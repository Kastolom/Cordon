using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Wire snare on a game trail. E arms it; after a few game hours a hare is
    /// caught and a carcass appears in the loop. Take the carcass, arm it again.
    /// </summary>
    public class SnareTrap : MonoBehaviour, IInteractable
    {
        [Header("State")]
        public bool armed;

        [Header("Tuning")]
        public float minCatchSeconds = 75f;
        public float maxCatchSeconds = 150f;

        [Header("References")]
        public GameObject carcassTemplate;
        public Transform catchPoint;
        public Highlightable highlight;

        private float catchAt = -1f;
        private GameObject caught;
        private AudioSource audioSource;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public bool HasCatch => caught != null;
        public float SecondsLeft =>
            armed && catchAt > 0f ? Mathf.Max(0f, catchAt - Time.time) : 0f;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 8f;
        }

        private void Update()
        {
            if (!armed || caught != null || catchAt < 0f)
                return;

            if (Time.time < catchAt)
                return;

            SpawnCatch(silent: false);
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
            if (caught != null)
            {
                Debug.Log("Силок: в петле тушка — забери её.");
                return;
            }

            armed = !armed;
            if (armed)
            {
                catchAt = Time.time +
                          Random.Range(minCatchSeconds, maxCatchSeconds);
                Debug.Log("Силок: поставлен на звериной тропе.");
            }
            else
            {
                catchAt = -1f;
                Debug.Log("Силок: снят.");
            }
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public string Describe()
        {
            if (caught != null)
                return "Силок: заяц попался — разделать ножом";
            if (armed)
                return "Силок: ждёт, осталось ~" + Mathf.CeilToInt(SecondsLeft) + " с";
            return "Силок: E — поставить";
        }

        /// <summary>Put the saved snare back.</summary>
        public void Restore(bool isArmed, float secondsLeft, bool hasCatch)
        {
            if (hasCatch)
            {
                if (caught == null)
                    SpawnCatch(silent: true);
                armed = false;
                catchAt = -1f;
                return;
            }

            armed = isArmed;
            catchAt = armed ? Time.time + Mathf.Max(1f, secondsLeft) : -1f;
        }

        /// <summary>Called by a live hare that runs into an armed snare.</summary>
        public void CatchHare()
        {
            if (caught != null)
                return;

            SpawnCatch(silent: false);
        }

        private void SpawnCatch(bool silent)
        {
            armed = false;
            catchAt = -1f;

            if (carcassTemplate != null && catchPoint != null)
            {
                caught = Instantiate(
                    carcassTemplate, catchPoint.position,
                    Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                caught.name = "HareCarcass";
                caught.SetActive(true);
            }

            if (!silent && audioSource != null)
                audioSource.PlayOneShot(SoundBank.SnareSnap, 0.80f);

            if (!silent)
                Debug.Log("Силок: заяц попался.");
        }
    }
}
