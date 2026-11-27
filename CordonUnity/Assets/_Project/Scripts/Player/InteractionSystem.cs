using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Player
{
    /// <summary>
    /// Raycast interaction with a short hold for reading. No text prompts:
    /// the focused physical part gets a subtle emission highlight.
    /// </summary>
    public class InteractionSystem : MonoBehaviour
    {
        public Camera playerCamera;
        public float range = 2.5f;
        public LayerMask interactionMask = ~0;
        public ThermoregulationSystem thermoregulation;

        /// <summary>Interactable currently under the crosshair, or null.</summary>
        public IInteractable Current => current;

        private IInteractable current;
        private float holdTimer;

        private void Update()
        {
            if (playerCamera == null)
                return;

            IInteractable target = FindTarget();
            if (target != current)
            {
                current?.OnFocusExit();
                current = target;
                current?.OnFocusEnter();
                holdTimer = 0f;
            }

            var keyboard = Keyboard.current;
            if (keyboard == null || current == null || !current.CanInteract)
                return;

            if (current.IsHold)
            {
                if (keyboard.eKey.isPressed)
                {
                    float numbness = thermoregulation != null ? thermoregulation.HandNumbness : 0f;
                    float duration = Mathf.Max(0.15f, current.HoldDuration * (1f + numbness * 1.5f));
                    holdTimer += Time.deltaTime / duration;
                    if (holdTimer >= 1f)
                    {
                        current.OnHoldComplete(this);
                        holdTimer = 0f;
                    }
                }
                else
                {
                    holdTimer = 0f;
                }
            }
            else if (keyboard.eKey.wasPressedThisFrame)
            {
                current.Interact(this);
            }

            if (keyboard.rKey.wasPressedThisFrame &&
                current is ISecondaryInteractable secondary &&
                secondary.CanSecondary)
            {
                secondary.SecondaryInteract(this);
            }
        }

        private IInteractable FindTarget()
        {
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            RaycastHit[] hits = Physics.RaycastAll(
                ray, range, interactionMask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null)
                    continue;
                var hitTransform = hit.collider.transform;
                if (hitTransform == transform.root || hitTransform.IsChildOf(transform.root))
                    continue;

                // The first non-player collision occludes everything behind it.
                return hit.collider.GetComponentInParent<IInteractable>();
            }

            return null;
        }

        private void OnDisable()
        {
            current?.OnFocusExit();
            current = null;
            holdTimer = 0f;
        }
    }
}
