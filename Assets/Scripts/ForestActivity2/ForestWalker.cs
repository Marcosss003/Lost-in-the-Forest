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

        private CharacterController body;
        private float cameraPitch, cameraYaw, verticalSpeed;
        private Vector3 movement;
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
            { Running = false; SetCursor(false); return; }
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
            Vector2 input = Vector2.zero;
            if (keys != null)
            {
                input.x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f)
                      - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
                input.y = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f)
                      - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
            }

            Running = keys != null && keys.leftShiftKey.isPressed && input.y > 0f;
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) *
                              (Running ? RunSpeed : WalkSpeed);
            movement = Vector3.MoveTowards(movement, desired, 27f * Time.deltaTime);
            if (body.isGrounded && verticalSpeed < 0f)
                verticalSpeed = keys != null && keys.spaceKey.wasPressedThisFrame ? 5.2f : -2.5f;
            verticalSpeed = Mathf.Max(verticalSpeed + Gravity * Time.deltaTime, -28f);
            body.Move((movement + Vector3.up * verticalSpeed) * Time.deltaTime);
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
            if (Physics.SphereCast(cameraPivot.position, 0.17f, cast.normalized, out RaycastHit hit,
                cast.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                offset *= Mathf.Max(0.08f, (hit.distance - 0.14f) / cast.magnitude);
            View.localPosition = offset;
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
