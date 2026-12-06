using UnityEngine;

namespace Sukiboys.Movement
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class TopDownMover : MonoBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float moveSpeed = 5.5f;
        [SerializeField] private float sprintMultiplier = 1.45f;
        [SerializeField] private float acceleration = 45f;

        [Header("Facing Visual")]
        [SerializeField] private Transform facingPivot;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private bool _isSprinting;
        private Vector2 _aimDirection = Vector2.right;
        private Vector2 _aimPoint;
        private bool _hasAimPoint;
        private float _knockbackTimer;
        private bool _launched;

        public float MoveSpeed => moveSpeed;
        public float SprintMultiplier => sprintMultiplier;
        public Vector2 MoveInput => _moveInput;
        public bool IsSprinting => _isSprinting && _moveInput.sqrMagnitude > 0.001f;
        public Vector2 AimDirection => _aimDirection;
        public Vector2 CurrentTargetVelocity => ComputeTargetVelocity(_moveInput, _isSprinting);
        /// <summary>World point being aimed at (e.g. the mouse), when one was supplied via SetAimPoint.</summary>
        public Vector2 AimPoint => _aimPoint;
        public bool HasAimPoint => _hasAimPoint;
        public bool IsKnockedBack => _knockbackTimer > 0f;
        /// <summary>How fast a knockback slows down, in units/s^2.</summary>
        public float KnockbackDeceleration => acceleration * 0.5f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        public void Configure(float speed, float sprintMult, Transform pivot = null)
        {
            moveSpeed = speed;
            sprintMultiplier = sprintMult;
            if (pivot != null)
            {
                facingPivot = pivot;
            }
        }

        public void SetFacingPivot(Transform pivot)
        {
            facingPivot = pivot;
            ApplyFacingRotation();
        }

        public Vector2 ComputeTargetVelocity(Vector2 rawInput, bool sprinting)
        {
            Vector2 normalized = rawInput.sqrMagnitude > 1f ? rawInput.normalized : rawInput;
            float speed = moveSpeed * (sprinting && normalized.sqrMagnitude > 0.001f ? sprintMultiplier : 1f);
            return normalized * speed;
        }

        public void SetMoveInput(Vector2 rawInput, bool sprinting)
        {
            _moveInput = rawInput;
            _isSprinting = sprinting;
        }

        public void SetAimDirection(Vector2 direction)
        {
            if (direction.sqrMagnitude > 0.0001f)
            {
                _aimDirection = direction.normalized;
                ApplyFacingRotation();
            }
        }

        /// <summary>Aims at a world point (direction is measured from this body's position).</summary>
        public void SetAimPoint(Vector2 worldPoint)
        {
            _aimPoint = worldPoint;
            _hasAimPoint = true;
            SetAimDirection(worldPoint - (Vector2)transform.position);
        }

        /// <summary>Shoves the body with the given velocity and briefly suspends steering.</summary>
        public void ApplyKnockback(Vector2 velocity, float duration = 0.16f)
        {
            if (_rb == null)
            {
                _rb = GetComponent<Rigidbody2D>();
            }
            if (_rb == null)
            {
                return;
            }
            _rb.linearVelocity = velocity;
            _knockbackTimer = Mathf.Max(_knockbackTimer, duration);
        }

        /// <summary>Kill launch: a knockback that StopImmediately (dead-body freeze) leaves alone until it runs out.</summary>
        public void Launch(Vector2 velocity, float duration)
        {
            ApplyKnockback(velocity, duration);
            _launched = _rb != null;
        }

        public void StopImmediately()
        {
            _moveInput = Vector2.zero;
            _isSprinting = false;
            if (_rb != null && !_launched)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null)
            {
                return;
            }

            if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= Time.fixedDeltaTime;
                _rb.linearVelocity = Vector2.MoveTowards(_rb.linearVelocity, Vector2.zero, KnockbackDeceleration * Time.fixedDeltaTime);
                return;
            }
            if (_launched)
            {
                _launched = false;
                _rb.linearVelocity = Vector2.zero;
            }

            // Stunned (Dragon Fang / Shatter): stand still until it wears off.
            Vector2 targetVelocity = Combat.CharacterStatus.IsStunnedNow(gameObject) ? Vector2.zero : ComputeTargetVelocity(_moveInput, _isSprinting);
            _rb.linearVelocity = Vector2.MoveTowards(
                _rb.linearVelocity,
                targetVelocity,
                acceleration * Time.fixedDeltaTime
            );
        }

        private void ApplyFacingRotation()
        {
            if (facingPivot == null)
            {
                return;
            }

            float angle = Mathf.Atan2(_aimDirection.y, _aimDirection.x) * Mathf.Rad2Deg;
            facingPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
