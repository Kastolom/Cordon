using System.Collections.Generic;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Firewood rack: dry log storage. Every visible log mesh is one log in
    /// stock, so the shelf empties as the player takes logs and refills when
    /// dry logs are put back.
    /// </summary>
    public class FirewoodRack : MonoBehaviour, IInteractable, ISecondaryInteractable
    {
        [Tooltip("Log meshes, one per stored log. Filled by CordonGameplaySetup.")]
        public List<Transform> logs = new List<Transform>();

        [Tooltip("How many logs are in the rack right now.")]
        public int stored;

        public Highlightable highlight;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public int Capacity => logs.Count;
        public bool IsEmpty => stored <= 0;
        public bool CanSecondary => stored < Capacity;

        private void Start()
        {
            Sync();
        }

        /// <summary>Called by the scene builder once the log meshes are found.</summary>
        public void Setup(List<Transform> stock)
        {
            logs = stock ?? new List<Transform>();
            stored = logs.Count;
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
                Debug.Log("Дровница пуста.");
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
            Debug.Log("Дровница: взял сухое полено (" + stored + "/" + Capacity + ").");
        }

        public void SecondaryInteract(InteractionSystem source)
        {
            var hands = source != null ? source.GetComponent<PlayerHands>() : null;
            if (hands == null || hands.held != WoodKind.DryLog || hands.count <= 0)
            {
                Debug.Log("В дровницу кладут сухие поленья.");
                return;
            }

            int free = Capacity - stored;
            if (free <= 0)
            {
                Debug.Log("Дровница полна.");
                return;
            }

            int moved = Mathf.Min(free, hands.count);
            hands.Take(WoodKind.DryLog, moved);
            stored += moved;
            Sync();
            Debug.Log("Дровница: положил " + moved + " сухих (" + stored + "/" + Capacity + ").");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        /// <summary>Shows exactly <see cref="stored"/> log meshes.</summary>
        public void Sync()
        {
            if (logs == null)
                return;

            for (int i = 0; i < logs.Count; i++)
            {
                var log = logs[i];
                if (log == null)
                    continue;

                bool visible = i < stored;
                if (log.gameObject.activeSelf != visible)
                    log.gameObject.SetActive(visible);
            }
        }
    }
}
