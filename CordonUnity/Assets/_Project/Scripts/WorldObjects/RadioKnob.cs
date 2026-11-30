using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Turning a radio knob with the mouse: E on the knob, move up or down,
    /// E again to let go. The mesh rotates around its own axis.
    /// </summary>
    public class RadioKnob : MonoBehaviour, IInteractable, IAxisDrag
    {
        public FieldRadio radio;
        public Transform knob;
        public bool isTuning = true;
        public float turnDegrees = 300f;

        private Quaternion baseRotation;

        public bool CanInteract => radio != null;
        public bool IsHold => false;
        public float HoldDuration => 0f;
        public bool CanDrag => radio != null;
        public string DragLabel => isTuning ? "частота" : "громкость";

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            // The drag starts through IAxisDrag in InteractionSystem.
        }

        public void OnHoldComplete(InteractionSystem source)
        {
        }

        public float Value
        {
            get
            {
                if (radio == null)
                    return 0f;
                return isTuning ? radio.tuning : radio.volume;
            }
            set
            {
                if (radio == null)
                    return;

                float clamped = Mathf.Clamp01(value);
                if (isTuning)
                    radio.tuning = clamped;
                else
                    radio.volume = clamped;
            }
        }

        private void Start()
        {
            if (knob != null)
                baseRotation = knob.localRotation;
        }

        private void Update()
        {
            if (knob == null)
                return;

            knob.localRotation = baseRotation *
                Quaternion.Euler(0f, -Value * turnDegrees, 0f);
        }
    }
}
