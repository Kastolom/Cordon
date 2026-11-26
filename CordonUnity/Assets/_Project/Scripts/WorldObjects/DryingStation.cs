using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Drying rack by the stove: E leaves wet logs there, they dry for one
    /// in-game day, then E takes dry logs back.
    /// </summary>
    public class DryingStation : MonoBehaviour, IInteractable
    {
        [Tooltip("One in-game day at the default 600 s day length.")]
        public float drySeconds = 600f;

        public Highlightable highlight;

        private int dryingCount;
        private float readyAt = -1f;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public int DryingCount => dryingCount;
        public bool IsReady => dryingCount > 0 && Time.time >= readyAt;
        public float SecondsLeft => dryingCount > 0 ? Mathf.Max(0f, readyAt - Time.time) : 0f;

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

            if (dryingCount > 0)
            {
                if (Time.time < readyAt)
                {
                    Debug.Log("Поленья ещё сохнут.");
                    return;
                }

                hands.Add(WoodKind.DryLog, dryingCount);
                Debug.Log("Сушка: забрал " + dryingCount + " сухих поленьев.");
                dryingCount = 0;
                readyAt = -1f;
                return;
            }

            if (!hands.Has(WoodKind.WetLog))
            {
                Debug.Log("На сушку кладут сырые поленья.");
                return;
            }

            dryingCount = hands.count;
            hands.Take(WoodKind.WetLog, dryingCount);
            readyAt = Time.time + drySeconds;
            Debug.Log("Сушка: уложено " + dryingCount + " поленьев.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
