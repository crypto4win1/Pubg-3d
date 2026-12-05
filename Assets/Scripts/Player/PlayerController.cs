using UnityEngine;
using IronFront.Core;
using IronFront.Combat;

namespace IronFront.Player
{
    /// <summary>
    /// Third-person character controller: walk / run / sprint / jump /
    /// crouch / prone / aim. Movement is camera-relative; the character
    /// rotates toward movement or aim direction. Works with touch joystick
    /// (UI writes into <see cref="ExternalMove"/>) and keyboard.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerController : MonoBehaviour
    {
        public enum Stance { Standing, Crouching, Prone }

        [Header("Speeds (m/s)")]
        public float walkSpeed = 4.5f;
        public float runSpeed = 6.5f;
        public float sprintSpeed = 8.5f;
        public float crouchSpeed = 2.2f;
        public float proneSpeed = 1.2f;
        public float jumpForce = 5.2f;
        public float gravity = -18f;

        public Stance CurrentStance { get; private set; } = Stance.Standing;
        public bool IsAiming { get; set; }
        public bool IsSprinting { get; private set; }
        public bool IsGrounded => _controller.isGrounded;

        /// <summary>Written by the touch joystick UI each frame (x = strafe, y = forward).</summary>
        public Vector2 ExternalMove;
        /// <summary>Written by the touch look area / camera drag.</summary>
        public Vector2 ExternalLook;

        CharacterController _controller;
        PlayerCamera _camera;
        WeaponSystem _weapons;
        float _verticalVelocity;
        float _stanceToggleCooldown;

        void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _camera = GetComponentInChildren<PlayerCamera>(true);
            _weapons = GetComponent<WeaponSystem>();
        }

        void Update()
        {
            if (!GetComponent<PlayerHealth>().IsAlive) return;
            HandleStanceInput();
            HandleMovement();
        }

        void HandleStanceInput()
        {
            _stanceToggleCooldown -= Time.deltaTime;
            var input = IronFrontInput.Instance;
            if (input == null || _stanceToggleCooldown > 0f) return;

            if (input.Crouch.WasPressedThisFrame())
            {
                CurrentStance = CurrentStance == Stance.Crouching ? Stance.Standing : Stance.Crouching;
                _stanceToggleCooldown = 0.3f;
            }
            else if (input.Prone.WasPressedThisFrame())
            {
                CurrentStance = CurrentStance == Stance.Prone ? Stance.Standing : Stance.Prone;
                _stanceToggleCooldown = 0.3f;
            }
            ApplyStanceHeight();
        }

        public void SetStance(Stance stance)
        {
            CurrentStance = stance;
            ApplyStanceHeight();
        }

        /// <summary>Touch jump button calls this (no input action override needed).</summary>
        public void Jump()
        {
            if (_controller != null && _controller.isGrounded) _verticalVelocity = jumpForce;
        }

        void ApplyStanceHeight()
        {
            // CharacterController height/center adapt to stance (camera follows).
            switch (CurrentStance)
            {
                case Stance.Crouching: _controller.height = 1.1f; _controller.center = new Vector3(0, 0.55f, 0); break;
                case Stance.Prone: _controller.height = 0.5f; _controller.center = new Vector3(0, 0.25f, 0); break;
                default: _controller.height = 1.8f; _controller.center = new Vector3(0, 0.9f, 0); break;
            }
        }

        void HandleMovement()
        {
            Vector2 moveInput = ExternalMove;
            var input = IronFrontInput.Instance;
            if (input != null)
            {
                Vector2 kb = input.Move.ReadValue<Vector2>();
                if (kb.sqrMagnitude > 0.01f) moveInput = kb;
                if (input.Jump.WasPressedThisFrame() && _controller.isGrounded)
                    _verticalVelocity = jumpForce;
            }

            bool wantSprint = input != null && input.Sprint != null && input.Sprint.IsPressed();
            IsSprinting = wantSprint && CurrentStance == Stance.Standing && moveInput.y > 0.5f;

            float speed = CurrentStance switch
            {
                Stance.Crouching => crouchSpeed,
                Stance.Prone => proneSpeed,
                _ => IsSprinting ? sprintSpeed : (moveInput.magnitude > 0.1f ? runSpeed : walkSpeed)
            };
            if (IsAiming) speed *= 0.55f;

            // Camera-relative movement
            Transform cam = _camera != null ? _camera.transform : transform;
            Vector3 forward = cam.forward; forward.y = 0; forward.Normalize();
            Vector3 right = cam.right; right.y = 0; right.Normalize();
            Vector3 wishDir = (right * moveInput.x + forward * moveInput.y);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();

            if (wishDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(wishDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 12f);
            }

            _verticalVelocity += gravity * Time.deltaTime;
            Vector3 velocity = wishDir * speed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);
        }

        public float CurrentSpeed => _controller.velocity.magnitude;
    }
}
