using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.Items
{
    [CreateAssetMenu(menuName = "Sukiboys/Food Item", fileName = "FoodData")]
    public class FoodData : ItemData
    {
        [Header("Food")]
        [Min(0f)] public float healthRestore = 15f;
        [Min(0f)] public float hungerRestore = 20f;

        [Header("Poison")]
        public bool isPoisoned = false;
        [Range(0f, 1f)] public float poisonChance = 0f;
        [Min(0f)] public float poisonDuration = 0f;
        [Min(0f)] public float poisonDamagePerSecond = 0f;
        [Min(0f)] public float poisonHungerDrainPerSecond = 0f;

        public override ItemType ItemType => ItemType.Food;

        public static FoodData Create(
            string id,
            string display,
            string shortLabel,
            float health,
            float hunger,
            int stack,
            SampleShapeType shape,
            Color tint,
            Vector2 scale)
        {
            FoodData food = CreateInstance<FoodData>();
            food.SetBase(id, display, shortLabel, stack, shape, tint, scale);
            food.healthRestore = health;
            food.hungerRestore = hunger;
            return food;
        }

        // 16x16 sprites from Henry Software's CC0 "64 16x16 food sprites" (see CREDITS.txt).
        public const string BerrySpritePath = "Food/Berry";
        public const string AppleSpritePath = "Food/Apple";
        public const string MeatSpritePath = "Food/Meat";

        public const float DefaultFruitPoisonChance = 0.55f;
        public const float DefaultPoisonDuration = 15f;
        public const float DefaultPoisonDamagePerSecond = 2f;
        public const float DefaultPoisonHungerDrainPerSecond = 2f;

        public static FoodData CreateForestBerry()
        {
            FoodData food = Create("food_berry", "Forest Berry", "Berry", 15f, 20f, 5,
                SampleShapeType.Circle, new Color(0.62f, 0.22f, 0.78f, 1f), new Vector2(0.6f, 0.6f));
            food.iconResourcePath = BerrySpritePath;
            ClearPoisonFields(food);
            return food;
        }

        public static FoodData CreateWildApple()
        {
            FoodData food = Create("food_apple", "Wild Apple", "Apple", 25f, 30f, 3,
                SampleShapeType.Circle, new Color(0.90f, 0.20f, 0.18f, 1f), new Vector2(0.65f, 0.65f));
            food.iconResourcePath = AppleSpritePath;
            ClearPoisonFields(food);
            return food;
        }

        /// <summary>
        /// Visually and nominally identical to Forest Berry, but restores half HP & Hunger
        /// and applies a 15-second poison effect draining both HP and Hunger.
        /// Max stack is 1 so poisoned fruits never pile into a multi-use poison stack.
        /// </summary>
        public static FoodData CreatePoisonedForestBerry()
        {
            FoodData food = Create("food_berry_poisoned", "Forest Berry", "Berry", 7.5f, 10f, 1,
                SampleShapeType.Circle, new Color(0.62f, 0.22f, 0.78f, 1f), new Vector2(0.6f, 0.6f));
            food.iconResourcePath = BerrySpritePath;
            food.isPoisoned = true;
            food.poisonChance = 1f;
            food.poisonDuration = DefaultPoisonDuration;
            food.poisonDamagePerSecond = DefaultPoisonDamagePerSecond;
            food.poisonHungerDrainPerSecond = DefaultPoisonHungerDrainPerSecond;
            return food;
        }

        /// <summary>
        /// Visually and nominally identical to Wild Apple, but restores half HP & Hunger
        /// and applies a 15-second poison effect draining both HP and Hunger.
        /// Max stack is 1 so poisoned fruits never pile into a multi-use poison stack.
        /// </summary>
        public static FoodData CreatePoisonedWildApple()
        {
            FoodData food = Create("food_apple_poisoned", "Wild Apple", "Apple", 12.5f, 15f, 1,
                SampleShapeType.Circle, new Color(0.90f, 0.20f, 0.18f, 1f), new Vector2(0.65f, 0.65f));
            food.iconResourcePath = AppleSpritePath;
            food.isPoisoned = true;
            food.poisonChance = 1f;
            food.poisonDuration = DefaultPoisonDuration;
            food.poisonDamagePerSecond = DefaultPoisonDamagePerSecond;
            food.poisonHungerDrainPerSecond = DefaultPoisonHungerDrainPerSecond;
            return food;
        }

        public static FoodData CreateCookedMeat()
        {
            FoodData food = Create("food_meat", "Cooked Meat", "Meat", 40f, 50f, 2,
                SampleShapeType.Capsule, new Color(0.72f, 0.40f, 0.22f, 1f), new Vector2(0.7f, 0.7f));
            food.iconResourcePath = MeatSpritePath;
            ClearPoisonFields(food);
            return food;
        }

        private static void ClearPoisonFields(FoodData food)
        {
            food.isPoisoned = false;
            food.poisonChance = 0f;
            food.poisonDuration = 0f;
            food.poisonDamagePerSecond = 0f;
            food.poisonHungerDrainPerSecond = 0f;
        }
    }
}
