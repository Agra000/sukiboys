using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Moves a bot smoothly in a local orbiting patrol around its spawn anchor with brief pauses
    /// and 2D obstacle avoidance so it animates naturally while staying near its tree cover.
    /// </summary>
    [RequireComponent(typeof(TopDownMover))]
    public class BotPatrolController : MonoBehaviour
    {
        [Header("Patrol Settings")]
        [SerializeField] private float patrolRadius = 1.75f;
        [SerializeField] private float angularSpeedDegrees = 52f;
        [SerializeField] private float obstacleLookAhead = 0.72f;
        [SerializeField] private float minWalkPhaseSeconds = 2.6f;
        [SerializeField] private float maxWalkPhaseSeconds = 4.5f;
        [SerializeField] private float minPauseSeconds = 0.55f;
        [SerializeField] private float maxPauseSeconds = 1.25f;

        private TopDownMover _mover;
        private HealthSystem _health;
        private Vector2 _anchorPosition;
        private float _orbitAngleRad;
        private float _orbitDirection = 1f;
        private float _phaseTimer;
        private bool _isPaused;
        private float _stuckTimer;
        private Vector2 _lastPosition;
        private bool _initialized;

        public Vector2 AnchorPosition => _anchorPosition;
        public float PatrolRadius => patrolRadius;
        public bool IsPaused => _isPaused;

        public void Configure(Vector2 anchor, float radius = 1.75f, float initialAngleDeg = 0f, bool clockwise = false)
        {
            _anchorPosition = anchor;
            patrolRadius = Mathf.Max(0.4f, radius);
            _orbitAngleRad = initialAngleDeg * Mathf.Deg2Rad;
            _orbitDirection = clockwise ? -1f : 1f;
            _isPaused = false;
            _phaseTimer = Mathf.Lerp(minWalkPhaseSeconds, maxWalkPhaseSeconds, Mathf.Abs(Mathf.Sin(initialAngleDeg)));
            _stuckTimer = 0f;
            _lastPosition = transform.position;
            _initialized = true;
        }

        private void Awake()
        {
            _mover = GetComponent<TopDownMover>();
            _health = GetComponent<HealthSystem>();
            if (!_initialized)
            {
                Configure(transform.position);
            }
        }

        private void OnEnable()
        {
            if (_health == null)
            {
                _health = GetComponent<HealthSystem>();
            }
            if (_health != null)
            {
                _health.OnRevived += HandleRevived;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnRevived -= HandleRevived;
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>Advances patrol steering by deltaTime seconds. Public for deterministic EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (_mover == null)
            {
                _mover = GetComponent<TopDownMover>();
                if (_mover == null)
                {
                    return;
                }
            }
            if (_health == null)
            {
                _health = GetComponent<HealthSystem>();
            }
            if (!_initialized)
            {
                Configure(transform.position);
            }

            if (!GameplayState.IsActive || (_health != null && _health.IsDead))
            {
                _mover.StopImmediately();
                return;
            }

            if (_mover.IsKnockedBack || deltaTime <= 0f)
            {
                return;
            }

            _phaseTimer -= deltaTime;
            if (_phaseTimer <= 0f)
            {
                _isPaused = !_isPaused;
                _phaseTimer = _isPaused
                    ? Random.Range(minPauseSeconds, maxPauseSeconds)
                    : Random.Range(minWalkPhaseSeconds, maxWalkPhaseSeconds);
                if (_isPaused)
                {
                    _mover.SetMoveInput(Vector2.zero, false);
                    return;
                }
            }

            if (_isPaused)
            {
                _mover.SetMoveInput(Vector2.zero, false);
                return;
            }

            Vector2 currentPos = transform.position;
            float movedSq = (currentPos - _lastPosition).sqrMagnitude;
            _lastPosition = currentPos;

            if (movedSq < 0.0001f)
            {
                _stuckTimer += deltaTime;
                if (_stuckTimer > 0.45f)
                {
                    ReverseOrbit();
                }
            }
            else
            {
                _stuckTimer = 0f;
            }

            _orbitAngleRad += _orbitDirection * (angularSpeedDegrees * Mathf.Deg2Rad) * deltaTime;
            Vector2 targetPoint = ComputeOrbitPoint(_orbitAngleRad);
            Vector2 toTarget = targetPoint - currentPos;

            // If we drifted too far from our anchor (e.g., due to knockback), steer back gently first.
            if (Vector2.Distance(currentPos, _anchorPosition) > patrolRadius * 1.85f)
            {
                toTarget = _anchorPosition - currentPos;
            }

            if (toTarget.sqrMagnitude < 0.02f)
            {
                _orbitAngleRad += _orbitDirection * 0.45f;
                targetPoint = ComputeOrbitPoint(_orbitAngleRad);
                toTarget = targetPoint - currentPos;
            }

            Vector2 desiredDir = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : Vector2.right;

            // Avoid walking straight into trees, rocks, water or arena borders.
            if (IsPathBlocked(currentPos, desiredDir))
            {
                Vector2 altDir = FindClearDirection(currentPos, desiredDir);
                if (altDir.sqrMagnitude > 0.001f)
                {
                    desiredDir = altDir;
                }
                else
                {
                    ReverseOrbit();
                    _mover.SetMoveInput(Vector2.zero, false);
                    return;
                }
            }

            _mover.SetMoveInput(desiredDir, false);
            _mover.SetAimDirection(desiredDir);
        }

        private Vector2 ComputeOrbitPoint(float angleRad)
        {
            return _anchorPosition + new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * patrolRadius;
        }

        private bool IsPathBlocked(Vector2 origin, Vector2 direction)
        {
            RaycastHit2D hit = Physics2D.CircleCast(
                origin,
                CharacterFactory.BodyRadius * 0.78f,
                direction,
                obstacleLookAhead,
                GameLayers.ObstacleMask
            );
            return hit.collider != null;
        }

        private Vector2 FindClearDirection(Vector2 origin, Vector2 blockedDir)
        {
            float[] testAngles = { 55f, -55f, 110f, -110f, 165f };
            for (int i = 0; i < testAngles.Length; i++)
            {
                Vector2 candidate = Rotate(blockedDir, testAngles[i] * _orbitDirection);
                if (!IsPathBlocked(origin, candidate))
                {
                    return candidate.normalized;
                }
            }
            return Vector2.zero;
        }

        private void ReverseOrbit()
        {
            _orbitDirection = -_orbitDirection;
            _orbitAngleRad += _orbitDirection * 0.6f;
            _stuckTimer = 0f;
        }

        private void HandleRevived()
        {
            transform.position = new Vector3(_anchorPosition.x, _anchorPosition.y, transform.position.z);
            _lastPosition = _anchorPosition;
            _isPaused = false;
            _stuckTimer = 0f;
            _phaseTimer = minWalkPhaseSeconds;
        }

        private static Vector2 Rotate(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos);
        }
    }
}
