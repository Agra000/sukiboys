using System.Collections.Generic;
using UnityEngine;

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
        private static List<WeaponData> _variants;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _forestBerry = null;
            _wildApple = null;
            _poisonedForestBerry = null;
            _poisonedWildApple = null;
            _cookedMeat = null;
            _sword = null;
            _arrow = null;
            _axe = null;
            _spear = null;
            _longsword = null;
            _mace = null;
            _arrows = null;
            _foodOverrides = null;
            _weaponOverrides = null;
            _variants = null;
        }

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

        /// <summary>
        /// Base legendary drop chance in normal chests (0% without Lady Luck).
        /// Lady Luck upgrades add +2% per level (up to 10%) via <see cref="Sukiboys.Progression.PlayerProgression.LegendaryChestChance"/>,
        /// while Air Drops always guarantee 1 random Legendary weapon.
        /// </summary>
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
        /// Collects all available Legendary weapons across the base catalog and variants
        /// (Mace, Shatter, Draupnir, DarkBlade, KatnissBow).
        /// </summary>
        public static List<WeaponData> GetLegendaryWeapons()
        {
            IReadOnlyList<WeaponData> all = Weapons;
            IReadOnlyList<WeaponData> variants = _weaponOverrides != null && _weaponOverrides.Count > 0 ? new WeaponData[0] : Variants;
            List<WeaponData> legendary = new List<WeaponData>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].legendary)
                {
                    legendary.Add(all[i]);
                }
            }
            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i] != null && variants[i].legendary)
                {
                    legendary.Add(variants[i]);
                }
            }
            return legendary;
        }

        /// <summary>Picks 1 random Legendary weapon from the full legendary pool (used by Air Drops).</summary>
        public static WeaponData PickRandomLegendary(System.Random rng)
        {
            List<WeaponData> legendary = GetLegendaryWeapons();
            if (legendary.Count == 0)
            {
                return Mace;
            }
            return rng != null ? legendary[rng.Next(legendary.Count)] : legendary[0];
        }

        /// <summary>
        /// Weapon for a normal chest: rolls at most 1 random Legendary when <paramref name="legendaryChance"/> &gt; 0
        /// (e.g. Lady Luck upgrade); otherwise picks from common weapons with a chance of a non-legendary variant.
        /// <paramref name="index"/> cycles the common weapons so every type shows up across chests.
        /// </summary>
        public static WeaponData PickChestWeapon(System.Random rng, int index, double legendaryChance = LegendaryChestChance)
        {
            IReadOnlyList<WeaponData> all = Weapons;
            // Variants join the pool unless a scene/test supplied its own weapon list.
            IReadOnlyList<WeaponData> variants = _weaponOverrides != null && _weaponOverrides.Count > 0 ? new WeaponData[0] : Variants;
            List<WeaponData> common = new List<WeaponData>();
            List<WeaponData> legendary = new List<WeaponData>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null) continue;
                (all[i].legendary ? legendary : common).Add(all[i]);
            }
            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i] != null && variants[i].legendary) legendary.Add(variants[i]);
            }
            if (legendary.Count > 0 && (common.Count == 0 || (legendaryChance > 0.0 && rng.NextDouble() < legendaryChance)))
            {
                return legendary[rng.Next(legendary.Count)];
            }
            if (common.Count == 0)
            {
                return null;
            }

            WeaponData picked = common[((index % common.Count) + common.Count) % common.Count];
            List<WeaponData> ofPicked = new List<WeaponData>();
            for (int i = 0; i < variants.Count; i++)
            {
                if (variants[i] != null && !variants[i].legendary && variants[i].variantOf == picked.itemId) ofPicked.Add(variants[i]);
            }
            if (ofPicked.Count > 0 && rng.NextDouble() < VariantChestChance)
            {
                picked = ofPicked[rng.Next(ofPicked.Count)];
            }
            return picked;
        }

        /// <summary>Chance a normal weapon roll gives one of that weapon's (non-legendary) variants instead.</summary>
        public const double VariantChestChance = 0.35;

        /// <summary>Special weapon variants (see WeaponData.Variants.cs); legendary ones share the legendary roll.</summary>
        public static IReadOnlyList<WeaponData> Variants
        {
            get
            {
                if (_variants == null || _variants.Exists(v => v == null))
                {
                    _variants = new List<WeaponData>
                    {
                        WeaponData.CreatePoisonSword(), WeaponData.CreateDoubleStriker(), WeaponData.CreateGuardingSword(),
                        WeaponData.CreateLongSpear(), WeaponData.CreateDraupnir(), WeaponData.CreateDragonFang(),
                        WeaponData.CreateDarkBlade(), WeaponData.CreateHungerBlade(), WeaponData.CreateBeastBlade(),
                        WeaponData.CreateKatnissBow(), WeaponData.CreateBurstBow(), WeaponData.CreateLongBow(),
                        WeaponData.CreateShatter()
                    };
                }
                return _variants;
            }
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
