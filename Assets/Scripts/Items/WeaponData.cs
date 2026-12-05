using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    public enum WeaponKind
    {
        Melee,
        Ranged
    }

    /// <summary>
    /// Weapon item. The held sprite is glued to the character and rotated toward the aim point.
    /// Sprites come from Assets/Resources/Weapons (Weapons Asset 16x16 pack); a geometric
    /// placeholder is drawn if a sprite is missing.
    /// </summary>
    [CreateAssetMenu(menuName = "Sukiboys/Weapon Item", fileName = "WeaponData")]
    public class WeaponData : ItemData
    {
        public const string SwordSpritePath = "Weapons/Sword";
        public const string BowSpritePath = "Weapons/Bow";
        public const string ArrowSpritePath = "Weapons/Arrow";

        [Header("Weapon")]
        public WeaponKind kind = WeaponKind.Melee;
        [Min(0f)] public float damage = 10f;
        [Tooltip("Melee: reach from the hand. Ranged: max projectile travel distance.")]
        [Min(0.1f)] public float range = 1.5f;
        [Min(0.05f)] public float attackCooldown = 0.5f;
        [Min(0f)] public float knockbackForce = 4f;
        [Tooltip("Melee hit cone in degrees.")]
        [Range(5f, 360f)] public float arcAngle = 100f;
        [Min(0f)] public float projectileSpeed = 15f;

        [Header("Held Sprite")]
        [Tooltip("Direction the blade/tip points in the source sprite, in degrees (the 16x16 pack draws weapons pointing up-right = 45).")]
        public float spriteForwardAngle = 45f;
        [Tooltip("World size multiplier of the held sprite (1 = 16 px per unit, same as the Boy).")]
        public float heldScale = 1.3f;
        [Tooltip("How far the sprite center sits ahead of the hand at scale 1, so the grip lands in the hand.")]
        public float gripOffset = 0.5f;
        [Tooltip("Projectile sprite (ranged weapons).")]
        public Sprite projectileSprite;
        [Tooltip("Resources path of the projectile sprite, loaded on demand when projectileSprite is empty.")]
        public string projectileResourcePath;

        [System.NonSerialized] private bool _warnedMissingProjectile;

        public Sprite ProjectileSprite => ResolveSprite(ref projectileSprite, projectileResourcePath, ref _warnedMissingProjectile);

        public override ItemType ItemType => ItemType.Weapon;
        public override Color PickupRingColor => new Color(1f, 0.82f, 0.3f, 0.9f);

        public bool IsRanged => kind == WeaponKind.Ranged;
        public float DamagePerSecond => attackCooldown > 0f ? damage / attackCooldown : damage;

        public static WeaponData CreateSword()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_sword", "Sword", "Sword", 1, SampleShapeType.Diamond, new Color(0.8f, 0.84f, 0.9f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Melee;
            w.damage = 28f;
            w.range = 1.92f; // matches visual sword blade tip reach from HandPosition (holdDistance + gripOffset * heldScale + tip)
            w.attackCooldown = 0.45f;
            w.knockbackForce = 5f;
            w.arcAngle = 110f;
            w.heldScale = 1.3f;
            w.gripOffset = 0.5f; // hilt is in the sprite's corner: blade sticks out from the hand
            w.iconResourcePath = SwordSpritePath;
            return w;
        }

        /// <summary>Wooden bow that shoots arrows. Named "Arrow" in game.</summary>
        public static WeaponData CreateArrow()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_arrow", "Arrow", "Arrow", 1, SampleShapeType.BowArc, new Color(0.62f, 0.4f, 0.2f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Ranged;
            w.damage = 22f;
            w.range = 14f;
            w.attackCooldown = 0.7f;
            w.knockbackForce = 3f;
            w.arcAngle = 10f;
            w.projectileSpeed = 15f;
            w.heldScale = 1.15f;
            w.gripOffset = 0.08f; // bow sits just outside the body, arc facing the mouse
            w.iconResourcePath = BowSpritePath;
            w.projectileResourcePath = ArrowSpritePath;
            return w;
        }
    }
}
