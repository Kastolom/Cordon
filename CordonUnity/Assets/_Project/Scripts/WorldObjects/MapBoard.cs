using Cordon.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Clipboard map on the cabin table. Hold E to unfold the map overlay;
    /// Esc folds it back, or look at the board and hold E again.
    /// </summary>
    public class MapBoard : MonoBehaviour, IInteractable
    {
        public Highlightable highlight;
        public float holdDuration = 1f;

        /// <summary>Map currently drawn by the HUD, or null.</summary>
        public static MapBoard Open { get; private set; }

        public bool IsOpen => Open == this;

        private float ignoreInputUntil;

        public bool CanInteract => true;
        public bool IsHold => true;
        public float HoldDuration => holdDuration;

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
            // The map is a hold action.
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            if (IsOpen)
                Close();
            else
                OpenBoard();
        }

        private void OpenBoard()
        {
            if (Open != null)
                Open.Close();

            Open = this;
            ignoreInputUntil = Time.unscaledTime + 0.25f;
        }

        public void Close()
        {
            if (Open == this)
                Open = null;
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < ignoreInputUntil)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Close();
        }

        private void OnDisable()
        {
            Close();
        }
    }
}
