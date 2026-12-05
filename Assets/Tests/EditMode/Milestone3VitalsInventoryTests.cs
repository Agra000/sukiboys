using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Items;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class Milestone3VitalsInventoryTests
    {
        private readonly List<Object> _cleanup = new List<Object>();

        private GameObject NewCharacter(string name)
        {
            GameObject go = new GameObject(name);
            go.AddComponent<HealthSystem>();
            go.AddComponent<HungerSystem>();
            go.AddComponent<InventorySystem>();
            _cleanup.Add(go);
            return go;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (LootPickup pickup in new List<LootPickup>(LootPickup.All))
            {
                if (pickup != null)
                {
                    Object.DestroyImmediate(pickup.gameObject);
                }
            }
            foreach (Object o in _cleanup)
            {
                if (o != null)
                {
                    Object.DestroyImmediate(o);
                }
            }
            _cleanup.Clear();
        }

        [Test]
        public void Health_DamageAndHeal_AreClamped_AndDiedFiresOnce()
        {
            HealthSystem health = NewCharacter("Health").GetComponent<HealthSystem>();
            int diedCount = 0;
            DamageInfo lastDeath = default;
            health.OnDied += info => { diedCount++; lastDeath = info; };

            health.TakeDamage(30f);
            Assert.AreEqual(70f, health.CurrentHealth, 0.001f);

            Assert.AreEqual(30f, health.Heal(500f), 0.001f);
            Assert.AreEqual(100f, health.CurrentHealth, 0.001f);

            health.TakeDamage(250f, null, "Test Cause");
            Assert.AreEqual(0f, health.CurrentHealth, 0.001f);
            Assert.IsTrue(health.IsDead);

            Assert.IsFalse(health.TakeDamage(10f));
            Assert.AreEqual(0f, health.Heal(50f), 0.001f);
            Assert.AreEqual(1, diedCount);
            Assert.AreEqual("Test Cause", lastDeath.Cause);
        }

        [Test]
        public void Hunger_AtZero_AppliesStarvationDamage()
        {
            GameObject go = NewCharacter("Starver");
            HealthSystem health = go.GetComponent<HealthSystem>();
            HungerSystem hunger = go.GetComponent<HungerSystem>();
            hunger.Configure(100f, 50f, 2f, 4.5f);

            hunger.Tick(2f); // exactly drained to 0
            Assert.AreEqual(0f, hunger.CurrentHunger, 0.001f);
            Assert.IsTrue(hunger.IsStarving);
            Assert.AreEqual(100f, health.CurrentHealth, 0.001f);

            hunger.Tick(1f);
            Assert.AreEqual(95.5f, health.CurrentHealth, 0.001f);
            Assert.AreEqual(HungerSystem.StarvationCause, health.LastDamage.Cause);
        }

        [Test]
        public void Hunger_DrainsFasterWhileSprinting()
        {
            GameObject go = NewCharacter("Sprinter");
            TopDownMover mover = go.AddComponent<TopDownMover>();
            HungerSystem hunger = go.GetComponent<HungerSystem>();
            hunger.Configure(100f, 2f, 2f, 4.5f);

            hunger.Tick(5f);
            Assert.AreEqual(90f, hunger.CurrentHunger, 0.001f);

            mover.SetMoveInput(Vector2.right, true);
            hunger.Tick(5f);
            Assert.AreEqual(70f, hunger.CurrentHunger, 0.001f);
        }

        [Test]
        public void EatingFood_RestoresBothHealthAndHunger()
        {
            GameObject go = NewCharacter("Eater");
            HealthSystem health = go.GetComponent<HealthSystem>();
            HungerSystem hunger = go.GetComponent<HungerSystem>();
            hunger.Configure(100f, 10f, 2f, 4.5f);
            hunger.Tick(5f); // hunger 50
            health.TakeDamage(60f); // hp 40

            Assert.IsTrue(hunger.Eat(ItemCatalog.WildApple)); // +25 HP, +30 hunger

            Assert.AreEqual(65f, health.CurrentHealth, 0.001f);
            Assert.AreEqual(80f, hunger.CurrentHunger, 0.001f);
        }

        [Test]
        public void Inventory_StacksFood_AndRejectsWhenFull()
        {
            InventorySystem inv = NewCharacter("Inv").GetComponent<InventorySystem>();

            Assert.AreEqual(7, inv.TryAddItem(ItemCatalog.ForestBerry, 7));
            Assert.AreEqual(5, inv.GetSlot(0).Count);
            Assert.AreEqual(2, inv.GetSlot(1).Count);

            Assert.AreEqual(3, inv.TryAddItem(ItemCatalog.ForestBerry, 3)); // tops up slot 1 to 5
            Assert.AreEqual(5, inv.GetSlot(1).Count);

            inv.TryAddItem(ItemCatalog.CookedMeat, 2);
            inv.TryAddItem(ItemCatalog.CookedMeat, 2);
            inv.TryAddItem(ItemCatalog.WildApple, 3);

            Assert.IsFalse(inv.HasFreeSlot);
            Assert.IsFalse(inv.CanAccept(ItemCatalog.WildApple));
            Assert.AreEqual(0, inv.TryAddItem(ItemCatalog.WildApple, 1));
        }

        [Test]
        public void Inventory_ConsumeSelectedFood_RemovesOneAndRestores()
        {
            GameObject go = NewCharacter("Consumer");
            InventorySystem inv = go.GetComponent<InventorySystem>();
            HealthSystem health = go.GetComponent<HealthSystem>();
            health.TakeDamage(50f);

            inv.TryAddItem(ItemCatalog.ForestBerry, 3);
            inv.SelectSlot(0);

            Assert.IsTrue(inv.ConsumeSelectedFood());
            Assert.AreEqual(2, inv.GetSlot(0).Count);
            Assert.AreEqual(65f, health.CurrentHealth, 0.001f);

            inv.SelectSlot(3);
            Assert.IsFalse(inv.ConsumeSelectedFood(), "Empty slot cannot be eaten");
            Assert.IsTrue(inv.ConsumeAnyFood(), "Quick eat falls back to any food slot");
            Assert.AreEqual(1, inv.GetSlot(0).Count);
        }

        [Test]
        public void Inventory_DropSlot_SpawnsPickup_ThatCanBeCollectedAgain()
        {
            InventorySystem inv = NewCharacter("Dropper").GetComponent<InventorySystem>();
            InventorySystem other = NewCharacter("Collector").GetComponent<InventorySystem>();
            inv.TryAddItem(ItemCatalog.WildApple, 2);

            LootPickup pickup = inv.DropSlot(0, new Vector2(3f, 1f));

            Assert.IsNotNull(pickup);
            Assert.IsTrue(inv.GetSlot(0).IsEmpty);
            Assert.AreEqual(ItemCatalog.WildApple, pickup.Item);
            Assert.AreEqual(2, pickup.Count);
            Assert.IsFalse(pickup.CanBeCollectedBy(inv.gameObject), "Dropper briefly ignores its own drop");

            Assert.AreEqual(2, pickup.TryCollect(other));
            Assert.AreEqual(2, other.CountOf(ItemCatalog.WildApple));
            Assert.IsTrue(pickup == null, "Fully collected pickup is destroyed");
        }

        [Test]
        public void Inventory_SwapWhenFull_PutsSelectedItemOnGround()
        {
            InventorySystem inv = NewCharacter("Swapper").GetComponent<InventorySystem>();
            for (int i = 0; i < inv.SlotCount; i++)
            {
                inv.TryAddItem(ItemCatalog.CookedMeat, 2);
            }
            inv.SelectSlot(2);
            LootPickup ground = LootPickup.Spawn(ItemCatalog.WildApple, 1, Vector2.zero);

            Assert.IsTrue(inv.SwapSelectedWithPickup(ground));

            Assert.AreEqual(ItemCatalog.WildApple, inv.GetSlot(2).Item);
            Assert.AreEqual(ItemCatalog.CookedMeat, ground.Item);
            Assert.AreEqual(2, ground.Count);
        }
    }
}
