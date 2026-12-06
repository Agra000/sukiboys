using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    public enum WeaponKind
    {
        Melee,
        Ranged
    }

    /// <summary>How a melee weapon attacks.</summary>
    public enum MeleeStyle
    {
        Swing,  // sweeps a cone, hits the closest enemy in it
        Thrust, // stabs straight ahead, hits the closest enemy in a narrow cone
        Slam    // lunges forward, then hits everyone in a circle where it lands
    }

    /// <summary>
    /// Weapon item. The held sprite is glued to the character and rotated toward the aim point.
    /// Sprites come from Assets/Resources/Weapons (Weapons Asset 16x16 pack); a geometric
    /// placeholder is drawn if a sprite is missing.
    /// </summary>
    [CreateAssetMenu(menuName = "Sukiboys/Weapon Item", fileName = "WeaponData")]
    public partial class WeaponData : ItemData
    {
        public const string SwordSpritePath = "Weapons/Sword";
        public const string BowSpritePath = "Weapons/Bow";
        public const string ArrowSpritePath = "Weapons/Arrow";
        public const string AxeSpritePath = "Weapons/Axe";             // pack #032 (iron axe)
        public const string SpearSpritePath = "Weapons/Spear";         // pack #067 (iron spear)
        public const string LongswordSpritePath = "Weapons/Longsword"; // pack #007 (iron longsword)
        public const string MaceSpritePath = "Weapons/Mace";           // pack #049 (gold mace)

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
        [Tooltip("Legendary weapons glow gold and are rare in chests.")]
        public bool legendary;
        [Tooltip("Hunger spent per melee swing; heavier weapons cost more.")]
        [Min(0f)] public float hungerCost = 1f;

        [Header("Melee Style")]
        public MeleeStyle meleeStyle = MeleeStyle.Swing;
        [Tooltip("Slam: speed of the forward lunge before the hit.")]
        [Min(0f)] public float lungeSpeed = 9f;
        [Tooltip("Slam: seconds between the swing starting and the circle hit landing.")]
        [Min(0f)] public float slamDelay = 0.16f;
        [Tooltip("Slam: how far ahead of the character the circle is centered when it lands.")]
        [Min(0f)] public float slamForwardOffset = 0.6f;
        [Tooltip("Slam: radius of the circle hit.")]
        [Min(0.1f)] public float slamRadius = 1.6f;

        [Header("Specials (variants)")]
        [Tooltip("Base weapon itemId this is a variant of (empty for base weapons).")]
        public string variantOf = "";
        [Tooltip("Melee hits per attack (Double Striker = 2).")]
        [Min(1)] public int strikes = 1;
        [Min(0f)] public float strikeInterval = 0.15f;
        [Tooltip("Knocks away arrows coming from in front while not swinging (Guarding Sword).")]
        public bool deflectsArrows;
        [Range(0f, 1f)] public float stunChance;
        [Min(0f)] public float stunSeconds = 1f;
        [Tooltip("Seconds the target takes storm damage after a hit (Dark Blade).")]
        [Min(0f)] public float stormBurnSeconds;
        [Tooltip("Seconds of PoisonEffect applied to the target on hit (Poison Sword).")]
        [Min(0f)] public float poisonOnHitSeconds;
        [Tooltip("HP per second drained by on-hit PoisonEffect.")]
        [Min(0f)] public float poisonOnHitDps = 3f;
        [Tooltip("Hunger drained from the target per hit (Hunger Blade).")]
        [Min(0f)] public float hungerDrainOnHit;
        [Tooltip("Extra swing rate per kill made while holding it (Blade of the Beast: 0.5 = +50%).")]
        [Min(0f)] public float swingRatePerKill;
        [Min(0)] public int maxKillStacks = 3;
        [Tooltip("Arrows per shot, fanned out (Burst Bow). One arrow of ammo per shot.")]
        [Min(1)] public int projectileCount = 1;
        [Min(0f)] public float spreadDegrees = 12f;
        [Tooltip("Degrees per second an arrow turns toward the nearest enemy ahead (Katniss Bow). 0 = straight.")]
        [Min(0f)] public float homingTurnRate;
        [Tooltip("Thrown instead of shot; reappears in the hand returnDelay seconds after it lands (Draupnir). Needs no arrows.")]
        public bool returnsToThrower;
        [Min(0f)] public float returnDelay = 0.6f;
        [Tooltip("Tint of the real sprite (Poison Sword is green).")]
        public Color spriteTint = Color.white;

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
        /// <summary>Ranged weapons shoot arrows from the inventory, except thrown ones (Draupnir).</summary>
        public bool NeedsArrows => IsRanged && !returnsToThrower;
        public float DamagePerSecond => attackCooldown > 0f ? damage / attackCooldown : damage;

        public static WeaponData CreateSword()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_sword", "Sword", "Sword", 1, SampleShapeType.Diamond, new Color(0.8f, 0.84f, 0.9f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Melee;
            w.damage = 28f;
            w.range = 1.92f; // matches visual sword blade tip reach from HandPosition (holdDistance + gripOffset * heldScale + tip)
            w.attackCooldown = 0.6f; // nerfed from 0.45 so the axe is the fast swinger
            w.hungerCost = 1f;
            w.knockbackForce = 12f;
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
            w.hungerCost = 0f;
            w.knockbackForce = 3f;
            w.arcAngle = 10f;
            w.projectileSpeed = 15f;
            w.heldScale = 1.15f;
            w.gripOffset = 0.08f; // bow sits just outside the body, arc facing the mouse
            w.iconResourcePath = BowSpritePath;
            w.projectileResourcePath = ArrowSpritePath;
            return w;
        }

        /// <summary>Fast, short-reach chopper: lower damage per hit, quickest swings.</summary>
        public static WeaponData CreateAxe()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_axe", "Axe", "Axe", 1, SampleShapeType.Diamond, new Color(0.7f, 0.72f, 0.76f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Melee;
            w.damage = 20f;
            w.range = 1.6f;
            w.attackCooldown = 0.35f;
            w.hungerCost = 0.6f;
            w.knockbackForce = 8f;
            w.arcAngle = 100f;
            w.heldScale = 1.15f;
            w.gripOffset = 0.4f;
            w.iconResourcePath = AxeSpritePath;
            return w;
        }

        /// <summary>Longest melee reach but a narrow thrust cone.</summary>
        public static WeaponData CreateSpear()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_spear", "Spear", "Spear", 1, SampleShapeType.Diamond, new Color(0.62f, 0.45f, 0.3f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Melee;
            w.damage = 24f;
            w.range = 2.5f;
            w.attackCooldown = 0.65f;
            w.hungerCost = 1.2f;
            w.knockbackForce = 15f;
            w.arcAngle = 40f;
            w.meleeStyle = MeleeStyle.Thrust;
            w.heldScale = 1.6f;
            w.gripOffset = 0.6f;
            w.iconResourcePath = SpearSpritePath;
            return w;
        }

        /// <summary>Slow, heavy, wide sweep with extra reach over the sword.</summary>
        public static WeaponData CreateLongsword()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_longsword", "Longsword", "Longsword", 1, SampleShapeType.Diamond, new Color(0.82f, 0.86f, 0.92f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Melee;
            w.damage = 36f;
            w.range = 2.2f;
            w.attackCooldown = 0.8f;
            w.hungerCost = 1.8f;
            w.knockbackForce = 16f;
            w.arcAngle = 110f; // same swing as the sword, just heavier
            w.heldScale = 1.5f;
            w.gripOffset = 0.55f;
            w.iconResourcePath = LongswordSpritePath;
            return w;
        }

        /// <summary>Legendary and the only area weapon: lunges forward, then slams a circle. Rare in chests.</summary>
        public static WeaponData CreateMace()
        {
            WeaponData w = CreateInstance<WeaponData>();
            w.SetBase("weapon_mace", "Mace", "Mace", 1, SampleShapeType.Diamond, new Color(1f, 0.83f, 0.16f, 1f), new Vector2(0.75f, 0.75f));
            w.kind = WeaponKind.Melee;
            w.damage = 45f;
            w.range = 2.6f; // how close bots get before slamming: lunge + offset + most of the radius
            w.attackCooldown = 0.65f;
            w.hungerCost = 2.5f;
            w.knockbackForce = 19f;
            w.arcAngle = 110f;
            w.heldScale = 1.3f;
            w.gripOffset = 0.45f;
            w.legendary = true;
            w.meleeStyle = MeleeStyle.Slam;
            w.lungeSpeed = 9f;
            w.slamDelay = 0.16f;
            w.slamForwardOffset = 0.6f;
            w.slamRadius = 2f; // buffed from 1.6 along with the mace variants
            w.iconResourcePath = MaceSpritePath;
            return w;
        }
    }
}
