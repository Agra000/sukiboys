using Sukiboys.Audio;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sukiboys.Combat
{
    /// <summary>
    /// Arrow fired by the "Arrow" weapon (wooden bow). Flies straight, damages the first character it touches
    /// (never its shooter) and is stopped by solid obstacles (trees, rocks, buildings, chests, walls).
    /// Water tilemaps block walking but not arrows.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float hitRadius = 0.12f;
        [SerializeField] private float visualScale = 0.8f;

        private Rigidbody2D _rb;
        private GameObject _shooter;
        private float _damage;
        private float _knockback;
        private const float ArrowKnockbackSeconds = 0.16f;
        private float _maxDistance;
        private string _cause;
        private Vector2 _start;
        private Vector2 _prevPosition;
        private Vector2 _direction;
        private bool _consumed;
        private WeaponData _weapon;
        private float _speed;
        private Transform _art;
        private float _artAngleOffset;
        private const float HomingSearchRadius = 8f;
        private const float HomingConeDegrees = 75f;
        private const float DeflectHalfAngle = 60f;
        private static readonly System.Collections.Generic.List<Collider2D> HomingHits = new System.Collections.Generic.List<Collider2D>();

        /// <summary>Fired once when the projectile is used up (hit, blocked or out of range). Draupnir returns on it.</summary>
        public event System.Action Consumed;

        public GameObject Shooter => _shooter;
        public float Damage => _damage;
        public Vector2 Direction => _direction;

        public static Projectile Spawn(GameObject shooter, Vector2 origin, Vector2 direction, WeaponData weapon)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;

            GameObject go = new GameObject("Arrow");
            go.layer = GameLayers.Projectile;
            go.transform.position = new Vector3(origin.x, origin.y, 0f);

            Projectile projectile = go.AddComponent<Projectile>();
            projectile.Launch(shooter, origin, dir, weapon);
            return projectile;
        }

        public void Launch(GameObject shooter, Vector2 origin, Vector2 direction, WeaponData weapon)
        {
            _shooter = shooter;
            _weapon = weapon;
            _speed = weapon.projectileSpeed;
            _damage = weapon.damage;
            _knockback = weapon.knockbackForce;
            _maxDistance = weapon.range;
            _cause = weapon.displayName;
            _start = origin;
            _prevPosition = origin;
            _direction = direction.normalized;

            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Dynamic;
            _rb.gravityScale = 0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.linearVelocity = _direction * weapon.projectileSpeed;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = hitRadius;

            if (shooter != null)
            {
                foreach (Collider2D shooterCol in shooter.GetComponentsInChildren<Collider2D>())
                {
                    Physics2D.IgnoreCollision(col, shooterCol);
                }
            }

            BuildVisual(weapon);
        }

        private void BuildVisual(WeaponData weapon)
        {
            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;

            Transform art = _art = new GameObject("Art").transform;
            art.SetParent(transform, false);
            art.localScale = new Vector3(visualScale, visualScale, 1f);

            SpriteRenderer sr;
            Sprite arrowSprite = weapon.ProjectileSprite;
            if (arrowSprite != null)
            {
                sr = art.gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = arrowSprite;
                sr.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
                _artAngleOffset = -weapon.spriteForwardAngle;
                art.localRotation = Quaternion.Euler(0f, 0f, angle + _artAngleOffset);
            }
            else
            {
                // Geometric placeholder if the arrow sprite is missing.
                art.localScale = new Vector3(0.6f, 0.06f, 1f);
                art.localRotation = Quaternion.Euler(0f, 0f, angle);
                sr = SampleSpriteFactory.ConfigureRenderer(art.gameObject, SampleShapeType.Square, new Color(0.55f, 0.38f, 0.2f, 1f), SortingOrders.Projectile);
            }

            YDepthSorter sorter = gameObject.AddComponent<YDepthSorter>();
            sorter.Configure(sr, -0.35f, false);
        }

        private void FixedUpdate()
        {
            if (_consumed)
            {
                return;
            }
            if (_weapon != null && _weapon.homingTurnRate > 0f)
            {
                SteerTowardTarget(_weapon.homingTurnRate * Time.fixedDeltaTime);
            }

            Vector2 currentPos = _rb.position;
            Vector2 step = currentPos - _prevPosition;
            float stepDist = step.magnitude;
            if (stepDist > 0.001f)
            {
                int mask = GameLayers.ObstacleMask | GameLayers.CombatantMask;
                RaycastHit2D[] hits = Physics2D.CircleCastAll(_prevPosition, hitRadius, step / stepDist, stepDist, mask);
                for (int i = 0; i < hits.Length; i++)
                {
                    if (HandleHit(hits[i].collider))
                    {
                        return;
                    }
                }
            }
            _prevPosition = currentPos;

            if (Vector2.Distance(_start, currentPos) >= _maxDistance)
            {
                Consume();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleHit(other);
        }

        /// <summary>
        /// Resolves contact with a collider. Returns true if the arrow was used up (hit a character or a solid obstacle).
        /// Public for deterministic EditMode tests.
        /// </summary>
        public bool HandleHit(Collider2D other)
        {
            if (_consumed || other == null)
            {
                return false;
            }

            if (IsCombatBlocker(other))
            {
                GameAudioManager.PlayArrowHitObstacle(transform.position);
                Consume();
                return true;
            }

            if (other.gameObject.layer != GameLayers.Combatant)
            {
                return false; // loot, tree LOS occluders, other arrows, water
            }

            if (!MatchController.IsCombatAllowedStatic)
            {
                return false;
            }

            HealthSystem health = FindHealth(other);
            if (health == null || health.IsDead || (_shooter != null && health.gameObject == _shooter))
            {
                return false;
            }

            if (DeflectedBy(health))
            {
                GameAudioManager.PlayArrowHitObstacle(transform.position);
                Consume();
                return true;
            }

            health.TakeDamage(_damage, _shooter, _cause);
            CharacterStatus.ApplyWeaponSpecials(_weapon, health, _shooter);
            if (health.GetComponent<TrainingDummy>() == null)
            {
                GameAudioManager.PlayArrowHitCombatant(health.transform.position);
            }
            CombatFeedback.ApplyHitKnockback(health, _direction, _knockback, ArrowKnockbackSeconds);
            Consume();
            return true;
        }

        /// <summary>
        /// Solid things that stop arrows and sword swings. Tilemap colliders (water) block movement only.
        /// </summary>
        public static bool IsCombatBlocker(Collider2D col)
        {
            return col != null
                && col.gameObject.layer == GameLayers.Obstacle
                && !col.isTrigger
                && col.GetComponent<Tilemap>() == null;
        }

        /// <summary>True when a solid obstacle sits between two points.</summary>
        public static bool IsLineBlocked(Vector2 from, Vector2 to)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to, GameLayers.ObstacleMask);
            for (int i = 0; i < hits.Length; i++)
            {
                if (IsCombatBlocker(hits[i].collider))
                {
                    return true;
                }
            }
            return false;
        }

        public static HealthSystem FindHealth(Collider2D col)
        {
            if (col == null)
            {
                return null;
            }
            if (col.attachedRigidbody != null)
            {
                HealthSystem onBody = col.attachedRigidbody.GetComponent<HealthSystem>();
                if (onBody != null)
                {
                    return onBody;
                }
            }
            return col.GetComponentInParent<HealthSystem>();
        }

        /// <summary>Guarding Sword: knocks away projectiles from in front of its holder while they aren't swinging.</summary>
        private bool DeflectedBy(HealthSystem target)
        {
            CombatController guard = target.GetComponent<CombatController>();
            WeaponData shield = guard != null ? guard.ActiveWeapon : null;
            return shield != null && shield.deflectsArrows && !guard.IsMidSwing
                && Vector2.Angle(guard.AimDirection, -_direction) <= DeflectHalfAngle;
        }

        /// <summary>Katniss Bow: turns up to maxDegrees toward the nearest living enemy ahead. Public for tests.</summary>
        public void SteerTowardTarget(float maxDegrees)
        {
            Vector2 pos = _rb != null ? _rb.position : (Vector2)transform.position;
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(GameLayers.CombatantMask);
            filter.useTriggers = true;
            HomingHits.Clear();
            int count = Physics2D.OverlapCircle(pos, HomingSearchRadius, filter, HomingHits);
            Vector2 best = Vector2.zero;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                HealthSystem h = FindHealth(HomingHits[i]);
                if (h == null || h.IsDead || (_shooter != null && h.gameObject == _shooter))
                {
                    continue;
                }
                Vector2 to = (Vector2)h.transform.position - pos;
                if (to.sqrMagnitude < bestSqr && Vector2.Angle(_direction, to) <= HomingConeDegrees)
                {
                    bestSqr = to.sqrMagnitude;
                    best = to;
                }
            }
            if (bestSqr == float.MaxValue)
            {
                return;
            }

            _direction = Vector3.RotateTowards(_direction, best.normalized, maxDegrees * Mathf.Deg2Rad, 0f);
            _direction.Normalize();
            if (_rb != null)
            {
                _rb.linearVelocity = _direction * _speed;
            }
            if (_art != null)
            {
                float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
                _art.localRotation = Quaternion.Euler(0f, 0f, angle + _artAngleOffset);
            }
        }

        private void Consume()
        {
            if (_consumed)
            {
                return;
            }
            _consumed = true;
            System.Action consumed = Consumed;
            Consumed = null;
            consumed?.Invoke();
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }
    }
}
