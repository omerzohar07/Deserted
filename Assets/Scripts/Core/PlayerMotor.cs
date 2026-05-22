// Deserted/Core/PlayerMotor.cs
// Handles ALL player movement. No combat, no health — pure locomotion.
// Juice hooks are events: subscribe in JuiceManager, never hard-couple here.
// Unity 2022 LTS compatible.

using UnityEngine;
using System;

namespace Deserted.Core
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMotor : MonoBehaviour
    {
        // ─────────────────────────────────────────────
        //  Config
        // ─────────────────────────────────────────────
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 6f;

        [Header("Dash")]
        [SerializeField] private float dashSpeed    = 20f;
        [SerializeField] private float dashDuration = 0.14f;
        [SerializeField] private float dashCooldown = 0.75f;

        // ─────────────────────────────────────────────
        //  Juice Events — subscribe in JuiceManager
        // ─────────────────────────────────────────────
        public event Action            OnMovementStarted;
        public event Action            OnMovementStopped;
        public event Action<Vector2>   OnFacingChanged;
        public event Action<Vector2>   OnDashStarted;  // passes dash direction
        public event Action            OnDashEnded;
        public event Action            OnDashDenied;   // on-cooldown press — UI feedback hook

        // ─────────────────────────────────────────────
        //  State (read-only for other systems)
        // ─────────────────────────────────────────────
        public Vector2 FacingDirection { get; private set; } = Vector2.right;
        public bool    IsMoving        { get; private set; }
        public bool    IsDashing       { get; private set; }
        public Vector2 DashDirection   { get; private set; }
        public float   SpeedNormalized => _rb.velocity.magnitude / moveSpeed;

        // ─────────────────────────────────────────────
        //  Private
        // ─────────────────────────────────────────────
        private Rigidbody2D    _rb;
        private IInputProvider _input;

        private Vector2 _moveInput;
        private Vector2 _dashDir;
        private float   _dashTimer;
        private float   _dashCooldownTimer;
        private bool    _wasMoving;

        // ─────────────────────────────────────────────
        //  Init
        // ─────────────────────────────────────────────
        private void Awake()
        {
            _rb    = GetComponent<Rigidbody2D>();
            _input = GetComponent<IInputProvider>()
                     ?? gameObject.AddComponent<KeyboardInputProvider>();

            ConfigureRigidbody();
        }

        private void ConfigureRigidbody()
        {
            _rb.gravityScale           = 0f;
            _rb.freezeRotation         = true;
            _rb.drag                   = 0f;   // Zero friction — instant stops
            _rb.angularDrag            = 0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation          = RigidbodyInterpolation2D.Interpolate;
        }

        // ─────────────────────────────────────────────
        //  Loop
        // ─────────────────────────────────────────────
        private void Update()
        {
            GatherInput();
            TickCooldown();
            TryInitiateDash();
        }

        private void FixedUpdate()
        {
            if (IsDashing)
                TickDash();
            else
                ApplyLocomotion();
        }

        // ─────────────────────────────────────────────
        //  Input
        // ─────────────────────────────────────────────
        private void GatherInput()
        {
            _moveInput = _input.GetMoveInput().normalized;

            // Facing — only update while moving so idle preserves last direction
            if (_moveInput.sqrMagnitude > 0.01f && _moveInput != FacingDirection)
            {
                FacingDirection = _moveInput;
                OnFacingChanged?.Invoke(FacingDirection);
            }

            // Movement start / stop events for juice (dust, footsteps, etc.)
            bool movingNow = _moveInput.sqrMagnitude > 0.01f;
            if ( movingNow && !_wasMoving) OnMovementStarted?.Invoke();
            if (!movingNow &&  _wasMoving) OnMovementStopped?.Invoke();

            IsMoving   = movingNow;
            _wasMoving = movingNow;
        }

        // ─────────────────────────────────────────────
        //  Locomotion
        // ─────────────────────────────────────────────
        private void ApplyLocomotion()
        {
            // Direct velocity assignment = zero input lag, zero friction drift
            _rb.velocity = _moveInput * moveSpeed;
        }

        // ─────────────────────────────────────────────
        //  Dash
        // ─────────────────────────────────────────────
        private void TickCooldown()
        {
            if (_dashCooldownTimer > 0f)
                _dashCooldownTimer -= Time.deltaTime;
        }

        private void TryInitiateDash()
        {
            if (!_input.GetDashInput()) return;

            if (IsDashing || _dashCooldownTimer > 0f)
            {
                OnDashDenied?.Invoke(); // flash cooldown indicator, controller rumble denial pulse
                return;
            }

            // Dash in move direction; if standing still, dash in facing direction
            _dashDir           = _moveInput.sqrMagnitude > 0.01f ? _moveInput : FacingDirection;
            DashDirection      = _dashDir;
            IsDashing          = true;
            _dashTimer         = dashDuration;
            _dashCooldownTimer = dashCooldown;

            OnDashStarted?.Invoke(_dashDir); // JuiceManager: afterimage, trail, haptic burst
        }

        private void TickDash()
        {
            _dashTimer -= Time.fixedDeltaTime;
            _rb.velocity = _dashDir * dashSpeed;

            if (_dashTimer <= 0f)
            {
                IsDashing = false;
                OnDashEnded?.Invoke(); // JuiceManager: trail fade, land thud, dust pop
            }
        }

        // ─────────────────────────────────────────────
        //  Public API — called by external systems
        // ─────────────────────────────────────────────

        /// <summary>Knockback from explosions, enemy slams, etc.</summary>
        public void ApplyImpulse(Vector2 force)
        {
            _rb.AddForce(force, ForceMode2D.Impulse);
        }

        /// <summary>Used by slow/stun status effects. Pass 1.0 to restore full speed.</summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            moveSpeed = Mathf.Max(0f, moveSpeed * multiplier);
        }
    }
}
