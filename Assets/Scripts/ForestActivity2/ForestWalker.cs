using UnityEngine;
using UnityEngine.InputSystem;

namespace Magasa.Forest
{
    [DisallowMultipleComponent]
    public sealed class ForestWalker : MonoBehaviour
    {
        private const float WalkSpeed = 4.1f;
        private const float RunSpeed = 6.3f;
        private const float GuardSpeed = 2.25f;
        private const float LookSensitivity = 0.105f;
        private const float Gravity = -23f;
        private const float JumpSpeed = 5.9f;
        private const float JumpBufferSeconds = .12f;
        private const float LedgeGraceSeconds = .09f;
        private const float DodgeDuration = .32f;
        private const float DodgeRecovery = .68f;
        private const float DodgeSpeed = 9.5f;
        private static readonly Vector3 ShoulderViewOffset = new Vector3(.52f, .18f, -3.2f);

        private CharacterController body;
        private float cameraPitch, cameraYaw, verticalSpeed;
        private Vector3 movement;
        private float jumpBufferRemaining, ledgeGraceRemaining;
        private float cameraOffsetFraction = 1f;
        private bool playing, shieldRaised;
        private Vector3 dodgeDirection;
        private float dodgeLeft, dodgeReadyAt, remainingTurnDegrees;
        private Transform cameraPivot;
        internal Transform View { get; private set; }
        internal bool Running { get; private set; }
        internal bool Dodging => dodgeLeft > 0f;
        internal bool Defending => playing && shieldRaised && !Dodging && body.isGrounded;
        internal bool Evading => dodgeLeft > .12f && body.isGrounded;
        internal float DodgeProgress => Dodging ? 1f - dodgeLeft / DodgeDuration : 0f;
        internal float DodgeSide => Vector3.Dot(transform.right, dodgeDirection);
        internal float DodgeForward => Vector3.Dot(transform.forward, dodgeDirection);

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
            jumpBufferRemaining = ledgeGraceRemaining = 0f;
            dodgeLeft = dodgeReadyAt = remainingTurnDegrees = 0f;
            cameraOffsetFraction = 1f;
            movement = Vector3.zero;
            Running = false;
            ApplyViewRotation();
            body.enabled = true;
        }

        internal void SetPlaying(bool active)
        {
            playing = active;
            shieldRaised = Running = false;
            if (active) SetCursor(true);
        }

        private void Update()
        {
            if (!playing || !body) return;
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) return;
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
            }
            StepLook(Time.deltaTime);
            StepMotion(ReadMovement(keys), keys != null && keys.leftShiftKey.isPressed,
                keys != null && keys.spaceKey.wasPressedThisFrame,
                keys != null && keys.spaceKey.isPressed, Time.deltaTime);
        }

        internal bool ReadCombatMovement(Keyboard keys)
        {
            if (keys == null || !playing) return false;
            if (keys.leftCtrlKey.wasPressedThisFrame && TryDodge(ReadMovement(keys), Time.time))
                return true;
            if (keys.qKey.wasPressedThisFrame) TryQuickTurn();
            return false;
        }

        internal void SetGuard(bool raised) => shieldRaised = raised;

        internal bool Blocks(Vector3 attackOrigin)
        {
            Vector3 direction = ForestSession.Horizontal(attackOrigin - transform.position);
            return Defending && direction.sqrMagnitude > .001f &&
                Vector3.Dot(transform.forward, direction.normalized) >= .5f;
        }

        internal bool TryQuickTurn()
        {
            if (!playing || Dodging || remainingTurnDegrees > 0f) return false;
            remainingTurnDegrees = 180f;
            return true;
        }

        internal bool TryDodge(Vector2 input, float now)
        {
            if (!playing || !body.isGrounded || Dodging || now < dodgeReadyAt) return false;

            // Sin dirección, retrocede. Con WASD, se aparta en esa dirección.
            if (input.sqrMagnitude < .01f) input = Vector2.down;
            dodgeDirection = (transform.right * input.x + transform.forward * input.y).normalized;
            dodgeLeft = DodgeDuration;
            dodgeReadyAt = now + DodgeRecovery;
            jumpBufferRemaining = 0f;
            return true;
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
            if (Dodging)
            {
                StepDodge(dt);
                return;
            }

            bool guarding = Defending;
            Running = !guarding && wantsToRun && input.y > 0f;
            input = Vector2.ClampMagnitude(input, 1f);
            float speedOnFoot = guarding ? GuardSpeed : Running ? RunSpeed : WalkSpeed;
            Vector3 desired = (transform.right * input.x + transform.forward * input.y) * speedOnFoot;
            float acceleration = input.sqrMagnitude > .01f ? (body.isGrounded ? 28f : 17f) : 33f;
            movement = Vector3.MoveTowards(movement, desired, acceleration * dt);
            UpdateJump(pressedJump, heldJump, dt);
            CollisionFlags collision = body.Move((movement + Vector3.up * verticalSpeed) * dt);
            if ((collision & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        }

        private void StepDodge(float dt)
        {
            Running = false;
            UpdateJump(false, false, dt);
            float stepSeconds = Mathf.Min(dodgeLeft, dt);
            float speed = DodgeSpeed * Mathf.Lerp(.35f, 1f, dodgeLeft / DodgeDuration);
            body.Move(dodgeDirection * (speed * stepSeconds) + Vector3.up * (verticalSpeed * dt));
            movement = dodgeDirection * (WalkSpeed * .5f);
            dodgeLeft = Mathf.Max(0f, dodgeLeft - dt);
        }

        private void UpdateJump(bool pressed, bool held, float dt)
        {
            jumpBufferRemaining = pressed ? JumpBufferSeconds : Mathf.Max(0f, jumpBufferRemaining - dt);
            if (body.isGrounded && verticalSpeed <= 0f)
            {
                ledgeGraceRemaining = LedgeGraceSeconds;
                verticalSpeed = -2.5f;
            }
            else ledgeGraceRemaining = Mathf.Max(0f, ledgeGraceRemaining - dt);

            // Un toque antes de aterrizar cuenta; soltar pronto deja un salto corto.
            if (jumpBufferRemaining > 0f && ledgeGraceRemaining > 0f)
            {
                verticalSpeed = JumpSpeed;
                jumpBufferRemaining = ledgeGraceRemaining = 0f;
            }
            if (!held && verticalSpeed > 2.6f) verticalSpeed = 2.6f;
            verticalSpeed = Mathf.Max(verticalSpeed + Gravity * dt, -28f);
        }

        internal void StepLook(float dt)
        {
            float turn = Mathf.Min(remainingTurnDegrees, 880f * dt);
            remainingTurnDegrees -= turn;
            cameraYaw = Mathf.Repeat(cameraYaw + turn, 360f);
            ApplyViewRotation();
        }

        private void ApplyViewRotation()
        {
            transform.rotation = Quaternion.Euler(0f, cameraYaw, 0f);
            cameraPivot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (!cameraPivot || !View) return;
            Vector3 cast = cameraPivot.TransformDirection(ShoulderViewOffset);
            float available = 1f;
            if (Physics.SphereCast(cameraPivot.position, 0.17f, cast.normalized, out RaycastHit hit,
                cast.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                available = Mathf.Max(.08f, (hit.distance - .14f) / cast.magnitude);
            // Entra enseguida al tocar un árbol; vuelve atrás suavemente al dejarlo.
            cameraOffsetFraction = available < cameraOffsetFraction ? available :
                Mathf.MoveTowards(cameraOffsetFraction, available, 3.5f * Time.deltaTime);
            View.localPosition = ShoulderViewOffset * cameraOffsetFraction;
        }

        private static void SetCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
