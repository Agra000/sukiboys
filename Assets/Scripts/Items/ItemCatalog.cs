using System.Collections.Generic;

namespace Sukiboys.Items
{
    /// <summary>
    /// Central lookup for the item presets used by loot spawning.
    /// Defaults to runtime-created sample presets; <see cref="SetFoodOverrides"/> lets project assets replace them.
    /// </summary>
    public static class ItemCatalog
    {
        private static FoodData _forestBerry;
        private static FoodData _wildApple;
        private static FoodData _cookedMeat;
        private static List<FoodData> _foodOverrides;

        public static FoodData ForestBerry => _forestBerry != null ? _forestBerry : (_forestBerry = FoodData.CreateForestBerry());
        public static FoodData WildApple => _wildApple != null ? _wildApple : (_wildApple = FoodData.CreateWildApple());
        public static FoodData CookedMeat => _cookedMeat != null ? _cookedMeat : (_cookedMeat = FoodData.CreateCookedMeat());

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
