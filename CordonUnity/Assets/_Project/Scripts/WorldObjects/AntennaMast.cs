using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// The 15 m antenna mast. E at the base connects the feed cable to the
    /// transmitter; the transmitter then sends the real signal instead of a test
    /// carrier. The feed is shown only while connected.
    /// </summary>
    public class AntennaMast : MonoBehaviour, IInteractable
    {
        public TransmitterController transmitter;
        public GameObject feed;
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
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 12f;
        }

        private void Start()
        {
            if (transmitter == null)
                transmitter = FindAnyObjectByType<TransmitterController>();
            SyncFeed();
        }

        private void Update()
        {
            SyncFeed();
        }

        private void SyncFeed()
        {
            if (feed == null || transmitter == null)
                return;

            bool connected = transmitter.antennaConnected;
            if (feed.activeSelf != connected)
                feed.SetActive(connected);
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
            if (transmitter == null)
                transmitter = FindAnyObjectByType<TransmitterController>();

            if (transmitter == null)
                return;

            if (transmitter.antennaConnected)
            {
                Debug.Log("Антенна: фидер уже подключён.");
                return;
            }

            transmitter.antennaConnected = true;
            SyncFeed();

            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Latch, 0.5f);

            Debug.Log("Антенна: фидер подключён к передатчику.");
            var hud = FindAnyObjectByType<WoodHud>();
            hud?.ShowSubtitle("Фидер подключён. Передатчик готов к передаче.", 4f);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
