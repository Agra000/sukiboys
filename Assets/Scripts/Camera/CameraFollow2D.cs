using Sukiboys.Combat;
using UnityEngine;

namespace Sukiboys.CameraSystem
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.14f;

        [Header("Arena Bounds Clamp")]
        [SerializeField] private bool clampToBounds = true;
        [SerializeField] private Vector2 arenaSize = new Vector2(60f, 60f);
        [SerializeField] private float borderMargin = 2.5f;

        // Shake strengths are world units of camera offset; durations in seconds.
        public const float HitShake = 0.06f;
        public const float HitShakeSeconds = 0.12f;
        public const float HurtShake = 0.1f;
        public const float HurtShakeSeconds = 0.15f;
        public const float KillShake = 0.15f;
        public const float KillShakeSeconds = 0.2f;

        private static CameraFollow2D _active;

        private Camera _cam;
        private Vector3 _velocity;
        private float _shakeAmp;
        private float _shakeDuration;
        private float _shakeTimer;
        private Vector3 _appliedOffset;

        public Vector3 ShakeOffset { get; private set; }
        public bool IsShaking => _shakeTimer > 0f;
        /// <summary>Current shake amplitude: full right after Shake, falling to zero as it ends.</summary>
        public float ShakeStrength => IsShaking && _shakeDuration > 0f ? _shakeAmp * (_shakeTimer / _shakeDuration) : 0f;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            _active = this;
            HealthSystem.OnAnyDamaged += HandleAnyDamaged;
            HealthSystem.OnAnyDied += HandleAnyDied;
        }

        private void OnDisable()
        {
            if (_active == this)
            {
                _active = null;
            }
            HealthSystem.OnAnyDamaged -= HandleAnyDamaged;
            HealthSystem.OnAnyDied -= HandleAnyDied;
        }

        /// <summary>Shakes the active camera if it follows <paramref name="subject"/> (e.g. the player's mace slam).</summary>
        public static void ShakeIfFollowing(GameObject subject, float strength, float seconds)
        {
            if (_active != null && _active.IsFollowing(subject))
            {
                _active.Shake(strength, seconds);
            }
        }

        /// <summary>Starts a decaying shake. A weaker shake never cuts a stronger one short.</summary>
        public void Shake(float strength, float seconds)
        {
            if (strength <= 0f || seconds <= 0f || strength < ShakeStrength)
            {
                return;
            }
            _shakeAmp = strength;
            _shakeDuration = seconds;
            _shakeTimer = seconds;
        }

        /// <summary>Advances the shake and picks this frame's offset. Public for deterministic EditMode tests.</summary>
        public void AdvanceShake(float deltaTime)
        {
            _shakeTimer = Mathf.Max(0f, _shakeTimer - Mathf.Max(0f, deltaTime));
            ShakeOffset = IsShaking ? (Vector3)(Random.insideUnitCircle * ShakeStrength) : Vector3.zero;
        }

        /// <summary>Player lands a hit: small. Player is hit by someone: medium. Storm/hunger ticks and bot-vs-bot: nothing.</summary>
        public void HandleAnyDamaged(HealthSystem victim, DamageInfo info)
        {
            if (victim == null || target == null || info.Attacker == null)
            {
                return;
            }
            if (IsFollowing(victim.gameObject))
            {
                Shake(HurtShake, HurtShakeSeconds);
            }
            else if (IsFollowing(info.Attacker))
            {
                Shake(HitShake, HitShakeSeconds);
            }
        }

        /// <summary>Player kills someone: big.</summary>
        public void HandleAnyDied(HealthSystem victim, DamageInfo info)
        {
            if (victim != null && !IsFollowing(victim.gameObject) && IsFollowing(info.Attacker))
            {
                Shake(KillShake, KillShakeSeconds);
            }
        }

        private bool IsFollowing(GameObject subject)
        {
            return target != null && subject != null && subject.transform == target;
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        public void ConfigureBounds(Vector2 size, float margin)
        {
            arenaSize = size;
            borderMargin = margin;
        }

        public Vector3 ComputeClampedPosition(Vector3 desired, float halfViewWidth, float halfViewHeight)
        {
            if (!clampToBounds)
            {
                return desired;
            }

            float maxExtentX = arenaSize.x * 0.5f + borderMargin;
            float maxExtentY = arenaSize.y * 0.5f + borderMargin;

            float minX = -maxExtentX + halfViewWidth;
            float maxX = maxExtentX - halfViewWidth;
            float minY = -maxExtentY + halfViewHeight;
            float maxY = maxExtentY - halfViewHeight;

            float clampedX = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : 0f;
            float clampedY = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : 0f;

            return new Vector3(clampedX, clampedY, desired.z);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (_cam == null)
            {
                _cam = GetComponent<Camera>();
            }

            float halfHeight = _cam != null && _cam.orthographic ? _cam.orthographicSize : 0f;
            float halfWidth = _cam != null && _cam.orthographic ? halfHeight * _cam.aspect : 0f;

            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            Vector3 clamped = ComputeClampedPosition(desired, halfWidth, halfHeight);
            // Follow from the un-shaken position, then lay this frame's shake on top.
            Vector3 basePosition = transform.position - _appliedOffset;
            Vector3 followed = Vector3.SmoothDamp(basePosition, clamped, ref _velocity, smoothTime);
            AdvanceShake(Time.deltaTime);
            _appliedOffset = ShakeOffset;
            transform.position = followed + _appliedOffset;
        }
    }
}
