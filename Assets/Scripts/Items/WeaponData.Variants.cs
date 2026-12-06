using UnityEngine;

namespace Sukiboys.Items
{
    /// <summary>Special variants of the base weapons. Sprites: unused cells of the Weapons Asset 16x16 pack.</summary>
    public partial class WeaponData
    {
        private WeaponData AsVariant(string id, string display, string spritePath)
        {
            variantOf = itemId;
            itemId = id;
            displayName = display;
            shortName = display;
            name = display;
            iconResourcePath = spritePath;
            return this;
        }

        public static WeaponData CreatePoisonSword()
        {
            WeaponData w = CreateSword().AsVariant("weapon_poison_sword", "Poison Sword", "Weapons/PoisonSword"); // pack #018
            w.spriteTint = new Color(0.55f, 1f, 0.45f, 1f);
            w.poisonOnHitSeconds = 5f;
            w.poisonOnHitDps = 3f;
            return w;
        }

        public static WeaponData CreateDoubleStriker()
        {
            WeaponData w = CreateSword().AsVariant("weapon_double_striker", "Double Striker", "Weapons/DoubleStriker"); // pack #005
            w.damage = 16f;
            w.strikes = 2;
            return w;
        }

        public static WeaponData CreateGuardingSword()
        {
            WeaponData w = CreateSword().AsVariant("weapon_guarding_sword", "Guarding Sword", "Weapons/GuardingSword"); // pack #078
            w.damage = 24f;
            w.deflectsArrows = true;
            return w;
        }

        public static WeaponData CreateLongSpear()
        {
            WeaponData w = CreateSpear().AsVariant("weapon_long_spear", "Long Spear", "Weapons/LongSpear"); // pack #089
            w.range = 3.6f;
            w.attackCooldown *= 1.5f;
            w.heldScale = 2f;
            return w;
        }

        public static WeaponData CreateDraupnir()
        {
            WeaponData w = CreateSpear().AsVariant("weapon_draupnir", "Draupnir", "Weapons/Draupnir"); // pack #074
            w.kind = WeaponKind.Ranged;
            w.returnsToThrower = true;
            w.damage = 30f;
            w.range = 9f;
            w.projectileSpeed = 18f;
            w.attackCooldown = 0.5f;
            w.hungerCost = 0f;
            w.legendary = true;
            w.projectileResourcePath = "Weapons/Draupnir";
            return w;
        }

        public static WeaponData CreateDragonFang()
        {
            WeaponData w = CreateSpear().AsVariant("weapon_dragon_fang", "Dragon Fang", "Weapons/DragonFang"); // pack #070
            w.stunChance = 0.5f;
            return w;
        }

        public static WeaponData CreateDarkBlade()
        {
            WeaponData w = CreateLongsword().AsVariant("weapon_dark_blade", "Dark Blade", "Weapons/DarkBlade"); // pack #012
            w.stormBurnSeconds = 1.5f;
            w.legendary = true;
            return w;
        }

        public static WeaponData CreateHungerBlade()
        {
            WeaponData w = CreateLongsword().AsVariant("weapon_hunger_blade", "Hunger Blade", "Weapons/HungerBlade"); // pack #015
            w.hungerDrainOnHit = 15f;
            return w;
        }

        public static WeaponData CreateBeastBlade()
        {
            WeaponData w = CreateLongsword().AsVariant("weapon_beast_blade", "Blade of the Beast", "Weapons/BeastBlade"); // pack #080
            w.shortName = "Beast Blade";
            w.swingRatePerKill = 0.5f;
            w.maxKillStacks = 3;
            return w;
        }

        public static WeaponData CreateKatnissBow()
        {
            WeaponData w = CreateArrow().AsVariant("weapon_katniss_bow", "Katniss Bow", "Weapons/KatnissBow"); // pack #114
            w.homingTurnRate = 270f;
            w.legendary = true;
            return w;
        }

        public static WeaponData CreateBurstBow()
        {
            WeaponData w = CreateArrow().AsVariant("weapon_burst_bow", "Burst Bow", "Weapons/BurstBow"); // pack #119
            w.damage = 15f;
            w.projectileCount = 3;
            w.attackCooldown *= 1.6f;
            return w;
        }

        public static WeaponData CreateLongBow()
        {
            WeaponData w = CreateArrow().AsVariant("weapon_long_bow", "Long Bow", "Weapons/LongBow"); // pack #108
            w.projectileSpeed *= 2f;
            w.damage *= 1.4f;
            w.attackCooldown *= 1.5f;
            return w;
        }

        public static WeaponData CreateShatter()
        {
            WeaponData w = CreateMace().AsVariant("weapon_shatter", "Shatter", "Weapons/Shatter"); // pack #058
            w.stunChance = 0.4f;
            return w;
        }
    }
}
