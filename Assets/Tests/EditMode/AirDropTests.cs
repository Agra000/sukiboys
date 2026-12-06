using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Progression;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class AirDropTests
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

            foreach (AirDropCrate crate in new List<AirDropCrate>(AirDropCrate.All))
            {
                if (crate != null) Object.DestroyImmediate(crate.gameObject);
            }
            foreach (LootPickup pickup in new List<LootPickup>(LootPickup.All))
            {
                if (pickup != null) Object.DestroyImmediate(pickup.gameObject);
            }

            PlayerProgression.ClearTestProfile();
            GameplayState.SetActive(true);
            Physics2D.SyncTransforms();
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [Test]
        public void NormalChests_DropNoLegendariesWithoutLadyLuck_AndAtMostOneRandomLegendaryWithLadyLuck()
        {
            // Lady Luck Lv 0: 0% legendary chance in normal chests.
            PlayerProgression.UseInMemoryProfileForTests(0);
            System.Random rng = new System.Random(42);
            for (int i = 0; i < 500; i++)
            {
                WeaponData w = ItemCatalog.PickChestWeapon(rng, i, PlayerProgression.LegendaryChestChance);
                Assert.IsNotNull(w);
                Assert.IsFalse(w.legendary, "Without Lady Luck, normal chests must never roll legendary weapons.");
            }

            // Lady Luck Lv 5 (10% chance): normal chests can drop random legendaries, at most 1 per chest.
            PlayerProgression.UseInMemoryProfileForTests(5);
            for (int lv = 0; lv < 5; lv++)
            {
                Assert.IsTrue(PlayerProgression.TryUpgrade(UpgradeSkill.LadyLuck));
            }

            HashSet<string> seenLegendaries = new HashSet<string>();
            IReadOnlyList<FoodData> foods = ItemCatalog.Foods;
            for (int i = 0; i < 500; i++)
            {
                List<ChestLootEntry> contents = TilemapObstacleConverter.BuildChestContents(rng, foods, true, i);
                int legendaryInChest = 0;
                for (int j = 0; j < contents.Count; j++)
                {
                    if (contents[j].Item is WeaponData w && w.legendary)
                    {
                        legendaryInChest += contents[j].Count;
                        seenLegendaries.Add(w.itemId);
                    }
                }
                Assert.LessOrEqual(legendaryInChest, 1, "A normal chest must never drop more than 1 Legendary item.");
            }

            Assert.GreaterOrEqual(seenLegendaries.Count, 3,
                "With Lady Luck Lv 5, normal chests should be able to roll across the full Legendary pool.");
        }

        [Test]
        public void AirDropManager_SpawnsEvery2Minutes_LandsAndEjectsRandomLegendaryArrowsAndMeat_NoBow()
        {
            GameObject mgrGo = Track(new GameObject("AirDropManager"));
            AirDropManager mgr = mgrGo.AddComponent<AirDropManager>();
            mgr.Configure(new Vector2(192f, 192f), 2.5f, AirDropManager.DefaultDropIntervalSeconds, 7);

            Assert.AreEqual(120f, mgr.DropIntervalSeconds, 0.01f, "Air drops must occur every 2 minutes (120s).");
            Assert.IsNull(mgr.ActiveDrop);

            // Just before 2 minutes -> no drop yet.
            mgr.Tick(119f);
            Assert.AreEqual(0, mgr.SpawnedDropCount);
            Assert.IsNull(mgr.ActiveDrop);

            // Crosses 2 minutes -> first Air Drop spawns and starts descending.
            mgr.Tick(1.5f);
            Assert.AreEqual(1, mgr.SpawnedDropCount);
            Assert.IsNotNull(mgr.ActiveDrop);
            AirDropCrate crate = mgr.ActiveDrop;
            Assert.IsTrue(crate.IsDescending);
            Assert.AreEqual(0, crate.TryOpen().Count, "Crate cannot be opened while still in the air.");

            // Finishes descent -> lands and becomes openable.
            crate.Tick(AirDropCrate.DefaultDescentDuration + 0.1f);
            Assert.IsTrue(crate.IsLanded);
            Assert.IsFalse(crate.IsOpen);

            List<LootPickup> loot = crate.TryOpen();
            Assert.IsTrue(crate.IsOpen);
            Assert.IsNull(mgr.ActiveDrop, "ActiveDrop clears once opened.");

            int legendaryCount = 0;
            bool hasBow = false;
            bool hasArrows = false;
            bool hasMeat = false;
            for (int i = 0; i < loot.Count; i++)
            {
                if (loot[i].Item is WeaponData w && w.legendary) legendaryCount++;
                if (loot[i].Item == ItemCatalog.Arrow) hasBow = true;
                if (loot[i].Item == ItemCatalog.Arrows && loot[i].Count >= 10) hasArrows = true;
                if (loot[i].Item == ItemCatalog.CookedMeat) hasMeat = true;
            }
            Assert.AreEqual(1, legendaryCount, "Air Drop must guarantee exactly 1 random Legendary weapon.");
            Assert.IsFalse(hasBow, "Air Drop must NOT contain a regular Bow.");
            Assert.IsTrue(hasArrows, "Air Drop must contain Arrows.");
            Assert.IsTrue(hasMeat, "Air Drop must contain Cooked Meat.");

            // Another 2 minutes -> spawns a second Air Drop.
            mgr.Tick(120f);
            Assert.AreEqual(2, mgr.SpawnedDropCount);
            Assert.IsNotNull(mgr.ActiveDrop);

            // Multiple drops should vary across the Legendary pool.
            HashSet<string> droppedLegendaries = new HashSet<string>();
            for (int d = 0; d < 25; d++)
            {
                AirDropCrate extra = mgr.SpawnAirDropNow(new Vector2(d * 2f, 0f), 0f);
                List<LootPickup> items = extra.TryOpen();
                for (int k = 0; k < items.Count; k++)
                {
                    if (items[k].Item is WeaponData lw && lw.legendary)
                    {
                        droppedLegendaries.Add(lw.itemId);
                    }
                }
            }
            Assert.GreaterOrEqual(droppedLegendaries.Count, 3,
                "Air Drops should pick randomly across the full Legendary weapon pool.");
        }

        [Test]
        public void BotBrain_NearestSubsetContestAirDrop_AndReturnToNormalWhenOpened()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(0f); // no grace period

            GameObject player = Track(CharacterFactory.CreatePlayer(new Vector2(-80f, -80f)));

            // Place 6 bots at distinct distances from Air Drop at (0, 0).
            GameObject nearA = Track(CharacterFactory.CreateBot("Knight", new Vector2(5f, 0f), null, true, 0, true));
            GameObject nearB = Track(CharacterFactory.CreateBot("Hunter", new Vector2(0f, 8f), null, true, 1, true));
            GameObject midA  = Track(CharacterFactory.CreateBot("Eskimo", new Vector2(-14f, 0f), null, true, 2, true));
            GameObject farA  = Track(CharacterFactory.CreateBot("Caveman", new Vector2(55f, 0f), null, true, 3, true));
            GameObject farB  = Track(CharacterFactory.CreateBot("EggBoy", new Vector2(-60f, 30f), null, true, 4, true));
            GameObject farC  = Track(CharacterFactory.CreateBot("Master", new Vector2(70f, -50f), null, true, 5, true));

            mc.StartMatch(player, new[] { nearA, nearB, midA, farA, farB, farC }, false);

            GameObject mgrGo = Track(new GameObject("AirDropManager"));
            AirDropManager mgr = mgrGo.AddComponent<AirDropManager>();
            mgr.Configure(new Vector2(192f, 192f), 2.5f, 300f, 11);

            AirDropCrate drop = mgr.SpawnAirDropNow(Vector2.zero, 0f);

            BotBrain nearABrain = nearA.GetComponent<BotBrain>();
            BotBrain nearBBrain = nearB.GetComponent<BotBrain>();
            BotBrain farBBrain  = farB.GetComponent<BotBrain>();
            BotBrain farCBrain  = farC.GetComponent<BotBrain>();

            // ~45% of 6 bots = 3 closest bots selected; far bots do NOT contest.
            Assert.AreEqual(3, mgr.ContestingBotCount, "Only the closest ~45% subset of bots should contest.");
            Assert.IsTrue(mgr.ShouldBotContest(nearABrain, drop), "Closest bot must contest the Air Drop.");
            Assert.IsTrue(mgr.ShouldBotContest(nearBBrain, drop), "Second closest bot must contest the Air Drop.");
            Assert.IsFalse(mgr.ShouldBotContest(farBBrain, drop), "Distant bots should NOT abandon their area for the Air Drop.");
            Assert.IsFalse(mgr.ShouldBotContest(farCBrain, drop), "Distant bots should NOT abandon their area for the Air Drop.");

            // Evaluating AI puts contesting bot into ContestAirDrop, while distant bot stays in normal state.
            nearABrain.EvaluateState();
            farCBrain.EvaluateState();
            Assert.AreEqual(BotState.ContestAirDrop, nearABrain.CurrentState);
            Assert.AreNotEqual(BotState.ContestAirDrop, farCBrain.CurrentState);

            // Once Air Drop is opened (by anyone), contesting bots immediately return to normal behavior!
            drop.TryOpen(player);
            Assert.AreEqual(0, mgr.ContestingBotCount);
            Assert.IsFalse(mgr.ShouldBotContest(nearABrain, drop));

            nearABrain.EvaluateState();
            Assert.AreNotEqual(BotState.ContestAirDrop, nearABrain.CurrentState,
                "Bots must immediately return to normal behavior once the Air Drop is opened.");
        }

        [Test]
        public void GameHUD_ShowsGlobalAirDropOnMinimap_AndAlertBannerBelowZoneAlert()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(0f);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            mc.StartMatch(player, null, false);

            GameObject mgrGo = Track(new GameObject("AirDropManager"));
            AirDropManager mgr = mgrGo.AddComponent<AirDropManager>();
            mgr.Configure(new Vector2(192f, 192f), 2.5f, 300f, 99);

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());
            hud.ConfigureMinimap(player.transform, new Vector2(192f, 192f), 3.5f, null, null, 18f);

            hud.RefreshMinimapVisuals();
            hud.RefreshMatchHeaderVisuals();
            Assert.IsFalse(hud.IsAirDropMarkerVisible);
            Assert.IsFalse(hud.IsAirDropBannerVisible);
            Assert.IsNotNull(hud.AirDropBannerRect);
            Assert.IsNotNull(hud.ZoneBannerRect);
            Assert.Less(hud.AirDropBannerRect.anchoredPosition.y, hud.ZoneBannerRect.anchoredPosition.y,
                "Air Drop alert banner must sit directly below the Zone alert banner.");

            // Spawn Air Drop FAR outside player vision radius (50m away) -> still visible globally on minimap & alert banner!
            AirDropCrate drop = mgr.SpawnAirDropNow(new Vector2(50f, 0f), 4f);
            hud.RefreshMinimapVisuals();
            hud.RefreshMatchHeaderVisuals();

            Assert.IsTrue(hud.IsAirDropMarkerVisible, "Air Drop marker must appear globally on minimap regardless of fog-of-war.");
            Assert.IsTrue(hud.IsAirDropBannerVisible, "Air Drop alert banner must appear when drop is incoming.");
            StringAssert.Contains("INCOMING", hud.AirDropBannerDisplay);

            // Landed -> banner updates to LANDED + direction/distance.
            drop.Tick(4.5f);
            hud.RefreshMatchHeaderVisuals();
            StringAssert.Contains("LANDED", hud.AirDropBannerDisplay);

            // Opened -> minimap marker hides, banner briefly shows CLAIMED, then hides after claim duration.
            drop.TryOpen(player);
            hud.RefreshMinimapVisuals();
            hud.RefreshMatchHeaderVisuals();
            Assert.IsFalse(hud.IsAirDropMarkerVisible, "Minimap Air Drop marker must disappear once opened.");
            Assert.IsTrue(hud.IsAirDropBannerVisible);
            StringAssert.Contains("CLAIMED", hud.AirDropBannerDisplay);

            mgr.Tick(AirDropManager.DefaultClaimBannerSeconds + 0.5f);
            hud.RefreshMatchHeaderVisuals();
            Assert.IsFalse(hud.IsAirDropBannerVisible, "Claim banner must auto-hide after its duration.");
        }
    }
}
