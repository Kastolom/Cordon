using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>Vernier of the "Angara": E, drag with the mouse, E to let go.</summary>
    public class TransmitterTuning : MonoBehaviour, IInteractable, IAxisDrag
    {
        public TransmitterController transmitter;
        public Transform knob;
        public float turnDegrees = 300f;

        private Quaternion baseRotation;

        public bool CanInteract => transmitter != null;
        public bool IsHold => false;
        public float HoldDuration => 0f;
        public bool CanDrag => transmitter != null;
        public string DragLabel => "частота";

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
            get => transmitter != null ? transmitter.tuning : 0f;
            set
            {
                if (transmitter != null)
                    transmitter.tuning = Mathf.Clamp01(value);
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
