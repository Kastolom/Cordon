using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    public enum StovePartType
    {
        FireDoor,
        Ashpit,
        Damper
    }

    /// <summary>
    /// Physical stove part that reacts to E. The fire door loads a log,
    /// the ashpit and damper toggle their state.
    /// </summary>
    public class StovePart : MonoBehaviour, IInteractable, ISecondaryInteractable, IAxisDrag
    {
        public StoveController stove;
        public StovePartType part;
        public Highlightable highlight;

        public bool CanInteract => stove != null;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        /// <summary>R cleans the ashpit, but only when the drawer is pulled out.</summary>
        public bool CanSecondary =>
            part == StovePartType.Ashpit && stove != null && stove.ashpitOpen > 0.5f;

        /// <summary>Damper and ashpit are pulled with the mouse, not toggled.</summary>
        public bool CanDrag =>
            stove != null && (part == StovePartType.Damper || part == StovePartType.Ashpit);

        public string DragLabel => part == StovePartType.Damper ? "вьюшка" : "зольник";

        public float Value
        {
            get
            {
                if (stove == null)
                    return 0f;
                return part == StovePartType.Damper ? stove.damperOpen : stove.ashpitOpen;
            }
            set
            {
                if (stove == null)
                    return;

                float clamped = UnityEngine.Mathf.Clamp01(value);
                if (part == StovePartType.Damper)
                    stove.damperOpen = clamped;
                else
                    stove.ashpitOpen = clamped;
            }
        }

        public void SecondaryInteract(InteractionSystem source)
        {
            if (CanSecondary)
                stove.CleanAsh();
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
            if (stove == null)
                return;

            switch (part)
            {
                case StovePartType.FireDoor:
                    stove.SetDoor(!stove.doorOpen);
                    Debug.Log(stove.doorOpen
                        ? "Печь: дверца открыта."
                        : "Печь: дверца закрыта.");
                    break;
                case StovePartType.Ashpit:
                    stove.ToggleAshpit();
                    break;
                case StovePartType.Damper:
                    stove.ToggleDamper();
                    break;
            }
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Stove parts are tap-only.
        }
    }
}
