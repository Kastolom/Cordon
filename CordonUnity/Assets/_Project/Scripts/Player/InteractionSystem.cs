using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Player
{
    /// <summary>
    /// Raycast interaction with a short hold for reading. Damper and ashpit are
    /// pulled with the mouse (press E, move vertically, press E again).
    /// </summary>
    public class InteractionSystem : MonoBehaviour
    {
        public Camera playerCamera;
        public float range = 2.5f;
        public LayerMask interactionMask = ~0;
        public ThermoregulationSystem thermoregulation;
        public float dragSensitivity = 0.0025f;

        private IInteractable current;
        private float holdTimer;
        private IAxisDrag dragging;
        private FirstPersonController look;

        /// <summary>Interactable currently under the crosshair, or null.</summary>
        public IInteractable Current => current;

        /// <summary>Part being pulled with the mouse right now, or null.</summary>
        public IAxisDrag Dragging => dragging;

        private void Awake()
        {
            look = GetComponent<FirstPersonController>();
        }

        private void Update()
        {
            if (playerCamera == null)
                return;

            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (dragging != null)
            {
                if (mouse != null)
                {
                    float dy = mouse.delta.ReadValue().y;
                    dragging.Value = Mathf.Clamp01(dragging.Value + dy * dragSensitivity);
                }

                if (keyboard != null &&
                    (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
                {
                    EndDrag();
                }

                return;
            }

            IInteractable target = FindTarget();
            if (target != current)
            {
                current?.OnFocusExit();
                current = target;
                current?.OnFocusEnter();
                holdTimer = 0f;
            }

            if (keyboard == null || current == null || !current.CanInteract)
                return;

            if (current is IAxisDrag drag && drag.CanDrag)
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    BeginDrag(drag);
                    return;
                }
            }
            else if (current.IsHold)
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

        private void BeginDrag(IAxisDrag drag)
        {
            dragging = drag;
            if (look != null)
                look.lookEnabled = false;
            Debug.Log("Тяни мышью по вертикали: " + drag.DragLabel +
                      " " + Mathf.RoundToInt(drag.Value * 100f) + "%");
        }

        private void EndDrag()
        {
            if (dragging != null)
                Debug.Log(dragging.DragLabel + ": " +
                          Mathf.RoundToInt(dragging.Value * 100f) + "%");
            dragging = null;
            if (look != null)
                look.lookEnabled = true;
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
            EndDrag();
        }
    }
}
