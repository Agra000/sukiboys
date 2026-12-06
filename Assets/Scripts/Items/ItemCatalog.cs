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
        private static WeaponData _axe;
        private static WeaponData _spear;
        private static WeaponData _longsword;
        private static WeaponData _mace;
        private static AmmoData _arrows;
        private static List<FoodData> _foodOverrides;
        private static List<WeaponData> _weaponOverrides;

        public static FoodData ForestBerry => _forestBerry != null ? _forestBerry : (_forestBerry = FoodData.CreateForestBerry());
        public static FoodData WildApple => _wildApple != null ? _wildApple : (_wildApple = FoodData.CreateWildApple());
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

        /// <summary>Chance a chest weapon roll gives a legendary weapon instead of a common one.</summary>
        public const double LegendaryChestChance = 0.08;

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
        /// Weapon for a chest: a legendary one LegendaryChestChance of the time, otherwise a common one.
        /// <paramref name="index"/> cycles the common weapons so every type shows up across chests.
        /// </summary>
        public static WeaponData PickChestWeapon(System.Random rng, int index, double legendaryChance = LegendaryChestChance)
        {
            IReadOnlyList<WeaponData> all = Weapons;
            List<WeaponData> common = new List<WeaponData>();
            List<WeaponData> legendary = new List<WeaponData>();
            for (int i = 0; i < all.Count; i++)
            {
                (all[i].legendary ? legendary : common).Add(all[i]);
            }
            if (legendary.Count > 0 && (common.Count == 0 || rng.NextDouble() < legendaryChance))
            {
                return legendary[rng.Next(legendary.Count)];
            }
            return common.Count > 0 ? common[((index % common.Count) + common.Count) % common.Count] : null;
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
