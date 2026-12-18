using UnityEngine;
using UnityEngine.InputSystem;

namespace Magasa.Forest
{
    [DisallowMultipleComponent]
    public sealed class ForestWalker : MonoBehaviour
    {
        private const float WalkSpeed = 4.1f;
        private const float RunSpeed = 6.3f;
        private const float LookSensitivity = 0.105f;
        private const float Gravity = -23f;
        private const float JumpSpeed = 5.9f;
        private const float JumpBufferSeconds = .12f;
        private const float LedgeGraceSeconds = .09f;

        private CharacterController body;
        private float cameraPitch, cameraYaw, verticalSpeed;
        private Vector3 movement;
        private float jumpBuffer, ledgeGrace;
        private float cameraDistance = 1f;
        private bool playing;
        private Transform cameraPivot;
        internal Transform View { get; private set; }
        internal bool Running { get; private set; }

        internal void Configure(CharacterController controller, Transform camera)
        {
            body = controller;
            View = camera;
            cameraPivot = new GameObject("Pivote de cámara").transform;
            cameraPivot.SetParent(transform, false);
            cameraPivot.localPosition = Vector3.up * 1.52f;
            camera.SetParent(cameraPivot, false);
            camera.localRotation = Quaternion.identity;
        }

        internal void Place(Vector3 position, Vector3 forward)
        {
            body.enabled = false;
            transform.position = position;
            cameraYaw = forward.sqrMagnitude > 0.001f ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : 0f;
            cameraPitch = 8f;
            verticalSpeed = -2f;
            jumpBuffer = ledgeGrace = 0f;
            cameraDistance = 1f;
            movement = Vector3.zero;
            Running = false;
            ApplyLook();
            body.enabled = true;
        }

        internal void SetPlaying(bool active)
        {
            playing = active;
            Running = false;
            if (active) SetCursor(true);
        }

        private void Update()
        {
            if (!playing || !body) return;
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                Running = false;
                SetCursor(false);
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                Running = false;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) SetCursor(true);
                return;
            }

            if (mouse != null)
            {
                Vector2 delta = mouse.delta.ReadValue() * LookSensitivity;
                cameraYaw = Mathf.Repeat(cameraYaw + delta.x, 360f);
                cameraPitch = Mathf.Clamp(cameraPitch - delta.y, -79f, 79f);
                ApplyLook();
            }
            StepMotion(ReadMovement(keys), keys != null && keys.leftShiftKey.isPressed,
                keys != null && keys.spaceKey.wasPressedThisFrame,
                keys != null && keys.spaceKey.isPressed, Time.deltaTime);
        }

        private static Vector2 ReadMovement(Keyboard keys)
        {
            if (keys == null) return Vector2.zero;

            float right = keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f;
            float left = keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f;
            float forward = keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f;
            float backward = keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f;
            return new Vector2(right - left, forward - backward);
        }

        internal void StepMotion(Vector2 input, bool wantsToRun, bool pressedJump, bool heldJump, float dt)
        {
            if (dt <= 0f) return;
            Running = wantsToRun && input.y > 0f;
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) *
                (Running ? RunSpeed : WalkSpeed);
            float acceleration = input.sqrMagnitude > .01f ? (body.isGrounded ? 28f : 17f) : 33f;
            movement = Vector3.MoveTowards(movement, desired, acceleration * dt);
            UpdateJump(pressedJump, heldJump, dt);
            CollisionFlags collision = body.Move((movement + Vector3.up * verticalSpeed) * dt);
            if ((collision & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        }

        private void UpdateJump(bool pressed, bool held, float dt)
        {
            jumpBuffer = pressed ? JumpBufferSeconds : Mathf.Max(0f, jumpBuffer - dt);
            if (body.isGrounded && verticalSpeed <= 0f)
            {
                ledgeGrace = LedgeGraceSeconds;
                verticalSpeed = -2.5f;
            }
            else ledgeGrace = Mathf.Max(0f, ledgeGrace - dt);

            // Un toque antes de aterrizar cuenta; soltar pronto deja un salto corto.
            if (jumpBuffer > 0f && ledgeGrace > 0f)
            {
                verticalSpeed = JumpSpeed;
                jumpBuffer = ledgeGrace = 0f;
            }
            if (!held && verticalSpeed > 2.6f) verticalSpeed = 2.6f;
            verticalSpeed = Mathf.Max(verticalSpeed + Gravity * dt, -28f);
        }

        private void ApplyLook()
        {
            transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
            cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (!cameraPivot || !View) return;
            Vector3 offset = new Vector3(0.52f, 0.18f, -3.2f);
            Vector3 cast = cameraPivot.TransformDirection(offset);
            float available = 1f;
            if (Physics.SphereCast(cameraPivot.position, 0.17f, cast.normalized, out RaycastHit hit,
                cast.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                available = Mathf.Max(.08f, (hit.distance - .14f) / cast.magnitude);
            // Entra enseguida al tocar un árbol; vuelve atrás suavemente al dejarlo.
            cameraDistance = available < cameraDistance ? available :
                Mathf.MoveTowards(cameraDistance, available, 3.5f * Time.deltaTime);
            View.localPosition = offset * cameraDistance;
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
