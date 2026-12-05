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
        private static FoodData _cookedMeat;
        private static WeaponData _sword;
        private static WeaponData _arrow;
        private static List<FoodData> _foodOverrides;
        private static List<WeaponData> _weaponOverrides;

        public static FoodData ForestBerry => _forestBerry != null ? _forestBerry : (_forestBerry = FoodData.CreateForestBerry());
        public static FoodData WildApple => _wildApple != null ? _wildApple : (_wildApple = FoodData.CreateWildApple());
        public static FoodData CookedMeat => _cookedMeat != null ? _cookedMeat : (_cookedMeat = FoodData.CreateCookedMeat());

        public static WeaponData Sword => _sword != null ? _sword : (_sword = WeaponData.CreateSword());
        /// <summary>Wooden bow + arrows, named "Arrow" in game.</summary>
        public static WeaponData Arrow => _arrow != null ? _arrow : (_arrow = WeaponData.CreateArrow());

        /// <summary>Lootable weapons.</summary>
        public static IReadOnlyList<WeaponData> Weapons
        {
            get
            {
                if (_weaponOverrides != null && _weaponOverrides.Count > 0)
                {
                    return _weaponOverrides;
                }
                return new[] { Sword, Arrow };
            }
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
