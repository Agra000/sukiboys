using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Player;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class ExpandedMapMinimapHungerTests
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

            foreach (LootChest chest in new List<LootChest>(LootChest.All))
            {
                if (chest != null)
                {
                    Object.DestroyImmediate(chest.gameObject);
                }
            }
            foreach (LootPickup pickup in new List<LootPickup>(LootPickup.All))
            {
                if (pickup != null)
                {
                    Object.DestroyImmediate(pickup.gameObject);
                }
            }

            GameplayState.SetActive(true);
            Physics2D.SyncTransforms();
        }

        private GameObject Track(GameObject go)
        {
            if (go != null)
            {
                _created.Add(go);
            }
            return go;
        }

        [Test]
        public void MinimapVisibility_HidesEnemiesOutOfRange_AndShowsWithinRange()
        {
            Vector2 playerPos = Vector2.zero;
            float vision = 18f;
            float closeReveal = 3.5f;

            Assert.IsTrue(
                MinimapVisibilityHelper.IsEnemyVisibleOnMinimap(playerPos, new Vector2(10f, 0f), false, null, vision, closeReveal),
                "Living enemy in open sight within vision radius should appear on minimap.");

            Assert.IsFalse(
                MinimapVisibilityHelper.IsEnemyVisibleOnMinimap(playerPos, new Vector2(22f, 0f), false, null, vision, closeReveal),
                "Enemy outside vision radius must NOT appear on minimap.");

            Assert.IsFalse(
                MinimapVisibilityHelper.IsEnemyVisibleOnMinimap(playerPos, new Vector2(5f, 0f), true, null, vision, closeReveal),
                "Dead enemy must NOT appear on minimap.");
        }

        [Test]
        public void MinimapVisibility_HidesEnemiesBehindTreeCover_UnlessInsideCloseRevealRadius()
        {
            GameObject treeGo = Track(new GameObject("MinimapCoverTree"));
            treeGo.transform.position = new Vector3(4f, 0f, 0f);
            TreeCover tree = treeGo.AddComponent<TreeCover>();
            tree.Configure(1.1f, 7f, 3.5f);
            Physics2D.SyncTransforms();

            Vector2 playerPos = Vector2.zero;
            Vector2 hiddenEnemyPos = new Vector2(8f, 0f); // inside 18f vision, but behind tree at x=4

            Assert.IsFalse(
                MinimapVisibilityHelper.IsEnemyVisibleOnMinimap(playerPos, hiddenEnemyPos, false, null, 18f, 3.5f),
                "Enemy hiding behind tree cover outside closeRevealRadius must NOT appear on minimap.");

            // Moving viewer within closeRevealRadius of the enemy reveals them (MOBA bush rule)
            Vector2 closeViewerPos = new Vector2(6f, 0f);
            Assert.IsTrue(
                MinimapVisibilityHelper.IsEnemyVisibleOnMinimap(closeViewerPos, hiddenEnemyPos, false, null, 18f, 3.5f),
                "Enemy inside closeRevealRadius must be revealed on minimap even near cover.");
        }

        [Test]
        public void GameHUD_BuildsTopRightMinimap_AndFiltersEnemyMarkersByRangeAndCover()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject visibleBot = Track(CharacterFactory.CreateBot("Knight", new Vector2(8f, 0f), null, true, 0, true));
            GameObject farBot = Track(CharacterFactory.CreateBot("Hunter", new Vector2(45f, 0f), null, true, 1, true));
            GameObject hiddenBot = Track(CharacterFactory.CreateBot("Eskimo", new Vector2(-9f, 0f), null, true, 2, true));

            // Place tree occluder between player and hiddenBot
            GameObject treeGo = Track(new GameObject("OccluderTree"));
            treeGo.transform.position = new Vector3(-4.5f, 0f, 0f);
            TreeCover tree = treeGo.AddComponent<TreeCover>();
            tree.Configure(1.2f, 7f, 3.5f);
            Physics2D.SyncTransforms();

            hiddenBot.GetComponent<CoverVisibilityTarget>().SetHiddenState(true, 0f, 1f);

            mc.StartMatch(player, new[] { visibleBot, farBot, hiddenBot }, false);

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());
            hud.ConfigureMinimap(player.transform, new Vector2(192f, 192f), 3.5f, null, null, 18f);

            Assert.IsNotNull(hud.MinimapPanelRect, "Minimap panel should be created on HUD.");
            Assert.AreEqual(Vector2.one, hud.MinimapPanelRect.anchorMin, "Minimap must anchor to top-right.");
            Assert.AreEqual(Vector2.one, hud.MinimapPanelRect.anchorMax, "Minimap must anchor to top-right.");
            Assert.IsNotNull(hud.MinimapTexture, "Minimap terrain texture should be baked.");
            Assert.AreEqual(1, hud.VisibleEnemyMarkerCount, "Only the 1 open-sight in-range bot should appear on minimap.");

            // Kill the visible bot -> should immediately vanish from minimap
            visibleBot.GetComponent<HealthSystem>().TakeDamage(500f);
            hud.RefreshMinimapVisuals();
            Assert.AreEqual(0, hud.VisibleEnemyMarkerCount, "Dead bot must disappear from minimap.");
        }

        [Test]
        public void HungerSystem_DefaultDrainIsSlowerForExpandedMap()
        {
            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            HungerSystem playerHunger = player.GetComponent<HungerSystem>();

            Assert.LessOrEqual(playerHunger.DrainPerSecond, 0.55f, "Player hunger drain should be slowed for 10x map.");

            // After 120 seconds of walking, player should still NOT be starving (> 40 hunger remaining)
            playerHunger.Tick(120f);
            Assert.IsFalse(playerHunger.IsStarving, "Player should not starve after 2 minutes of walking.");
            Assert.Greater(playerHunger.CurrentHunger, 40f);

            // Bots also get proportionally slower hunger drain
            GameObject bot = Track(CharacterFactory.CreateBot("Knight", Vector2.zero, null, true, 0, true));
            HungerSystem botHunger = bot.GetComponent<HungerSystem>();
            Assert.LessOrEqual(botHunger.DrainPerSecond, 0.50f, "Bot hunger drain should also be slowed for 10x map.");
        }

        [Test]
        public void TilemapObstacleConverter_DefaultsToExpanded192MapAndSeparatedOuterChests()
        {
            GameObject arenaGo = Track(new GameObject("ExpandedTestArena"));
            TilemapObstacleConverter converter = arenaGo.AddComponent<TilemapObstacleConverter>();

            Assert.AreEqual(192f, converter.ArenaSize.x, 0.01f);
            Assert.AreEqual(192f, converter.ArenaSize.y, 0.01f);
            Assert.GreaterOrEqual(converter.MinChestSpacing, 18f);

            converter.ConfigureChestQuotas(4, 24, 18f);
            converter.InitializeMap();

            List<Vector2> outerChests = new List<Vector2>();
            for (int i = 0; i < converter.ChestPositions.Count; i++)
            {
                Vector2 p = converter.ChestPositions[i];
                if (p.magnitude > converter.CornucopiaRadius + 2f)
                {
                    outerChests.Add(p);
                }
            }

            Assert.GreaterOrEqual(outerChests.Count, 20, "Should spawn abundant separated chests across expanded map.");

            for (int i = 0; i < outerChests.Count; i++)
            {
                for (int j = i + 1; j < outerChests.Count; j++)
                {
                    float dist = Vector2.Distance(outerChests[i], outerChests[j]);
                    Assert.GreaterOrEqual(dist, converter.MinChestSpacing - 0.05f,
                        $"Outer chests {i} and {j} must be widely separated (actual dist: {dist:F2}).");
                }
            }
        }

        [Test]
        public void GameHUD_KillFeed_DisplaysNearMinimap_IncrementsPlayerKills_AndShowsEliminations()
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

            Assert.IsNotNull(hud.KillCounterRect, "Kill counter panel should be created below minimap.");
            Assert.AreEqual(Vector2.one, hud.KillCounterRect.anchorMin, "Kill counter should anchor top-right near minimap.");
            Assert.AreEqual(0, hud.PlayerKillCount);
            Assert.AreEqual(0, hud.ActiveKillFeedCount);

            // Player eliminates Knight with Bow
            botA.GetComponent<HealthSystem>().TakeDamage(200f, player, "Arrow");
            Assert.AreEqual(1, hud.PlayerKillCount);
            Assert.AreEqual(1, mc.PlayerKills);
            Assert.AreEqual(1, hud.ActiveKillFeedCount);
            Assert.AreEqual("You [Bow] Knight", hud.LatestKillFeedText);

            // Hunter starves (does not increment Player kills, but appears in feed)
            botB.GetComponent<HealthSystem>().TakeDamage(200f, null, HungerSystem.StarvationCause);
            Assert.AreEqual(1, hud.PlayerKillCount);
            Assert.AreEqual(2, hud.ActiveKillFeedCount);
            Assert.AreEqual("Hunter starved", hud.LatestKillFeedText);

            // Entries auto-expire after lifetime
            hud.RefreshKillFeed(7.0f);
            Assert.AreEqual(0, hud.ActiveKillFeedCount);
        }

        [Test]
        public void YDepthSorter_HandlesFullExpanded192MapWithoutSinkingBehindGroundOrOverlappingWorldUI()
        {
            GameObject go = Track(new GameObject("DepthTest"));
            YDepthSorter sorter = go.AddComponent<YDepthSorter>();

            int northEdgeOrder = sorter.CalculateOrder(96f);
            int southEdgeOrder = sorter.CalculateOrder(-96f);

            Assert.Greater(northEdgeOrder, SortingOrders.CanopyHighlight,
                "Entities at the northern edge (y=+96) must still render above ground, water, and decor.");
            Assert.Less(southEdgeOrder, SortingOrders.WorldUIBg,
                "Entities at the southern edge (y=-96) must still render below world health bars and prompts.");
        }

        [Test]
        public void BotCharacter_NeverKeepsWhiteCirclePlaceholderSpriteWhenAnimated()
        {
            GameObject bot = Track(CharacterFactory.CreateBot("Knight", Vector2.zero, null, true, 0, true));
            SampleCharacterVisual visual = bot.GetComponent<SampleCharacterVisual>();
            BoyCharacterAnimator anim = bot.GetComponent<BoyCharacterAnimator>();

            Assert.IsNotNull(visual);
            Assert.IsNotNull(visual.BodyRenderer);
            if (anim != null && anim.HasController)
            {
                Assert.AreNotEqual(
                    SampleSpriteFactory.GetSprite(SampleShapeType.Circle),
                    visual.BodyRenderer.sprite,
                    "Animated bot must never keep the white SampleShapeType.Circle placeholder sprite.");
            }
        }
    }
}
