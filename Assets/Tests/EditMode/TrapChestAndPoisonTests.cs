using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class TrapChestAndPoisonTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            GameplayState.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();

            foreach (ChestTrapFog fog in new List<ChestTrapFog>(ChestTrapFog.ActiveFogs))
            {
                if (fog != null) Object.DestroyImmediate(fog.gameObject);
            }
            foreach (LootChest chest in new List<LootChest>(LootChest.All))
            {
                if (chest != null) Object.DestroyImmediate(chest.gameObject);
            }
            foreach (LootPickup pickup in new List<LootPickup>(LootPickup.All))
            {
                if (pickup != null) Object.DestroyImmediate(pickup.gameObject);
            }

            GameplayState.SetActive(true);
            Physics2D.SyncTransforms();
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [Test]
        public void TrapChest_LooksIdenticalBeforeOpen_AndEmitsPurpleFogDamagingAllEntities()
        {
            FoodData berry = FoodData.CreateForestBerry();

            LootChest normalChest = LootChest.Spawn(new Vector2(-10f, 0f), new[] { new ChestLootEntry(berry, 1) });
            LootChest trapChest = LootChest.Spawn(Vector2.zero, new[] { new ChestLootEntry(berry, 1) });
            trapChest.ConfigureTrap(true); // defaults: no loot, wider 5.5u radius, constant 2 HP/s + 2 Hunger/s

            // Closed visuals must be identical so trap chests cannot be spotted beforehand.
            Assert.AreEqual(normalChest.CurrentVisualSprite, trapChest.CurrentVisualSprite,
                "Trap chest must share the exact same closed sprite as a normal chest.");
            Assert.IsFalse(trapChest.HasTriggeredTrap);
            Assert.AreEqual(0, trapChest.ContentCount, "Trap chest must not contain any items.");

            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(5f);

            GameObject player = Track(CharacterFactory.CreatePlayer(new Vector2(3.8f, 0f))); // inside wider 5.5u radius!
            GameObject botInside = Track(CharacterFactory.CreateBot("Knight", new Vector2(-4.0f, 0.5f), null, true, 0, true));
            GameObject botOutside = Track(CharacterFactory.CreateBot("Hunter", new Vector2(12f, 0f), null, true, 1, true));
            mc.StartMatch(player, new[] { botInside, botOutside }, false);

            List<LootPickup> spawned = trapChest.TryOpen(player);
            Assert.IsTrue(trapChest.IsOpen);
            Assert.IsTrue(trapChest.HasTriggeredTrap);
            Assert.IsNotNull(trapChest.ActiveTrapFog, "Opening a trap chest must spawn a ChestTrapFog.");
            Assert.AreEqual(5.5f, trapChest.ActiveTrapFog.MaxRadius, 0.01f, "Trap fog should use expanded 5.5u radius.");
            Assert.AreEqual(4.5f, trapChest.ActiveTrapFog.DamagePerSecond, 0.01f, "Trap fog DPS should be 4.5 HP/s.");
            Assert.AreEqual(3.0f, trapChest.ActiveTrapFog.HungerDrainPerSecond, 0.01f, "Trap fog should drain 3.0 Hunger/s.");
            Assert.Greater(trapChest.ActiveTrapFog.SmokePuffVisualCount, 0, "Trap fog should emit smoke puffs out of the chest.");
            Assert.AreEqual(0, spawned.Count, "Trap chest must NOT eject any items.");

            // Tick fog past expansion so it covers both Player and botInside, but NOT botOutside.
            ChestTrapFog fog = trapChest.ActiveTrapFog;
            fog.Tick(1.0f);
            fog.Tick(1.0f);

            HealthSystem playerHealth = player.GetComponent<HealthSystem>();
            HungerSystem playerHunger = player.GetComponent<HungerSystem>();
            HealthSystem insideHealth = botInside.GetComponent<HealthSystem>();
            HungerSystem insideHunger = botInside.GetComponent<HungerSystem>();
            HealthSystem outsideHealth = botOutside.GetComponent<HealthSystem>();

            Assert.Less(playerHealth.CurrentHealth, 100f, "Player inside trap fog must lose HP.");
            Assert.Less(playerHunger.CurrentHunger, 100f, "Player inside trap fog must also lose Hunger.");
            Assert.AreEqual(ChestTrapFog.DamageCause, playerHealth.LastDamage.Cause);

            Assert.Less(insideHealth.CurrentHealth, 100f, "Bot inside trap fog must also lose HP.");
            Assert.Less(insideHunger.CurrentHunger, 100f, "Bot inside trap fog must also lose Hunger.");
            Assert.AreEqual(ChestTrapFog.DamageCause, insideHealth.LastDamage.Cause);

            Assert.AreEqual(100f, outsideHealth.CurrentHealth, 0.001f, "Entities outside trap fog radius must not take damage.");

            // Fog expires cleanly after totalDuration.
            fog.Tick(7.0f);
            Assert.IsTrue(fog.IsExpired);
            Assert.AreEqual(0, ChestTrapFog.ActiveFogs.Count);
        }

        [Test]
        public void TilemapObstacleConverter_MarksOuterChestsAsTraps_WithoutTrappingCornucopiaByDefault()
        {
            GameObject arenaGo = Track(new GameObject("TrapArenaTest"));
            TilemapObstacleConverter converter = arenaGo.AddComponent<TilemapObstacleConverter>();
            converter.ConfigureChestQuotas(4, 24, 18f);
            converter.ConfigureTrapSettings(0.50f, false, true, false);
            converter.InitializeMap();

            int cornucopiaTraps = 0;
            int outerTraps = 0;
            int outerTotal = 0;

            IReadOnlyList<LootChest> all = LootChest.All;
            for (int i = 0; i < all.Count; i++)
            {
                LootChest c = all[i];
                bool isCornucopia = ((Vector2)c.transform.position).magnitude <= converter.CornucopiaRadius + 2f;
                if (isCornucopia)
                {
                    if (c.IsTrap) cornucopiaTraps++;
                }
                else
                {
                    outerTotal++;
                    if (c.IsTrap) outerTraps++;
                }
            }

            Assert.AreEqual(0, cornucopiaTraps, "Starter Cornucopia chests should remain safe when allowCornucopiaTraps is false.");
            Assert.Greater(outerTotal, 0);
            Assert.Greater(outerTraps, 0, "Forest chests should include trap chests based on trapChestChance.");
            Assert.Less(outerTraps, outerTotal, "Not every forest chest should be a trap at 50% chance.");
        }

        [Test]
        public void PoisonedFruit_LooksIdenticalToHealthy_OnlySpawnsOnePerChest_HalvesRestore_AndDrainsHpAndHungerFor15Seconds()
        {
            // Healthy vs Poisoned visual/name parity & halved restore check.
            FoodData healthyBerry = ItemCatalog.ForestBerry;
            FoodData poisonedBerry = ItemCatalog.PoisonedForestBerry;
            FoodData healthyApple = ItemCatalog.WildApple;
            FoodData poisonedApple = ItemCatalog.PoisonedWildApple;

            Assert.IsFalse(healthyBerry.isPoisoned);
            Assert.IsFalse(healthyApple.isPoisoned);
            Assert.IsFalse(ItemCatalog.CookedMeat.isPoisoned);
            Assert.IsTrue(poisonedBerry.isPoisoned);
            Assert.IsTrue(poisonedApple.isPoisoned);

            Assert.AreEqual(healthyBerry.displayName, poisonedBerry.displayName);
            Assert.AreEqual(healthyBerry.shortName, poisonedBerry.shortName);
            Assert.AreEqual(healthyBerry.iconResourcePath, poisonedBerry.iconResourcePath);
            Assert.AreEqual(FortniteLootGlow.GetRarityColor(healthyBerry), FortniteLootGlow.GetRarityColor(poisonedBerry));
            Assert.AreEqual(healthyBerry.healthRestore * 0.5f, poisonedBerry.healthRestore, 0.001f);
            Assert.AreEqual(healthyBerry.hungerRestore * 0.5f, poisonedBerry.hungerRestore, 0.001f);

            Assert.AreEqual(healthyApple.displayName, poisonedApple.displayName);
            Assert.AreEqual(healthyApple.shortName, poisonedApple.shortName);
            Assert.AreEqual(healthyApple.iconResourcePath, poisonedApple.iconResourcePath);
            Assert.AreEqual(FortniteLootGlow.GetRarityColor(healthyApple), FortniteLootGlow.GetRarityColor(poisonedApple));
            Assert.AreEqual(healthyApple.healthRestore * 0.5f, poisonedApple.healthRestore, 0.001f);
            Assert.AreEqual(healthyApple.hungerRestore * 0.5f, poisonedApple.hungerRestore, 0.001f);
            Assert.AreEqual(15f, poisonedApple.poisonDuration, 0.001f);

            // InjectAtMostOnePoisonedFruit must NEVER output more than 1 poisoned item even when a chest has a stack of 5 berries!
            int chestsWithPoison = 0;
            System.Random rng = new System.Random(12345);
            for (int trial = 0; trial < 100; trial++)
            {
                List<ChestLootEntry> entries = new List<ChestLootEntry>
                {
                    new ChestLootEntry(healthyBerry, 5),
                    new ChestLootEntry(healthyApple, 2)
                };
                TilemapObstacleConverter.InjectAtMostOnePoisonedFruit(entries, rng);

                int totalPoisonedCount = 0;
                int totalItems = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    totalItems += entries[i].Count;
                    if (entries[i].Item is FoodData f && f.isPoisoned)
                    {
                        totalPoisonedCount += entries[i].Count;
                    }
                }
                Assert.AreEqual(7, totalItems, "Total fruit count in chest must be preserved.");
                Assert.LessOrEqual(totalPoisonedCount, 1, "A chest must drop at most 1 poisoned fruit, never a full stack of 5.");
                if (totalPoisonedCount == 1) chestsWithPoison++;
            }
            Assert.Greater(chestsWithPoison, 35, "~55% of chests should contain 1 poisoned fruit.");
            Assert.Less(chestsWithPoison, 75, "~55% of chests should contain 1 poisoned fruit.");

            // Player eats Poisoned Wild Apple: initial +12.5 HP and +15 Hunger (half of healthy), then 15s poison drains -15 HP & -15 Hunger (-1/s each).
            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            HealthSystem playerHealth = player.GetComponent<HealthSystem>();
            HungerSystem playerHunger = player.GetComponent<HungerSystem>();
            PoisonEffect playerPoison = player.GetComponent<PoisonEffect>();

            playerHealth.TakeDamage(30f); // 70 HP
            playerHunger.Spend(40f);      // 60 Hunger

            Assert.IsTrue(playerHunger.Eat(poisonedApple));
            Assert.IsTrue(playerHunger.LastEatWasPoisoned);
            Assert.IsTrue(playerPoison.IsPoisoned);
            Assert.AreEqual(15f, playerPoison.RemainingTime, 0.01f);
            Assert.AreEqual(82.5f, playerHealth.CurrentHealth, 0.01f, "Poisoned apple gives half healthy HP restore (+12.5).");
            Assert.AreEqual(75f, playerHunger.CurrentHunger, 0.01f, "Poisoned apple gives half healthy hunger restore (+15).");

            for (int i = 0; i < 15; i++)
            {
                playerPoison.Tick(1f);
            }
            Assert.IsFalse(playerPoison.IsPoisoned, "Poison must end after 15 seconds.");
            Assert.AreEqual(67.5f, playerHealth.CurrentHealth, 0.01f, "15s of 1 HP/s poison should drain 15 HP.");
            Assert.AreEqual(60f, playerHunger.CurrentHunger, 0.01f, "15s of 1 Hunger/s poison should drain 15 Hunger.");
            Assert.AreEqual(PoisonEffect.DamageCause, playerHealth.LastDamage.Cause);

            // Eating healthy fruit heals full amount and never poisons.
            Assert.IsTrue(playerHunger.Eat(healthyBerry));
            Assert.IsFalse(playerHunger.LastEatWasPoisoned);
            Assert.IsFalse(playerPoison.IsPoisoned);
            Assert.AreEqual(82.5f, playerHealth.CurrentHealth, 0.01f);
            Assert.AreEqual(80f, playerHunger.CurrentHunger, 0.01f);

            // Bot also suffers 15s HP + Hunger poison drain (-1/s each) when eating a poisoned fruit.
            GameObject bot = Track(CharacterFactory.CreateBot("Knight", new Vector2(4f, 0f), null, true, 0, true));
            HealthSystem botHealth = bot.GetComponent<HealthSystem>();
            HungerSystem botHunger = bot.GetComponent<HungerSystem>();
            PoisonEffect botPoison = bot.GetComponent<PoisonEffect>();

            botHealth.TakeDamage(20f); // 80 HP
            botHunger.Spend(30f);      // 70 Hunger
            Assert.IsTrue(botHunger.Eat(poisonedBerry));
            Assert.IsTrue(botPoison.IsPoisoned);
            Assert.AreEqual(87.5f, botHealth.CurrentHealth, 0.01f);
            Assert.AreEqual(80f, botHunger.CurrentHunger, 0.01f);

            botPoison.Tick(15f);
            Assert.IsFalse(botPoison.IsPoisoned);
            Assert.AreEqual(72.5f, botHealth.CurrentHealth, 0.01f);
            Assert.AreEqual(65f, botHunger.CurrentHunger, 0.01f);
        }

        [Test]
        public void GameHUD_AndWorldHealthBar_TurnGreenFor15Seconds_AndShowMinecraftEffectNextToMinimap()
        {
            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject bot = Track(CharacterFactory.CreateBot("Knight", new Vector2(4f, 0f), null, true, 0, true));

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());

            hud.RefreshVitals(0f);
            hud.RefreshStatusEffects(0f);

            // Before poison: HP bar is red (R > G) and Minecraft poison card is hidden.
            Assert.Greater(hud.CurrentHealthBarColor.r, hud.CurrentHealthBarColor.g, "Healthy HP bar should be red.");
            Assert.IsFalse(hud.IsPoisonEffectVisible);
            Assert.IsNotNull(hud.PoisonEffectRect);
            Assert.IsNotNull(hud.MinimapPanelRect);
            Assert.AreEqual(Vector2.one, hud.PoisonEffectRect.anchorMax, "Poison card should anchor top-right near minimap.");
            Assert.Less(hud.PoisonEffectRect.anchoredPosition.x, hud.MinimapPanelRect.anchoredPosition.x,
                "Minecraft-style poison card should sit directly to the left of the minimap.");

            // Apply 15s poison to Player -> HP bar turns green and poison card shows 0:15.
            PoisonEffect playerPoison = player.GetComponent<PoisonEffect>();
            playerPoison.ApplyPoison(15f, 2f, 2f);
            hud.RefreshVitals(0.25f);
            hud.RefreshStatusEffects(0.25f);

            Assert.Greater(hud.CurrentHealthBarColor.g, hud.CurrentHealthBarColor.r, "Poisoned HP bar must turn green.");
            Assert.Greater(hud.CurrentHungerBarColor.g, hud.CurrentHungerBarColor.b, "Poisoned Hunger bar should tint sickly green.");
            Assert.IsTrue(hud.IsPoisonEffectVisible, "Poison card next to minimap must become visible.");
            Assert.AreEqual("0:15", hud.PoisonTimerDisplay);

            // After 5 seconds -> timer displays 0:10 and bar is still green.
            playerPoison.Tick(5f);
            hud.RefreshVitals(5.25f);
            hud.RefreshStatusEffects(5.25f);
            Assert.IsTrue(hud.IsPoisonEffectVisible);
            Assert.AreEqual("0:10", hud.PoisonTimerDisplay);
            Assert.Greater(hud.CurrentHealthBarColor.g, hud.CurrentHealthBarColor.r);

            // After full 15 seconds -> poison expires, card hides, HP bar returns to red.
            playerPoison.Tick(10.1f);
            hud.RefreshVitals(15.35f);
            hud.RefreshStatusEffects(15.35f);
            Assert.IsFalse(hud.IsPoisonEffectVisible);
            Assert.Greater(hud.CurrentHealthBarColor.r, hud.CurrentHealthBarColor.g, "HP bar must return to red after poison ends.");

            // Bot WorldHealthBar: even at low HP (25%, normally red), turns green while poisoned.
            HealthSystem botHealth = bot.GetComponent<HealthSystem>();
            WorldHealthBar botBar = bot.GetComponent<WorldHealthBar>();
            PoisonEffect botPoison = bot.GetComponent<PoisonEffect>();
            botHealth.TakeDamage(75f); // 25 HP -> red
            botBar.Refresh();
            Assert.Greater(botBar.CurrentFillColor.r, botBar.CurrentFillColor.g, "Low HP bot bar should normally be red.");

            botPoison.ApplyPoison(15f, 2f, 2f);
            botBar.Refresh();
            Assert.Greater(botBar.CurrentFillColor.g, botBar.CurrentFillColor.r, "Poisoned bot WorldHealthBar must turn green.");
        }

        [Test]
        public void KillFeed_FormatsTrapChestAndPoisonEliminations()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject botA = Track(CharacterFactory.CreateBot("Knight", new Vector2(4f, 0f), null, true, 0, true));
            GameObject botB = Track(CharacterFactory.CreateBot("Hunter", new Vector2(-4f, 0f), null, true, 1, true));
            mc.StartMatch(player, new[] { botA, botB }, false);

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());

            botA.GetComponent<HealthSystem>().TakeDamage(200f, null, ChestTrapFog.DamageCause);
            Assert.AreEqual("Knight was caught in a trap chest", hud.LatestKillFeedText);

            botB.GetComponent<HealthSystem>().TakeDamage(200f, null, PoisonEffect.DamageCause);
            Assert.AreEqual("Hunter died from poison", hud.LatestKillFeedText);
        }

        [Test]
        public void PoisonSword_Applies5SecondPoisonEffectOnHit_AndGameOverDescribesTrapAndPoisonDeaths()
        {
            WeaponData poisonSword = WeaponData.CreatePoisonSword();
            Assert.AreEqual(5f, poisonSword.poisonOnHitSeconds, 0.01f);
            Assert.AreEqual(3f, poisonSword.poisonOnHitDps, 0.01f);

            GameObject attacker = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject target = Track(CharacterFactory.CreateBot("Knight", new Vector2(1.5f, 0f), null, true, 0, true));
            HealthSystem targetHealth = target.GetComponent<HealthSystem>();
            HungerSystem targetHunger = target.GetComponent<HungerSystem>();
            PoisonEffect targetPoison = target.GetComponent<PoisonEffect>();

            CharacterStatus.ApplyWeaponSpecials(poisonSword, targetHealth, attacker);
            Assert.IsTrue(targetPoison.IsPoisoned, "Poison Sword hit must apply PoisonEffect.");
            Assert.AreEqual(5f, targetPoison.RemainingTime, 0.01f);

            float hungerBefore = targetHunger.CurrentHunger;
            targetPoison.Tick(5f);
            Assert.IsFalse(targetPoison.IsPoisoned, "Poison Sword poison should expire after 5 seconds.");
            Assert.AreEqual(85f, targetHealth.CurrentHealth, 0.01f, "5s of 3 HP/s should drain 15 HP.");
            Assert.AreEqual(hungerBefore, targetHunger.CurrentHunger, 0.01f, "Poison Sword should not drain Hunger.");

            Assert.AreEqual("Caught in a trap chest",
                GameOverController.DescribeDeath(new DamageInfo(10f, null, ChestTrapFog.DamageCause)));
            Assert.AreEqual("Died from poison",
                GameOverController.DescribeDeath(new DamageInfo(10f, null, PoisonEffect.DamageCause)));
        }

        [Test]
        public void EatingHealthyFoodOrMeat_AfterPoisonExpires_NeverReappliesPoison_AndPoisonedFruitDoesNotStack()
        {
            Assert.AreEqual(1, ItemCatalog.PoisonedForestBerry.maxStack, "Poisoned Berry must not stack across chests.");
            Assert.AreEqual(1, ItemCatalog.PoisonedWildApple.maxStack, "Poisoned Apple must not stack across chests.");
            Assert.AreEqual(0f, ItemCatalog.CookedMeat.poisonDuration, 0.001f);
            Assert.AreEqual(0f, ItemCatalog.ForestBerry.poisonDuration, 0.001f);
            Assert.AreEqual(0f, ItemCatalog.WildApple.poisonDuration, 0.001f);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            HealthSystem health = player.GetComponent<HealthSystem>();
            HungerSystem hunger = player.GetComponent<HungerSystem>();
            PoisonEffect poison = player.GetComponent<PoisonEffect>();
            InventorySystem inv = player.GetComponent<InventorySystem>();

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(health, hunger, inv);

            int endedCount = 0;
            poison.OnPoisonEnded += () => endedCount++;

            // Put poisoned berry in slot 0, meat in slot 1, healthy berry in slot 2, healthy apple in slot 3.
            inv.SelectSlot(0);
            Assert.AreEqual(1, inv.TryAddItem(ItemCatalog.PoisonedForestBerry, 1));
            Assert.AreEqual(1, inv.TryAddItem(ItemCatalog.CookedMeat, 1));
            Assert.AreEqual(2, inv.TryAddItem(ItemCatalog.ForestBerry, 2));
            Assert.AreEqual(1, inv.TryAddItem(ItemCatalog.WildApple, 1));

            // Eat poisoned berry -> 15s poison begins.
            Assert.IsTrue(inv.ConsumeSelectedFood());
            Assert.IsTrue(poison.IsPoisoned);
            Assert.AreEqual(15f, poison.RemainingTime, 0.01f);

            // Tick 5s, then eat Meat while still poisoned: restores HP/Hunger, does NOT cure or reset timer to 15s.
            poison.Tick(5f);
            Assert.AreEqual(10f, poison.RemainingTime, 0.05f);
            inv.SelectSlot(1);
            Assert.IsTrue(inv.ConsumeSelectedFood());
            Assert.IsFalse(hunger.LastEatWasPoisoned);
            Assert.IsTrue(poison.IsPoisoned);
            Assert.AreEqual(10f, poison.RemainingTime, 0.05f, "Eating Meat while poisoned must not reset poison timer.");

            // Finish remaining 10s -> poison ends cleanly at 0:00 and OnPoisonEnded fires.
            poison.Tick(10.1f);
            hud.RefreshVitals(16f);
            hud.RefreshStatusEffects(16f);
            Assert.IsFalse(poison.IsPoisoned);
            Assert.AreEqual(0f, poison.RemainingTime, 0.001f);
            Assert.AreEqual(1, endedCount, "OnPoisonEnded must fire when poison naturally expires.");
            Assert.IsFalse(hud.IsPoisonEffectVisible);
            Assert.Greater(hud.CurrentHealthBarColor.r, hud.CurrentHealthBarColor.g);

            // Now eat healthy Berry, healthy Apple, and fresh Meat AFTER poison ended -> must NEVER re-apply poison!
            inv.SelectSlot(2);
            Assert.IsTrue(inv.ConsumeSelectedFood());
            Assert.IsFalse(poison.IsPoisoned, "Healthy Berry must never re-apply poison.");
            Assert.IsFalse(hunger.LastEatWasPoisoned);

            inv.SelectSlot(3);
            Assert.IsTrue(inv.ConsumeSelectedFood());
            Assert.IsFalse(poison.IsPoisoned, "Healthy Apple must never re-apply poison.");
            Assert.IsFalse(hunger.LastEatWasPoisoned);

            inv.SelectSlot(1);
            inv.TryAddItem(ItemCatalog.CookedMeat, 1);
            Assert.IsTrue(inv.ConsumeSelectedFood());
            Assert.IsFalse(poison.IsPoisoned, "Cooked Meat must never re-apply poison.");
            Assert.IsFalse(hunger.LastEatWasPoisoned);

            float hpAfterHealthy = health.CurrentHealth;
            poison.Tick(5f);
            hud.RefreshVitals(22f);
            hud.RefreshStatusEffects(22f);
            Assert.AreEqual(hpAfterHealthy, health.CurrentHealth, 0.001f, "No lingering poison damage should occur.");
            Assert.IsFalse(hud.IsPoisonEffectVisible);
        }
    }
}
