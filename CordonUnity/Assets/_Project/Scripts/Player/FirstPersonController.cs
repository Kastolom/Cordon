using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Player
{
    /// <summary>
    /// Minimal first-person controller for the cabin prototype.
    /// Uses the new Input System (the project has activeInputHandler = New).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 2.2f;
        public float runSpeed = 4.2f;
        public float crouchSpeed = 1.2f;
        public float mouseSensitivity = 0.08f;
        public float gravity = -9.81f;
        public float jumpHeight = 0.7f;

        [Header("Body")]
        public float standHeight = 1.8f;
        public float crouchHeight = 1.2f;
        public float standEyeHeight = 1.65f;
        public float crouchEyeHeight = 1.05f;

        [Header("References")]
        public Transform cameraPivot;

        [Tooltip("Disable while the player pulls a damper or ashpit with the mouse.")]
        [System.NonSerialized]
        public bool lookEnabled = true;

        [Tooltip("1 = normal. Reduced by hypothermia.")]
        [System.NonSerialized]
        public float speedMultiplier = 1f;

        [Tooltip("0..1 shiver strength, shakes the camera slightly.")]
        [System.NonSerialized]
        public float shiver;

        public bool IsRunning { get; private set; }
        public float CurrentSpeed { get; private set; }
        public float MovementLoad => Mathf.Clamp01(CurrentSpeed / Mathf.Max(0.1f, runSpeed));

        private CharacterController controller;
        private float yaw;
        private float pitch;
        private float verticalVelocity;
        private float currentEyeHeight;
        private float mouseIgnoreUntil;
        private bool mouseLookEnabled;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot != null)
                currentEyeHeight = cameraPivot.localPosition.y;
        }

        private void Start()
        {
            LockCursor(true);
            mouseLookEnabled = false;
            yaw = transform.eulerAngles.y;
            pitch = cameraPivot != null ? cameraPivot.localEulerAngles.x : 0f;
        }

        private void OnDisable()
        {
            LockCursor(false);
        }

        /// <summary>Return from a menu: capture the cursor and enable mouse look.</summary>
        public void LockForPlay()
        {
            LockCursor(true);
            mouseLookEnabled = true;
        }

        /// <summary>Move the player to a saved spot and point the view along yaw.</summary>
        public void Teleport(Vector3 position, float yawDegrees)
        {
            if (controller != null)
                controller.enabled = false;

            transform.position = position;
            yaw = yawDegrees;
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            verticalVelocity = 0f;

            if (cameraPivot != null)
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            if (controller != null)
                controller.enabled = true;
        }

        /// <summary>Move the player away from a hit without touching look or gravity.</summary>
        public void Knockback(Vector3 direction, float distance)
        {
            if (controller == null || !controller.enabled)
                return;

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f)
                return;

            controller.Move(direction.normalized * distance);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null)
                return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                LockCursor(false);
                mouseLookEnabled = false;
            }

            if (Cursor.lockState != CursorLockMode.Locked &&
                mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor(true);
                mouseLookEnabled = true;
            }
            else if (Cursor.lockState == CursorLockMode.Locked &&
                     mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                mouseLookEnabled = true;
            }

            if (lookEnabled && mouseLookEnabled && mouse != null &&
                Cursor.lockState == CursorLockMode.Locked &&
                Time.unscaledTime >= mouseIgnoreUntil)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude > 2500f)
                    delta = Vector2.zero;

                yaw += delta.x * mouseSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -85f, 85f);
                transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                if (cameraPivot != null)
                {
                    float shake = Mathf.Clamp01(shiver) * 0.8f;
                    float jx = (Mathf.PerlinNoise(Time.time * 17f, 0.31f) - 0.5f) * shake;
                    float jz = (Mathf.PerlinNoise(0.73f, Time.time * 15f) - 0.5f) * shake;
                    cameraPivot.localRotation = Quaternion.Euler(pitch + jx, 0f, jz * 0.7f);
                }
            }

            bool crouch = keyboard.leftCtrlKey.isPressed;
            bool run = keyboard.leftShiftKey.isPressed && !crouch;

            Vector2 input = Vector2.zero;
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            input = Vector2.ClampMagnitude(input, 1f);

            float speed = crouch ? crouchSpeed : run ? runSpeed : walkSpeed;
            speed *= Mathf.Clamp01(speedMultiplier);
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;
            CurrentSpeed = move.magnitude;
            IsRunning = run && input.sqrMagnitude > 0.01f;

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;

            if (controller.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((move + Vector3.up * verticalVelocity) * Time.deltaTime);

            float targetHeight = crouch ? crouchHeight : standHeight;
            float targetEye = crouch ? crouchEyeHeight : standEyeHeight;
            controller.height = Mathf.MoveTowards(controller.height, targetHeight, Time.deltaTime * 3f);
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);
            currentEyeHeight = Mathf.MoveTowards(currentEyeHeight, targetEye, Time.deltaTime * 2.5f);
            if (cameraPivot != null)
                cameraPivot.localPosition = new Vector3(0f, currentEyeHeight, 0f);
        }

        private void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
            if (locked)
                mouseIgnoreUntil = Time.unscaledTime + 0.25f;
        }
    }
}
