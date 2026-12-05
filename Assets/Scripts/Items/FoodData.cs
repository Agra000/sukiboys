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

        public static FoodData CreateForestBerry()
        {
            return Create("food_berry", "Forest Berry", "Berry", 15f, 20f, 5,
                SampleShapeType.Circle, new Color(0.62f, 0.22f, 0.78f, 1f), new Vector2(0.34f, 0.34f));
        }

        public static FoodData CreateWildApple()
        {
            return Create("food_apple", "Wild Apple", "Apple", 25f, 30f, 3,
                SampleShapeType.Circle, new Color(0.90f, 0.20f, 0.18f, 1f), new Vector2(0.5f, 0.5f));
        }

        public static FoodData CreateCookedMeat()
        {
            return Create("food_meat", "Cooked Meat", "Meat", 40f, 50f, 2,
                SampleShapeType.Capsule, new Color(0.72f, 0.40f, 0.22f, 1f), new Vector2(0.7f, 0.7f));
        }
    }
}
