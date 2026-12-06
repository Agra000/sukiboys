using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.CameraSystem;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Combat
{
    /// <summary>
    /// Holds and uses the weapon in the selected hotbar slot.
    /// The weapon sprite is glued to the character's hand and always points at the aim point (mouse):
    /// it mirrors when aiming left so it never turns upside down, and draws behind the body when the
    /// character faces away from the camera (aiming up) and in front otherwise.
    /// Melee: Swing/Thrust hit the closest enemy in the cone; Slam (mace) lunges, then hits a circle.
    /// Hits are blocked by solid obstacles. Arrow = bow that fires Projectiles.
    /// </summary>
    [DefaultExecutionOrder(100)] // after YDepthSorter so the body's sorting order is final this frame
    [RequireComponent(typeof(InventorySystem))]
    public class CombatController : MonoBehaviour
    {
        /// <summary>Scales melee hits (Brawler upgrade). Bots stay at 1.</summary>
        public float MeleeDamageMultiplier { get; set; } = 1f;

        [Header("Hand")]
        [Tooltip("Hand position relative to the character root (root = feet/collider center).")]
        [SerializeField] private Vector2 handAnchor = new Vector2(0f, 0.06f);
        [Tooltip("Distance from the body center to the grip: puts the weapon beside the body instead of over it.")]
        [SerializeField] private float holdDistance = 0.42f;
        [Tooltip("Outline traced around the held weapon so it reads on dark or busy ground.")]
        [SerializeField] private bool weaponOutline = true;
        [SerializeField] private Color outlineColor = new Color(1f, 1f, 1f, 0.95f);

        [Header("Combat")]
        [SerializeField] private float targetBodyRadius = CharacterFactory.BodyRadius;
        [SerializeField] private float swingDuration = 0.18f;
        [SerializeField] private float recoilDuration = 0.14f;
        [SerializeField] private float thrustDuration = 0.2f;
        [SerializeField] private float thrustDistance = 0.45f;
        [SerializeField] private float slamRingDuration = 0.28f;
        [Tooltip("How long a melee hit shoves the target before it can move again.")]
        [SerializeField] private float meleeKnockbackDuration = 0.25f;
        [SerializeField] private Color slamRingColor = new Color(1f, 0.83f, 0.16f, 0.9f);

        private static readonly List<Collider2D> OverlapResults = new List<Collider2D>();
        private static readonly HashSet<HealthSystem> HitThisSwing = new HashSet<HealthSystem>();

        private InventorySystem _inventory;
        private TopDownMover _mover;
        private HealthSystem _health;
        private SampleCharacterVisual _visual;
        private CoverVisibilityTarget _visibility;
        private BoyCharacterAnimator _boyAnimator;

        private Transform _weaponPivot;
        private Transform _weaponArt;
        private SpriteRenderer _weaponRenderer;
        private SpriteRenderer _outlineRenderer;
        private ItemData _shownItem;

        private float _lastAttackTime = float.NegativeInfinity;
        private WeaponData _lastAttackWeapon;
        private float _swingTimer;
        private float _recoilTimer;
        private float _swingArc;
        private float _thrustTimer;

        // Double Striker: follow-up hits of the current attack.
        private int _strikesLeft;
        private float _nextStrikeAt;
        private WeaponData _strikeWeapon;
        // Blade of the Beast: kills made with it (swing-rate stacks).
        private int _beastKills;
        // Draupnir: thrown spear in flight, then back in hand at _returnAt.
        private bool _thrownOut;
        private float _returnAt = float.NegativeInfinity;

        private bool _slamPending;
        private float _slamAt;
        private WeaponData _slamWeapon;
        private Vector2 _slamAim;
        private SpriteRenderer _slamRing;
        private float _slamRingTimer;
        private float _slamRingDiameter;
        private Sprite[] _slamFrames;

        private InventorySystem Inventory => _inventory != null ? _inventory : (_inventory = GetComponent<InventorySystem>());
        private TopDownMover Mover => _mover != null ? _mover : (_mover = GetComponent<TopDownMover>());
        private HealthSystem Health => _health != null ? _health : (_health = GetComponent<HealthSystem>());
        private SampleCharacterVisual Visual => _visual != null ? _visual : (_visual = GetComponent<SampleCharacterVisual>());
        private CoverVisibilityTarget Visibility => _visibility != null ? _visibility : (_visibility = GetComponent<CoverVisibilityTarget>());
        private BoyCharacterAnimator BoyAnimator => _boyAnimator != null ? _boyAnimator : (_boyAnimator = GetComponent<BoyCharacterAnimator>());

        /// <summary>The weapon in the selected hotbar slot, or null when unarmed or holding food.</summary>
        public WeaponData ActiveWeapon => Inventory.SelectedWeapon;
        /// <summary>The food item in the selected hotbar slot, or null when not holding food.</summary>
        public FoodData ActiveFood => Inventory.SelectedItem as FoodData;
        /// <summary>The currently selected item held in the character's hand (weapon or food).</summary>
        public ItemData HeldItem => Inventory.SelectedItem;
        public bool IsArmed => ActiveWeapon != null;
        public Vector2 HandPosition => (Vector2)transform.position + handAnchor;
        public SpriteRenderer WeaponRenderer => _weaponRenderer;
        public SpriteRenderer WeaponOutlineRenderer => _outlineRenderer;
        public Transform WeaponPivot => _weaponPivot;
        public float TargetBodyRadius => targetBodyRadius;

        /// <summary>Direction from the hand to the aim point (mouse for the Player).</summary>
        public Vector2 AimDirection
        {
            get
            {
                if (Mover == null)
                {
                    return Vector2.right;
                }
                if (Mover.HasAimPoint)
                {
                    Vector2 fromHand = Mover.AimPoint - HandPosition;
                    if (fromHand.sqrMagnitude > 0.04f)
                    {
                        return fromHand.normalized;
                    }
                }
                return Mover.AimDirection;
            }
        }

        /// <summary>True when the character faces away from the camera (aim mostly upward): weapon goes behind the body.</summary>
        public static bool IsFacingAway(Vector2 aim)
        {
            return aim.y > Mathf.Abs(aim.x);
        }

        public bool IsReady(float time)
        {
            WeaponData active = ActiveWeapon;
            if (active != null && active.returnsToThrower && IsSpearAway(time))
            {
                return false;
            }
            WeaponData weapon = _lastAttackWeapon != null ? _lastAttackWeapon : active;
            return weapon == null || time >= _lastAttackTime + weapon.attackCooldown / SwingRateMultiplier(weapon);
        }

        /// <summary>Blade of the Beast: +swingRatePerKill per kill made with it, up to maxKillStacks.</summary>
        public float SwingRateMultiplier(WeaponData weapon)
        {
            return weapon != null && weapon.swingRatePerKill > 0f
                ? 1f + weapon.swingRatePerKill * Mathf.Min(_beastKills, weapon.maxKillStacks)
                : 1f;
        }

        public int BeastKills => _beastKills;

        /// <summary>True while the thrown spear is in flight or hasn't reappeared in the hand yet.</summary>
        public bool IsSpearAway(float time) => _thrownOut || time < _returnAt;

        /// <summary>Mid-attack: Guarding Sword only deflects arrows while not swinging.</summary>
        public bool IsMidSwing => _swingTimer > 0f || _thrustTimer > 0f || _slamPending || _strikesLeft > 0;

        public bool TryAttack()
        {
            return TryAttack(Time.time);
        }

        /// <summary>Attacks toward the aim point with the selected weapon if off cooldown. Returns true if it attacked.</summary>
        public bool TryAttack(float time)
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null || !GameplayState.IsActive || !MatchController.IsCombatAllowedStatic || (Health != null && Health.IsDead)
                || CharacterStatus.IsStunnedNow(gameObject) || !IsReady(time))
            {
                return false;
            }
            if (!Inventory.HasAmmoFor(weapon))
            {
                return false; // bow with no arrows
            }

            _lastAttackTime = time;
            _lastAttackWeapon = weapon;
            Vector2 hand = HandPosition;
            Vector2 aim = AimDirection;

            if (weapon.IsRanged)
            {
                int fired = 0;
                int count = Mathf.Max(1, weapon.projectileCount);
                for (int i = 0; i < count; i++)
                {
                    // Burst Bow fans its arrows across +-spreadDegrees.
                    float offset = count > 1 ? Mathf.Lerp(-weapon.spreadDegrees, weapon.spreadDegrees, i / (count - 1f)) : 0f;
                    Projectile shot = FireProjectile(weapon, hand, Quaternion.Euler(0f, 0f, offset) * aim);
                    if (shot == null)
                    {
                        continue;
                    }
                    fired++;
                    if (weapon.returnsToThrower)
                    {
                        _thrownOut = true;
                        shot.Consumed += () => OnThrownLanded(weapon);
                    }
                }
                if (fired > 0 && weapon.NeedsArrows)
                {
                    Inventory.TryConsumeArrow(); // one arrow per shot, however many it fans out
                }
                _recoilTimer = recoilDuration;
            }
            else if (weapon.meleeStyle == MeleeStyle.Slam)
            {
                // Lunge toward the aim, then the circle hit lands (see Update) after slamDelay.
                GameAudioManager.PlaySwordSwing(hand);
                Vector2 aimDir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
                if (Mover != null && weapon.lungeSpeed > 0f)
                {
                    Mover.ApplyKnockback(aimDir * weapon.lungeSpeed, weapon.slamDelay);
                }
                _slamPending = true;
                _slamAt = time + weapon.slamDelay;
                _slamWeapon = weapon;
                _slamAim = aimDir;
                _swingTimer = swingDuration;
                _swingArc = 140f; // big overhead-style swing during the lunge
            }
            else if (weapon.meleeStyle == MeleeStyle.Thrust)
            {
                GameAudioManager.PlaySwordSwing(hand);
                PerformMelee(weapon, hand, aim);
                _thrustTimer = thrustDuration;
                QueueExtraStrikes(weapon, time);
            }
            else
            {
                GameAudioManager.PlaySwordSwing(hand);
                PerformMelee(weapon, hand, aim);
                _swingTimer = swingDuration;
                _swingArc = Mathf.Min(weapon.arcAngle, 140f); // the sword sprite itself sweeps through the cone
                QueueExtraStrikes(weapon, time);
            }

            if (!weapon.IsRanged && weapon.hungerCost > 0f)
            {
                if (TryGetComponent(out HungerSystem hunger))
                {
                    hunger.Spend(weapon.hungerCost);
                }
            }

            if (BoyAnimator != null)
            {
                BoyAnimator.TriggerAttack();
            }
            return true;
        }

        /// <summary>
        /// Swing/Thrust: damages the closest living character inside the weapon's reach and cone that isn't
        /// shielded by a solid obstacle. Returns the number of characters hit (0 or 1).
        /// </summary>
        public int PerformMelee(WeaponData weapon, Vector2 origin, Vector2 aim)
        {
            if (weapon == null)
            {
                return 0;
            }

            Vector2 aimDir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(GameLayers.CombatantMask);
            filter.useTriggers = true;

            float effectiveRange = GetEffectiveMeleeRange(weapon);

            OverlapResults.Clear();
            HitThisSwing.Clear();
            Physics2D.OverlapCircle(origin, effectiveRange + targetBodyRadius, filter, OverlapResults);

            HealthSystem closest = null;
            float closestSqr = float.MaxValue;
            for (int i = 0; i < OverlapResults.Count; i++)
            {
                HealthSystem target = Projectile.FindHealth(OverlapResults[i]);
                if (target == null || target.gameObject == gameObject || target.IsDead || !HitThisSwing.Add(target))
                {
                    continue;
                }

                Vector2 targetPos = target.transform.position;
                if (!IsInMeleeCone(origin, aimDir, targetPos, weapon) || Projectile.IsLineBlocked(origin, targetPos))
                {
                    continue;
                }

                float sqr = (targetPos - origin).sqrMagnitude;
                if (sqr < closestSqr)
                {
                    closestSqr = sqr;
                    closest = target;
                }
            }

            if (closest == null)
            {
                return 0;
            }
            ApplyMeleeHit(weapon, closest, origin, aimDir);
            return 1;
        }

        /// <summary>
        /// Slam: damages every living character within slamRadius of <paramref name="center"/> that isn't
        /// shielded by a solid obstacle, pushing them away from the center. Returns the number hit.
        /// </summary>
        public int PerformSlam(WeaponData weapon, Vector2 center, Vector2 aim)
        {
            if (weapon == null)
            {
                return 0;
            }

            Vector2 aimDir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(GameLayers.CombatantMask);
            filter.useTriggers = true;

            OverlapResults.Clear();
            HitThisSwing.Clear();
            Physics2D.OverlapCircle(center, weapon.slamRadius + targetBodyRadius, filter, OverlapResults);

            int hits = 0;
            for (int i = 0; i < OverlapResults.Count; i++)
            {
                HealthSystem target = Projectile.FindHealth(OverlapResults[i]);
                if (target == null || target.gameObject == gameObject || target.IsDead || !HitThisSwing.Add(target))
                {
                    continue;
                }

                Vector2 targetPos = target.transform.position;
                if ((targetPos - center).magnitude - targetBodyRadius > weapon.slamRadius || Projectile.IsLineBlocked(center, targetPos))
                {
                    continue;
                }

                ApplyMeleeHit(weapon, target, center, aimDir);
                hits++;
            }

            ShowSlamRing(center, weapon.slamRadius);
            if (hits > 0)
            {
                CameraFollow2D.ShakeIfFollowing(gameObject, CameraFollow2D.KillShake, CameraFollow2D.KillShakeSeconds);
            }
            return hits;
        }

        private void ApplyMeleeHit(WeaponData weapon, HealthSystem target, Vector2 origin, Vector2 aimDir)
        {
            Vector2 targetPos = target.transform.position;
            target.TakeDamage(weapon.damage * MeleeDamageMultiplier, gameObject, weapon.displayName);
            if (target.IsDead)
            {
                if (weapon.swingRatePerKill > 0f)
                {
                    _beastKills++;
                }
            }
            else
            {
                CharacterStatus.ApplyWeaponSpecials(weapon, target, gameObject);
            }
            if (target.GetComponent<TrainingDummy>() == null)
            {
                GameAudioManager.PlayMeleeHit(targetPos);
            }
            Vector2 push = targetPos - origin;
            CombatFeedback.ApplyHitKnockback(target, push.sqrMagnitude > 0.0001f ? push : aimDir, weapon.knockbackForce, meleeKnockbackDuration);
        }

        private void Update()
        {
            TickSlam(Time.time, Time.deltaTime);
            TickStrikes(Time.time);
        }

        private void QueueExtraStrikes(WeaponData weapon, float time)
        {
            _strikesLeft = Mathf.Max(0, weapon.strikes - 1);
            _nextStrikeAt = time + weapon.strikeInterval;
            _strikeWeapon = weapon;
        }

        /// <summary>Lands Double Striker follow-up hits. Public for tests.</summary>
        public void TickStrikes(float time)
        {
            if (_strikesLeft <= 0 || time < _nextStrikeAt)
            {
                return;
            }
            _strikesLeft--;
            _nextStrikeAt = time + (_strikeWeapon != null ? _strikeWeapon.strikeInterval : 0f);
            bool canHit = GameplayState.IsActive && MatchController.IsCombatAllowedStatic && (Health == null || !Health.IsDead)
                && !CharacterStatus.IsStunnedNow(gameObject);
            if (!canHit || _strikeWeapon == null || ActiveWeapon != _strikeWeapon)
            {
                _strikesLeft = 0;
                return;
            }
            GameAudioManager.PlaySwordSwing(HandPosition);
            PerformMelee(_strikeWeapon, HandPosition, AimDirection);
            _swingTimer = swingDuration;
            _swingArc = -Mathf.Min(_strikeWeapon.arcAngle, 140f); // backhand: sweep the other way
        }

        private void OnThrownLanded(WeaponData weapon)
        {
            _thrownOut = false;
            _returnAt = Time.time + weapon.returnDelay;
        }

        /// <summary>Lands a pending slam once its delay has passed and fades the ring. Public for tests.</summary>
        public void TickSlam(float time, float deltaTime)
        {
            if (_slamPending && time >= _slamAt)
            {
                _slamPending = false;
                bool canHit = GameplayState.IsActive && MatchController.IsCombatAllowedStatic && (Health == null || !Health.IsDead);
                if (canHit && _slamWeapon != null)
                {
                    PerformSlam(_slamWeapon, (Vector2)transform.position + _slamAim * _slamWeapon.slamForwardOffset, _slamAim);
                }
                _slamWeapon = null;
            }

            if (_slamRing != null && _slamRingTimer > 0f)
            {
                _slamRingTimer = Mathf.Max(0f, _slamRingTimer - deltaTime);
                float t = 1f - _slamRingTimer / slamRingDuration;
                float scale = _slamRingDiameter * Mathf.Lerp(0.75f, 1f, t);
                _slamRing.transform.localScale = new Vector3(scale, scale, 1f);
                Color c = slamRingColor;
                c.a *= 1f - t;
                if (_slamFrames != null && _slamFrames.Length > 0)
                {
                    // Ninja Adventure dust ring: play the sheet over the ring's life, untinted.
                    c = new Color(1f, 1f, 1f, 1f - t * t);
                    _slamRing.sprite = _slamFrames[Mathf.Min((int)(t * _slamFrames.Length), _slamFrames.Length - 1)];
                }
                _slamRing.color = c;
                _slamRing.enabled = _slamRingTimer > 0f;
            }
        }

        /// <summary>Brief ring on the ground showing where the slam hit (Ninja Adventure dust ring, or the code-drawn ring without it).</summary>
        private void ShowSlamRing(Vector2 center, float radius)
        {
            if (!Application.isPlaying)
            {
                return;
            }
            if (_slamRing == null)
            {
                GameObject go = new GameObject("SlamRing");
                _slamRing = SampleSpriteFactory.ConfigureRenderer(go, SampleShapeType.Ring, slamRingColor, SortingOrders.AttackEffect);
                _slamFrames = Sukiboys.UI.NinjaSkin.SmokeRingFrames;
                if (_slamFrames.Length > 0)
                {
                    _slamRing.sprite = _slamFrames[0];
                }
            }
            _slamRingDiameter = _slamFrames.Length > 0
                ? radius * 2f / _slamFrames[0].bounds.size.x
                : radius * 2f / 0.96f; // the ring sprite's outer edge is at 96% of its size
            _slamRing.transform.position = new Vector3(center.x, center.y, 0f);
            _slamRing.transform.localScale = new Vector3(_slamRingDiameter * 0.75f, _slamRingDiameter * 0.75f, 1f);
            _slamRing.enabled = true;
            _slamRingTimer = slamRingDuration;
        }

        private void OnDestroy()
        {
            if (_slamRing != null)
            {
                Destroy(_slamRing.gameObject);
            }
        }

        /// <summary>
        /// Effective melee reach from HandPosition, synchronized with the held weapon sprite's visual tip
        /// so the very tip of the blade always connects with enemies it visually touches.
        /// </summary>
        public float GetEffectiveMeleeRange(WeaponData weapon)
        {
            if (weapon == null)
            {
                return 0f;
            }
            if (weapon.meleeStyle == MeleeStyle.Slam)
            {
                return weapon.range; // the slam reaches via the lunge, not the held sprite's tip
            }

            float scale = weapon.HasCustomIcon ? weapon.heldScale : 1f;
            float tipFromCenter = 0.5f * scale;
            Sprite icon = weapon.CustomIcon;
            if (icon != null)
            {
                // Diagonal sprites (e.g., 45 deg Sword) extend along the sprite's forward axis.
                Vector2 halfExtents = icon.bounds.extents * scale;
                float rad = weapon.spriteForwardAngle * Mathf.Deg2Rad;
                tipFromCenter = Mathf.Abs(Mathf.Cos(rad)) * halfExtents.x + Mathf.Abs(Mathf.Sin(rad)) * halfExtents.y;
            }

            float visualTipReach = holdDistance + weapon.gripOffset * scale + tipFromCenter;
            return Mathf.Max(weapon.range, visualTipReach);
        }

        public bool IsInMeleeCone(Vector2 origin, Vector2 aimDir, Vector2 targetPos, WeaponData weapon)
        {
            Vector2 toTarget = targetPos - origin;
            float dist = toTarget.magnitude;
            float effectiveRange = GetEffectiveMeleeRange(weapon);
            if (dist - targetBodyRadius > effectiveRange)
            {
                return false;
            }
            if (dist <= targetBodyRadius * 1.5f)
            {
                return true; // bodies touching always connect
            }

            // Include the target body's angular radius so grazing the edge of a bot with the blade still connects.
            float bodyHalfAngle = Mathf.Asin(Mathf.Clamp01(targetBodyRadius / dist)) * Mathf.Rad2Deg;
            return Vector2.Angle(aimDir, toTarget) <= weapon.arcAngle * 0.5f + bodyHalfAngle;
        }

        public Projectile FireProjectile(WeaponData weapon, Vector2 origin, Vector2 aim)
        {
            Vector2 aimDir = aim.sqrMagnitude > 0.0001f ? aim.normalized : Vector2.right;
            Vector2 muzzle = origin + aimDir * (holdDistance + 0.3f);
            if (Projectile.IsLineBlocked(origin, muzzle))
            {
                return null; // point-blank into a tree trunk / wall
            }
            GameAudioManager.PlayBowRelease(muzzle);
            return Projectile.Spawn(gameObject, muzzle, aimDir, weapon);
        }

        // ---------------------------------------------------------------- Held weapon visual

        private void LateUpdate()
        {
            RefreshHeldWeapon(Time.deltaTime);
        }

        /// <summary>Positions, rotates, mirrors and depth-sorts the held item (weapon or food) sprite. Public for tests.</summary>
        public void RefreshHeldWeapon(float deltaTime = 0f)
        {
            ItemData heldItem = HeldItem;
            bool spearAway = heldItem is WeaponData held && held.returnsToThrower && IsSpearAway(Time.time);
            bool show = heldItem != null && (Health == null || !Health.IsDead) && !spearAway;

            if (!EnsurePivot())
            {
                return;
            }
            if (_weaponPivot.gameObject.activeSelf != show)
            {
                _weaponPivot.gameObject.SetActive(show);
            }
            if (!show)
            {
                return;
            }
            // Rebuild on item change, or when its real sprite becomes available after a placeholder was shown.
            if (heldItem != _shownItem || _weaponRenderer == null || _weaponRenderer.sprite != heldItem.GetIcon())
            {
                BuildHeldItemArt(heldItem);
            }

            Vector2 aim = AimDirection;
            float aimAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

            if (heldItem is WeaponData weapon)
            {
                bool mirrored = aim.x < 0f;

                // Sword swing: sweep from one side of the cone to the other.
                float swingOffset = 0f;
                if (_swingTimer > 0f)
                {
                    _swingTimer = Mathf.Max(0f, _swingTimer - deltaTime);
                    float t = 1f - _swingTimer / swingDuration;
                    swingOffset = Mathf.Lerp(_swingArc * 0.5f, -_swingArc * 0.5f, Mathf.SmoothStep(0f, 1f, t)) * (mirrored ? -1f : 1f);
                }

                // Spear thrust: stab straight out along the aim and pull back.
                float thrust = 0f;
                if (_thrustTimer > 0f)
                {
                    _thrustTimer = Mathf.Max(0f, _thrustTimer - deltaTime);
                    thrust = thrustDistance * Mathf.Sin((1f - _thrustTimer / thrustDuration) * Mathf.PI);
                }

                // Bow recoil: pull back slightly after a shot.
                float recoil = 0f;
                if (_recoilTimer > 0f)
                {
                    _recoilTimer = Mathf.Max(0f, _recoilTimer - deltaTime);
                    recoil = -0.12f * (_recoilTimer / recoilDuration);
                }

                _weaponPivot.localPosition = new Vector3(handAnchor.x, handAnchor.y, 0f);
                _weaponPivot.localRotation = Quaternion.Euler(0f, 0f, aimAngle + swingOffset);
                _weaponPivot.localScale = new Vector3(1f, mirrored ? -1f : 1f, 1f);

                float scale = weapon.HasCustomIcon ? weapon.heldScale : 1f;
                _weaponArt.localPosition = new Vector3(holdDistance + weapon.gripOffset * scale + recoil + thrust, 0f, 0f);
            }
            else
            {
                // Held food / non-weapon item: kept upright in the character's hand along aim direction.
                _swingTimer = 0f;
                _recoilTimer = 0f;
                _thrustTimer = 0f;
                _weaponPivot.localPosition = new Vector3(handAnchor.x, handAnchor.y, 0f);
                _weaponPivot.localRotation = Quaternion.Euler(0f, 0f, aimAngle);
                _weaponPivot.localScale = Vector3.one;
                _weaponArt.localPosition = new Vector3(holdDistance * 0.85f, 0f, 0f);
                _weaponArt.localRotation = Quaternion.Euler(0f, 0f, -aimAngle);
            }

            // Behind the body when facing away from the camera, in front otherwise. Outline sits just under the item.
            SpriteRenderer body = Visual != null ? Visual.BodyRenderer : null;
            int bodyOrder = body != null ? body.sortingOrder : SortingOrders.Character;
            int weaponOrder = IsFacingAway(aim) ? bodyOrder - 1 : bodyOrder + 2;
            _weaponRenderer.sortingOrder = weaponOrder;
            if (_outlineRenderer != null)
            {
                _outlineRenderer.sortingOrder = weaponOrder - 1;
            }
        }

        private void BuildHeldItemArt(ItemData item)
        {
            if (_weaponArt == null)
            {
                Transform existing = _weaponPivot.Find("WeaponArt");
                _weaponArt = existing != null ? existing : new GameObject("WeaponArt").transform;
                _weaponArt.SetParent(_weaponPivot, false);
                _weaponRenderer = _weaponArt.GetComponent<SpriteRenderer>();
                if (_weaponRenderer == null)
                {
                    _weaponRenderer = _weaponArt.gameObject.AddComponent<SpriteRenderer>();
                }
                _weaponRenderer.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();

                Transform outlineT = _weaponArt.Find("Outline");
                if (outlineT == null)
                {
                    outlineT = new GameObject("Outline").transform;
                    outlineT.SetParent(_weaponArt, false);
                }
                _outlineRenderer = outlineT.GetComponent<SpriteRenderer>();
                if (_outlineRenderer == null)
                {
                    _outlineRenderer = outlineT.gameObject.AddComponent<SpriteRenderer>();
                }
                _outlineRenderer.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
            }

            _shownItem = item;
            Sprite icon = item.CustomIcon;
            if (item is WeaponData weapon)
            {
                if (icon != null)
                {
                    _weaponRenderer.sprite = icon;
                    _weaponRenderer.color = weapon.spriteTint;
                    // Rotate the art so the sprite's blade/tip direction lines up with the pivot's +X (aim).
                    _weaponArt.localRotation = Quaternion.Euler(0f, 0f, -weapon.spriteForwardAngle);
                    _weaponArt.localScale = new Vector3(weapon.heldScale, weapon.heldScale, 1f);
                }
                else
                {
                    _weaponRenderer.sprite = SampleSpriteFactory.GetSprite(weapon.shapeType);
                    _weaponRenderer.color = weapon.tintColor;
                    _weaponArt.localRotation = Quaternion.identity;
                    _weaponArt.localScale = new Vector3(1f, 0.26f, 1f);
                }
            }
            else
            {
                _weaponRenderer.sprite = item.GetIcon();
                _weaponRenderer.color = item.GetIconColor();
                _weaponArt.localRotation = Quaternion.identity;
                _weaponArt.localScale = new Vector3(item.iconScale.x * 0.85f, item.iconScale.y * 0.85f, 1f);
            }

            Sprite outline = weaponOutline && icon != null ? SpriteOutline.Get(icon) : null;
            _outlineRenderer.sprite = outline;
            _outlineRenderer.color = outlineColor;
            _outlineRenderer.enabled = outline != null;

            if (Visibility != null)
            {
                Visibility.RefreshRenderers();
            }
        }

        private bool EnsurePivot()
        {
            if (_weaponPivot != null)
            {
                return true;
            }
            Transform existing = transform.Find("WeaponPivot");
            _weaponPivot = existing != null ? existing : new GameObject("WeaponPivot").transform;
            _weaponPivot.SetParent(transform, false);
            return true;
        }
    }
}
