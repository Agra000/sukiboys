using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class ChestAndCuteFantasyTests
    {
        [Test]
        public void ConsumeSelectedSlotOnly_DoesNotJumpToOtherSlotsWhenSelectedIsEmpty()
        {
            GameObject playerGo = new GameObject("TestPlayerConsume");
            try
            {
                HealthSystem health = playerGo.AddComponent<HealthSystem>();
                HungerSystem hunger = playerGo.AddComponent<HungerSystem>();
                InventorySystem inventory = playerGo.AddComponent<InventorySystem>();
                PlayerInteractionController interaction = playerGo.AddComponent<PlayerInteractionController>();

                health.TakeDamage(40f, null, "Test", false);
                hunger.Configure(100f, 1.6f, 2f, 4.5f, true);
                hunger.Tick(50f); // drops hunger from 100 to 20

                FoodData berry = FoodData.CreateForestBerry();
                FoodData apple = FoodData.CreateWildApple();

                // Slot 0 = 1 Berry, Slot 1 = 1 Apple
                inventory.SelectSlot(0);
                inventory.TryAddItem(berry, 1);
                inventory.SelectSlot(1);
                inventory.TryAddItem(apple, 1);
                inventory.SelectSlot(0);

                // First consume eats Berry in Slot 0 -> Slot 0 becomes empty
                bool firstEat = interaction.TryConsumeSelectedSlotOnly();
                Assert.IsTrue(firstEat);
                Assert.IsTrue(inventory.GetSlot(0).IsEmpty);
                Assert.AreEqual(1, inventory.GetSlot(1).Count);

                // Second consume while still on empty Slot 0 MUST NOT eat Apple in Slot 1!
                float hungerBefore = hunger.CurrentHunger;
                bool secondEat = interaction.TryConsumeSelectedSlotOnly();
                Assert.IsFalse(secondEat);
                Assert.AreEqual(1, inventory.GetSlot(1).Count);
                Assert.AreEqual(hungerBefore, hunger.CurrentHunger, 0.001f);

                // Switching to Slot 1 allows consuming the Apple
                inventory.SelectSlot(1);
                bool thirdEat = interaction.TryConsumeSelectedSlotOnly();
                Assert.IsTrue(thirdEat);
                Assert.IsTrue(inventory.GetSlot(1).IsEmpty);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void LootChest_OpensSpawnsGlowingPickupsOnceAndCanClose()
        {
            FoodData berry = FoodData.CreateForestBerry();
            FoodData meat = FoodData.CreateCookedMeat();

            LootChest chest = LootChest.Spawn(
                Vector2.zero,
                new[]
                {
                    new ChestLootEntry(berry, 2),
                    new ChestLootEntry(meat, 1)
                }
            );

            List<LootPickup> spawned = null;
            try
            {
                Assert.IsFalse(chest.IsOpen);
                chest.SetPromptVisible(true);
                Assert.IsTrue(chest.PromptVisible);

                spawned = chest.TryOpen();
                Assert.IsTrue(chest.IsOpen);
                Assert.IsFalse(chest.PromptVisible);
                Assert.AreEqual(2, spawned.Count);

                for (int i = 0; i < spawned.Count; i++)
                {
                    Assert.IsNotNull(spawned[i].LootGlow);
                    Assert.IsTrue(spawned[i].IsLaunching);
                }

                // Opening again does not duplicate loot
                List<LootPickup> secondOpen = chest.TryOpen();
                Assert.AreEqual(0, secondOpen.Count);

                // Close returns chest to closed state
                chest.Close();
                Assert.IsFalse(chest.IsOpen);
            }
            finally
            {
                if (spawned != null)
                {
                    for (int i = 0; i < spawned.Count; i++)
                    {
                        if (spawned[i] != null) Object.DestroyImmediate(spawned[i].gameObject);
                    }
                }
                if (chest != null) Object.DestroyImmediate(chest.gameObject);
            }
        }

        [Test]
        public void FortniteLootGlow_AssignsDistinctRarityColorsByItemTier()
        {
            FoodData berry = FoodData.CreateForestBerry();
            FoodData apple = FoodData.CreateWildApple();
            FoodData meat = FoodData.CreateCookedMeat();

            Assert.AreEqual(FortniteLootGlow.UncommonGreen, FortniteLootGlow.GetRarityColor(berry));
            Assert.AreEqual(FortniteLootGlow.RareBlue, FortniteLootGlow.GetRarityColor(apple));
            Assert.AreEqual(FortniteLootGlow.EpicPurple, FortniteLootGlow.GetRarityColor(meat));
        }

        [Test]
        public void CuteFantasyObstacles_ClassifyGiantTreeBuildingAndLowProps()
        {
            GameObject oakGo = new GameObject("CF_Oak_Tree");
            GameObject houseGo = new GameObject("CF_House_Wood_Blue");
            GameObject fenceGo = new GameObject("CF_Fence_H");
            try
            {
                Sprite sample = SampleSpriteFactory.GetSprite(SampleShapeType.Square);

                ChibiForestObstacle oak = oakGo.AddComponent<ChibiForestObstacle>();
                oak.Configure(sample, ChibiForestObstacle.ClassifyFromName("CF_Oak_Tree"));

                ChibiForestObstacle house = houseGo.AddComponent<ChibiForestObstacle>();
                house.Configure(sample, ChibiForestObstacle.ClassifyFromName("CF_House_Wood_Blue"));

                ChibiForestObstacle fence = fenceGo.AddComponent<ChibiForestObstacle>();
                fence.Configure(sample, ChibiForestObstacle.ClassifyFromName("CF_Fence_H"));

                Assert.AreEqual(ObstacleKind.GiantTree, oak.Kind);
                Assert.IsNotNull(oak.SolidCollider);
                Assert.IsNotNull(oak.OccluderCollider);
                Assert.IsNotNull(oak.DynamicShadow);
                Assert.Greater(oak.OccluderRadius, 1.0f);

                Assert.AreEqual(ObstacleKind.Building, house.Kind);
                Assert.IsInstanceOf<BoxCollider2D>(house.SolidCollider);
                Assert.IsNotNull(house.OccluderCollider);
                Assert.IsNotNull(house.DynamicShadow);

                Assert.AreEqual(ObstacleKind.LowObstacle, fence.Kind);
                Assert.IsNotNull(fence.SolidCollider);
                Assert.IsNull(fence.OccluderCollider);
            }
            finally
            {
                Object.DestroyImmediate(oakGo);
                Object.DestroyImmediate(houseGo);
                Object.DestroyImmediate(fenceGo);
            }
        }
    }
}
