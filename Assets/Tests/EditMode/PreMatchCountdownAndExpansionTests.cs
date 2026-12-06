using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class PreMatchCountdownAndExpansionTests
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
                if (_created[i] != null) Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();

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
        public void MatchController_PreMatchCountdown_FreezesAllEntitiesFor3Seconds_ThenUnlocksIntoGracePeriod()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            // Fresh MatchController defaults to 3s pre-match countdown + 5s grace period.
            Assert.AreEqual(3f, mc.CountdownSeconds, 0.01f);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject bot = Track(CharacterFactory.CreateBot("Flam", Vector2.zero, null, true, 0, true));
            mc.StartMatch(player, new[] { bot }, true);

            GameObject stormGo = Track(new GameObject("StormZone"));
            StormZone storm = stormGo.AddComponent<StormZone>();
            storm.Configure(new Vector2(192f, 192f));
            storm.Bind(mc);

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());

            // At start: frozen in 3-2-1 countdown, StormZone NOT running, match clock stays 00:00.
            Assert.IsTrue(mc.IsInPreMatchCountdown);
            Assert.IsFalse(MatchController.IsMovementAllowedStatic, "All entities must be frozen during 3-2-1 countdown.");
            Assert.IsFalse(mc.IsCombatAllowed);
            Assert.IsFalse(storm.IsRunning, "Storm must NOT start during pre-match countdown.");
            Assert.AreEqual(3, mc.CountdownDisplayNumber);

            hud.RefreshMatchHeaderVisuals();
            Assert.IsTrue(hud.IsCountdownOverlayVisible);
            Assert.AreEqual("3", hud.CountdownOverlayDisplay);
            Assert.AreEqual("00:00", hud.MatchTimerDisplay);

            // Bots must remain frozen while ticking during countdown.
            BotBrain brain = bot.GetComponent<BotBrain>();
            TopDownMover botMover = bot.GetComponent<TopDownMover>();
            brain.Tick(0.2f);
            Assert.AreEqual(Vector2.zero, botMover.MoveInput, "Bots must not move during countdown.");

            // Tick 1s -> "2", still frozen, clock still 00:00.
            mc.Tick(1.0f);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsTrue(mc.IsInPreMatchCountdown);
            Assert.AreEqual("2", hud.CountdownOverlayDisplay);
            Assert.AreEqual(0f, mc.MatchElapsedTime, 0.001f);

            // Tick 1s -> "1", still frozen.
            mc.Tick(1.0f);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsTrue(mc.IsInPreMatchCountdown);
            Assert.AreEqual("1", hud.CountdownOverlayDisplay);

            // Tick 1s -> Countdown ends! "GO!" displays, movement unlocks, Grace Period begins!
            mc.Tick(1.0f);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsFalse(mc.IsInPreMatchCountdown);
            Assert.IsTrue(MatchController.IsMovementAllowedStatic, "Movement must unlock once countdown reaches 0.");
            Assert.IsTrue(mc.IsInGracePeriod, "5s Grace & Scatter period should follow immediately after countdown.");
            Assert.IsTrue(hud.IsCountdownOverlayVisible);
            Assert.AreEqual("GO!", hud.CountdownOverlayDisplay);

            // After 1s of Grace Period, GO! overlay hides cleanly.
            mc.Tick(1.0f);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsFalse(hud.IsCountdownOverlayVisible);
            Assert.IsTrue(mc.IsInGracePeriod);

            // After remaining 4s of Grace Period, StormZone begins!
            mc.Tick(4.1f);
            Assert.IsFalse(mc.IsInGracePeriod);
            Assert.IsTrue(storm.IsRunning);
            Assert.IsNull(storm.transform.Find("NextZoneEdge"),
                "White next-zone circle must not be drawn in the world arena (minimap only, PUBG-style).");
        }

        [Test]
        public void NormalChests_StillDropBowAndArrows_WithMax8ArrowsPerChest()
        {
            System.Random rng = new System.Random(2026);
            IReadOnlyList<FoodData> foods = ItemCatalog.Foods;
            bool sawBow = false;
            bool sawArrows = false;

            for (int i = 0; i < 200; i++)
            {
                bool rich = (i % 4) == 0;
                List<ChestLootEntry> contents = TilemapObstacleConverter.BuildChestContents(rng, foods, rich, i);

                int arrowTotal = 0;
                for (int j = 0; j < contents.Count; j++)
                {
                    if (contents[j].Item == ItemCatalog.Mace)
                    {
                        Assert.Fail("Mace must never appear in normal chests.");
                    }
                    if (contents[j].Item == ItemCatalog.Arrow) sawBow = true;
                    if (contents[j].Item == ItemCatalog.Arrows)
                    {
                        sawArrows = true;
                        arrowTotal += contents[j].Count;
                    }
                }

                Assert.LessOrEqual(arrowTotal, TilemapObstacleConverter.MaxArrowsPerNormalChest,
                    $"Chest {i} exceeded max 8 arrows (actual: {arrowTotal}).");
            }

            Assert.IsTrue(sawBow, "Normal chests must still include the Bow.");
            Assert.IsTrue(sawArrows, "Normal chests must still include Arrows.");
        }

        [Test]
        public void Cornucopia_SpawnsTenStarterChestsByDefault_AndWideStartingRing()
        {
            Assert.AreEqual(10, TilemapObstacleConverter.DefaultCornucopiaChestCount);
            Assert.GreaterOrEqual(MatchController.DefaultCornucopiaRingRadius, 16f,
                "Entities should start well away from the 10 center chests.");

            GameObject arenaGo = Track(new GameObject("Cornucopia10Test"));
            TilemapObstacleConverter converter = arenaGo.AddComponent<TilemapObstacleConverter>();
            converter.InitializeMap();

            int cornucopiaChests = 0;
            IReadOnlyList<LootChest> all = LootChest.All;
            for (int i = 0; i < all.Count; i++)
            {
                if (((Vector2)all[i].transform.position).magnitude <= converter.CornucopiaRadius + 2f)
                {
                    cornucopiaChests++;
                }
            }

            Assert.AreEqual(10, cornucopiaChests, "Cornucopia should spawn 10 starter chests by default.");
            Assert.AreEqual(100, all.Count, "Default expanded arena should spawn exact total of 100 chests (10 Cornucopia + 90 Forest).");
        }

        [Test]
        public void ChestPlacementAndContents_RandomizeAcrossSeeds_WithExactSameTotalAndTrapCount()
        {
            GameObject arenaA = Track(new GameObject("RandomArenaA"));
            TilemapObstacleConverter convA = arenaA.AddComponent<TilemapObstacleConverter>();
            convA.ConfigureChestRandomization(false, 1001);
            convA.InitializeMap();

            List<Vector2> posA = new List<Vector2>(convA.ChestPositions);
            int trapsA = 0;
            foreach (LootChest c in arenaA.GetComponentsInChildren<LootChest>())
            {
                if (c.IsTrap) trapsA++;
            }

            // Destroy A's chests before spawning B so counts stay isolated.
            Object.DestroyImmediate(arenaA);

            GameObject arenaB = Track(new GameObject("RandomArenaB"));
            TilemapObstacleConverter convB = arenaB.AddComponent<TilemapObstacleConverter>();
            convB.ConfigureChestRandomization(false, 9999);
            convB.InitializeMap();

            List<Vector2> posB = new List<Vector2>(convB.ChestPositions);
            int trapsB = 0;
            foreach (LootChest c in arenaB.GetComponentsInChildren<LootChest>())
            {
                if (c.IsTrap) trapsB++;
            }

            Assert.AreEqual(100, posA.Count, "Match A must have exact 100 chests.");
            Assert.AreEqual(100, posB.Count, "Match B must have exact 100 chests.");
            Assert.AreEqual(trapsA, trapsB, "Trap chest count must remain identical across matches.");
            Assert.GreaterOrEqual(trapsA, 30, "35% of 90 forest chests should yield ~32 trap chests.");

            bool anyPositionChanged = false;
            for (int i = 0; i < posA.Count; i++)
            {
                if (Vector2.Distance(posA[i], posB[i]) > 0.5f)
                {
                    anyPositionChanged = true;
                    break;
                }
            }
            Assert.IsTrue(anyPositionChanged, "Chest positions must randomize across different match seeds.");
        }

        [Test]
        public void UnarmedBot_FleesNearbyEnemy_AndHuntsDistantClosedChestForWeapon()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(0f);

            GameObject unarmedBot = Track(CharacterFactory.CreateBot("Flam", Vector2.zero, null, true, 0, true));
            GameObject armedEnemy = Track(CharacterFactory.CreateBot("Knight", new Vector2(9.5f, 0f), null, true, 1, true));
            armedEnemy.GetComponent<InventorySystem>().TryAddItem(ItemCatalog.Sword, 1);

            mc.StartMatch(null, new[] { unarmedBot, armedEnemy }, false);

            // Place a distant unopened forest chest 45u away (beyond old 24u limit).
            LootChest distantChest = LootChest.Spawn(new Vector2(-45f, 0f), new[] { new ChestLootEntry(ItemCatalog.Sword, 1) });
            Assert.IsNotNull(distantChest);

            BotBrain brain = unarmedBot.GetComponent<BotBrain>();
            brain.EvaluateState();
            Assert.AreEqual(BotState.FleeAndHeal, brain.CurrentState,
                "Unarmed bot spotting an enemy at 9.5u must flee immediately.");

            // Once the enemy is out of sight (far away), unarmed bot actively hunts the 45u distant chest for a weapon.
            armedEnemy.transform.position = new Vector3(80f, 80f, 0f);
            Physics2D.SyncTransforms();

            brain.EvaluateState();
            Assert.AreEqual(BotState.Loot, brain.CurrentState,
                "Unarmed bot with no nearby enemy must actively seek a distant closed chest to get a weapon.");
        }

        [Test]
        public void CountdownOverlay_HiddenWhileTitleScreenFreezesGameplay_AppearsWhenGameplayActivates()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            mc.StartMatch(player, null, false);

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());

            // While Title Screen freezes GameplayState, countdown overlay and banner stay hidden and timer stays frozen.
            GameplayState.SetActive(false);
            mc.Tick(2.0f);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsFalse(hud.IsCountdownOverlayVisible, "Countdown overlay must stay hidden while Title Screen is open.");
            Assert.IsFalse(hud.IsGraceBannerVisible, "Countdown banner must stay hidden while Title Screen is open.");
            Assert.AreEqual(3f, mc.CountdownRemaining, 0.01f, "Countdown must not tick while Title Screen is open.");

            // Once Title Screen finishes and GameplayState becomes active, "3" appears cleanly.
            GameplayState.SetActive(true);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsTrue(hud.IsCountdownOverlayVisible, "Countdown overlay must appear once gameplay activates.");
            Assert.AreEqual("3", hud.CountdownOverlayDisplay);
        }
    }
}
