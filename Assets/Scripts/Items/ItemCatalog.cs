using System.Collections.Generic;

namespace Sukiboys.Items
{
    /// <summary>
    /// Central lookup for the item presets used by loot spawning and combat.
    /// Defaults to runtime-created sample presets; <see cref="SetFoodOverrides"/> lets project assets replace them.
    /// </summary>
    public static class ItemCatalog
    {
        private static FoodData _forestBerry;
        private static FoodData _wildApple;
        private static FoodData _poisonedForestBerry;
        private static FoodData _poisonedWildApple;
        private static FoodData _cookedMeat;
        private static WeaponData _sword;
        private static WeaponData _arrow;
        private static WeaponData _axe;
        private static WeaponData _spear;
        private static WeaponData _longsword;
        private static WeaponData _mace;
        private static AmmoData _arrows;
        private static List<FoodData> _foodOverrides;
        private static List<WeaponData> _weaponOverrides;

        public static FoodData ForestBerry => _forestBerry != null ? _forestBerry : (_forestBerry = FoodData.CreateForestBerry());
        public static FoodData WildApple => _wildApple != null ? _wildApple : (_wildApple = FoodData.CreateWildApple());
        public static FoodData PoisonedForestBerry => _poisonedForestBerry != null ? _poisonedForestBerry : (_poisonedForestBerry = FoodData.CreatePoisonedForestBerry());
        public static FoodData PoisonedWildApple => _poisonedWildApple != null ? _poisonedWildApple : (_poisonedWildApple = FoodData.CreatePoisonedWildApple());
        public static FoodData CookedMeat => _cookedMeat != null ? _cookedMeat : (_cookedMeat = FoodData.CreateCookedMeat());

        public static WeaponData Sword => _sword != null ? _sword : (_sword = WeaponData.CreateSword());
        /// <summary>Wooden bow + arrows, named "Arrow" in game.</summary>
        public static WeaponData Arrow => _arrow != null ? _arrow : (_arrow = WeaponData.CreateArrow());
        public static WeaponData Axe => _axe != null ? _axe : (_axe = WeaponData.CreateAxe());
        public static WeaponData Spear => _spear != null ? _spear : (_spear = WeaponData.CreateSpear());
        public static WeaponData Longsword => _longsword != null ? _longsword : (_longsword = WeaponData.CreateLongsword());
        /// <summary>Legendary weapon (gold glow, rare in chests).</summary>
        public static WeaponData Mace => _mace != null ? _mace : (_mace = WeaponData.CreateMace());

        /// <summary>Arrow ammo; every bow shot uses one.</summary>
        public static AmmoData Arrows => _arrows != null ? _arrows : (_arrows = AmmoData.CreateArrows());

        /// <summary>55% chance a chest or fruit spawn contains 1 poisoned fruit (Berry or Apple).</summary>
        public const double PoisonFruitChance = 0.55;

        /// <summary>Legendary weapons (Mace) are exclusive to Air Drops and no longer drop in normal chests.</summary>
        public const double LegendaryChestChance = 0.0;

        /// <summary>Lootable weapons.</summary>
        public static IReadOnlyList<WeaponData> Weapons
        {
            get
            {
                if (_weaponOverrides != null && _weaponOverrides.Count > 0)
                {
                    return _weaponOverrides;
                }
                return new[] { Sword, Arrow, Axe, Spear, Longsword, Mace };
            }
        }

        /// <summary>
        /// Weapon for a normal chest: picks strictly from common (non-legendary) weapons.
        /// Legendary weapons like the Mace are exclusive to Air Drops.
        /// <paramref name="index"/> cycles the common weapons so every type shows up across chests.
        /// </summary>
        public static WeaponData PickChestWeapon(System.Random rng, int index)
        {
            IReadOnlyList<WeaponData> all = Weapons;
            List<WeaponData> common = new List<WeaponData>();
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].legendary)
                {
                    common.Add(all[i]);
                }
            }
            return common.Count > 0 ? common[((index % common.Count) + common.Count) % common.Count] : null;
        }

        /// <summary>Returns the poisoned variant for Berry or Apple, or null for non-fruit food like Meat.</summary>
        public static FoodData GetPoisonedVariant(FoodData healthyFood)
        {
            if (healthyFood == null || healthyFood.isPoisoned)
            {
                return null;
            }
            if (healthyFood == ForestBerry || healthyFood.itemId == "food_berry")
            {
                return PoisonedForestBerry;
            }
            if (healthyFood == WildApple || healthyFood.itemId == "food_apple")
            {
                return PoisonedWildApple;
            }
            return null;
        }

        public static void SetWeaponOverrides(IEnumerable<WeaponData> weapons)
        {
            _weaponOverrides = weapons == null ? null : new List<WeaponData>(weapons);
            _weaponOverrides?.RemoveAll(w => w == null);
        }

        /// <summary>Food pool ordered from common to rare.</summary>
        public static IReadOnlyList<FoodData> Foods
        {
            get
            {
                if (_foodOverrides != null && _foodOverrides.Count > 0)
                {
                    return _foodOverrides;
                }
                return new[] { ForestBerry, WildApple, CookedMeat };
            }
        }

        public static void SetFoodOverrides(IEnumerable<FoodData> foods)
        {
            _foodOverrides = foods == null ? null : new List<FoodData>(foods);
            _foodOverrides?.RemoveAll(f => f == null);
        }
    }
}
