using System.Collections.Generic;
using Sukiboys.Audio;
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
    /// Sword = melee cone hit (blocked by solid obstacles). Arrow = bow that fires Projectiles.
    /// </summary>
    [DefaultExecutionOrder(100)] // after YDepthSorter so the body's sorting order is final this frame
    [RequireComponent(typeof(InventorySystem))]
    public class CombatController : MonoBehaviour
    {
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
            WeaponData weapon = _lastAttackWeapon != null ? _lastAttackWeapon : ActiveWeapon;
            return weapon == null || time >= _lastAttackTime + weapon.attackCooldown;
        }

        public bool TryAttack()
        {
            return TryAttack(Time.time);
        }

        /// <summary>Attacks toward the aim point with the selected weapon if off cooldown. Returns true if it attacked.</summary>
        public bool TryAttack(float time)
        {
            WeaponData weapon = ActiveWeapon;
            if (weapon == null || !GameplayState.IsActive || !MatchController.IsCombatAllowedStatic || (Health != null && Health.IsDead) || !IsReady(time))
            {
                return false;
            }

            _lastAttackTime = time;
            _lastAttackWeapon = weapon;
            Vector2 hand = HandPosition;
            Vector2 aim = AimDirection;

            if (weapon.IsRanged)
            {
                FireProjectile(weapon, hand, aim);
                _recoilTimer = recoilDuration;
            }
            else
            {
                GameAudioManager.PlaySwordSwing(hand);
                PerformMelee(weapon, hand, aim);
                _swingTimer = swingDuration;
                _swingArc = Mathf.Min(weapon.arcAngle, 140f); // the sword sprite itself sweeps through the cone
            }

            if (BoyAnimator != null)
            {
                BoyAnimator.TriggerAttack();
            }
            return true;
        }

        /// <summary>
        /// Damages every living character inside the weapon's reach and cone that isn't shielded by a solid obstacle.
        /// Returns the number of characters hit.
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

            int hits = 0;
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

                target.TakeDamage(weapon.damage, gameObject, weapon.displayName);
                if (target.GetComponent<TrainingDummy>() == null)
                {
                    GameAudioManager.PlayMeleeHit(targetPos);
                }
                TopDownMover targetMover = target.GetComponent<TopDownMover>();
                if (targetMover != null && weapon.knockbackForce > 0f)
                {
                    Vector2 push = targetPos - origin;
                    targetMover.ApplyKnockback((push.sqrMagnitude > 0.0001f ? push.normalized : aimDir) * weapon.knockbackForce);
                }
                hits++;
            }
            return hits;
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
            bool show = heldItem != null && (Health == null || !Health.IsDead);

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
                _weaponArt.localPosition = new Vector3(holdDistance + weapon.gripOffset * scale + recoil, 0f, 0f);
            }
            else
            {
                // Held food / non-weapon item: kept upright in the character's hand along aim direction.
                _swingTimer = 0f;
                _recoilTimer = 0f;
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
                    _weaponRenderer.color = Color.white;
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
