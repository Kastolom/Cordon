using System.Collections.Generic;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Firewood rack: dry log storage and the only place where wet logs dry.
    /// Every visible log mesh is one log on the rack, so the shelf empties as
    /// the player takes logs, fills up as dry logs go back, and shows the wet
    /// batch while it dries.
    /// </summary>
    public class FirewoodRack : MonoBehaviour, IInteractable, ISecondaryInteractable
    {
        [Tooltip("Log meshes, one per rack slot. Filled by CordonGameplaySetup.")]
        public List<Transform> logs = new List<Transform>();

        [Tooltip("Dry logs ready to take.")]
        public int stored;

        [Tooltip("Wet logs drying on the rack right now.")]
        public int drying;

        [Tooltip("One in-game day at the default 600 s day length.")]
        public float drySeconds = 600f;

        public Highlightable highlight;

        private float dryReadyAt = -1f;
        private AudioSource audioSource;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public int Capacity => logs.Count;
        public int Total => stored + drying;
        public bool IsEmpty => stored <= 0;
        public bool CanSecondary => Total < Capacity;
        public float DryingSecondsLeft =>
            drying > 0 ? Mathf.Max(0f, dryReadyAt - Time.time) : 0f;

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

        private void Start()
        {
            Sync();
        }

        private void Update()
        {
            Simulate(Time.deltaTime);
        }

        /// <summary>Drying timer step, shared by Update and the sleep simulation.</summary>
        public void Simulate(float seconds)
        {
            if (drying <= 0 || seconds <= 0f)
                return;

            dryReadyAt -= seconds;
            if (dryReadyAt > Time.time)
                return;

            // The wet batch dried: it becomes part of the ready stock.
            stored += drying;
            drying = 0;
            dryReadyAt = -1f;
            Sync();
            Debug.Log("Поленница: сырые поленья досохли (" + stored + "/" + Capacity + ").");
        }

        /// <summary>Put the saved rack back: stock, drying batch and time left.</summary>
        public void Restore(int storedLogs, int dryingLogs, float secondsLeft)
        {
            stored = Mathf.Clamp(storedLogs, 0, Capacity);
            drying = Mathf.Clamp(dryingLogs, 0, Capacity - stored);
            dryReadyAt = drying > 0 ? Time.time + Mathf.Max(0f, secondsLeft) : -1f;
            Sync();
        }

        /// <summary>Called by the scene builder once the log meshes are found.</summary>
        public void Setup(List<Transform> stock)
        {
            logs = stock ?? new List<Transform>();
            stored = logs.Count;
            drying = 0;
            dryReadyAt = -1f;
            Sync();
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

            if (IsEmpty)
            {
                Debug.Log(drying > 0
                    ? "Поленница: сухих нет, сырые ещё сохнут."
                    : "Поленница пуста.");
                return;
            }

            if (hands.held != WoodKind.None && hands.held != WoodKind.DryLog)
            {
                Debug.Log("Руки заняты: сухие поленья берут на свободные руки.");
                return;
            }

            stored--;
            Sync();
            hands.Add(WoodKind.DryLog, 1);
            PlayKnock(0.60f, 1.06f);
            Debug.Log("Поленница: взял сухое полено (" + stored + "/" + Capacity + ").");
        }

        public void SecondaryInteract(InteractionSystem source)
        {
            var hands = source != null ? source.GetComponent<PlayerHands>() : null;
            if (hands == null || hands.held == WoodKind.None || hands.count <= 0)
            {
                Debug.Log("В поленницу кладут поленья.");
                return;
            }

            if (hands.held != WoodKind.DryLog && hands.held != WoodKind.WetLog)
            {
                Debug.Log("В поленницу кладут сухие или сырые поленья.");
                return;
            }

            int free = Capacity - Total;
            if (free <= 0)
            {
                Debug.Log("Поленница полна.");
                return;
            }

            int moved = Mathf.Min(free, hands.count);
            bool wet = hands.held == WoodKind.WetLog;
            hands.Take(hands.held, moved);

            if (wet)
            {
                drying += moved;
                if (dryReadyAt < 0f)
                    dryReadyAt = Time.time + drySeconds;
                Debug.Log("Поленница: положил " + moved + " сырых на сушку (" +
                          drying + " сохнет).");
            }
            else
            {
                stored += moved;
                Debug.Log("Поленница: положил " + moved + " сухих (" +
                          stored + "/" + Capacity + ").");
            }

            Sync();
            PlayKnock(0.55f, 0.92f);
        }

        private void PlayKnock(float volume, float pitch)
        {
            if (audioSource == null)
                return;

            audioSource.pitch = pitch * Random.Range(0.97f, 1.03f);
            audioSource.PlayOneShot(SoundBank.WoodKnock, volume);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        /// <summary>Shows one log mesh per occupied slot.</summary>
        public void Sync()
        {
            if (logs == null)
                return;

            int occupied = Mathf.Clamp(Total, 0, logs.Count);
            for (int i = 0; i < logs.Count; i++)
            {
                var log = logs[i];
                if (log == null)
                    continue;

                bool visible = i < occupied;
                if (log.gameObject.activeSelf != visible)
                    log.gameObject.SetActive(visible);
            }
        }
    }
}
