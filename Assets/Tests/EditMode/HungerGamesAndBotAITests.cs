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
    public class HungerGamesAndBotAITests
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

            foreach (HealVisualEffect fx in Object.FindObjectsByType<HealVisualEffect>(FindObjectsSortMode.None))
            {
                if (fx != null) Object.DestroyImmediate(fx.gameObject);
            }
            foreach (LootPickup pickup in Object.FindObjectsByType<LootPickup>(FindObjectsSortMode.None))
            {
                if (pickup != null) Object.DestroyImmediate(pickup.gameObject);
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
        public void MatchController_ArrangesPlayerAndTenBotsInCornucopiaRing()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            List<GameObject> bots = new List<GameObject>();
            for (int i = 0; i < CharacterSkinCatalog.BotCount; i++)
            {
                bots.Add(Track(CharacterFactory.CreateBot(CharacterSkinCatalog.GetBotSkin(i), Vector2.zero, null, true, i, true)));
            }

            mc.StartMatch(player, bots, true);

            int expectedTotal = 1 + CharacterSkinCatalog.BotCount; // 1 Player + 26 Bots = 27
            Assert.AreEqual(expectedTotal, mc.TotalCombatants);
            Assert.AreEqual(expectedTotal, mc.AliveCount);

            // Player should be on the ring at south (~(0, -radius)) facing up toward (0,0)
            float expectedRadius = MatchController.DefaultCornucopiaRingRadius;
            Assert.AreEqual(expectedRadius, ((Vector2)player.transform.position).magnitude, 0.25f);
            Assert.Less(player.transform.position.y, -expectedRadius + 0.5f);

            // Every entity should be separated safely from every other entity on the ring
            List<Vector2> allPos = new List<Vector2> { player.transform.position };
            for (int i = 0; i < bots.Count; i++)
            {
                Vector2 p = bots[i].transform.position;
                Assert.AreEqual(expectedRadius, p.magnitude, 0.25f);
                allPos.Add(p);
            }

            for (int i = 0; i < allPos.Count; i++)
            {
                for (int j = i + 1; j < allPos.Count; j++)
                {
                    Assert.Greater(Vector2.Distance(allPos[i], allPos[j]), 2.0f, "Ring entities should not overlap.");
                }
            }
        }

        [Test]
        public void MatchController_GracePeriodBlocksCombatForFiveSecondsThenAllows()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(5f);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject bot = Track(CharacterFactory.CreateBot("Knight", new Vector2(1.2f, 0f), null, true, 0, true));
            mc.StartMatch(player, new[] { bot }, false);

            WeaponData sword = WeaponData.CreateSword();
            try
            {
                player.GetComponent<InventorySystem>().TryAddItem(sword, 1);
                CombatController combat = player.GetComponent<CombatController>();

                Assert.IsTrue(mc.IsInGracePeriod);
                Assert.IsFalse(mc.IsCombatAllowed);
                Assert.IsFalse(combat.TryAttack(10f), "Attacks must be blocked during the 5s grace period.");

                mc.Tick(4.9f);
                Assert.IsTrue(mc.IsInGracePeriod);
                Assert.IsFalse(combat.TryAttack(11f));

                mc.Tick(0.2f); // now 5.1s
                Assert.IsFalse(mc.IsInGracePeriod);
                Assert.IsTrue(mc.IsCombatAllowed);
                Assert.IsTrue(combat.TryAttack(12f), "Attacks should succeed once grace period ends.");
            }
            finally
            {
                Object.DestroyImmediate(sword);
            }
        }

        [Test]
        public void BotBrain_EquipsWeaponAndEngagesBothOtherBotsAndPlayer()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(0f); // immediate combat

            GameObject botA = Track(CharacterFactory.CreateBot("Knight", new Vector2(0f, 0f), null, true, 0, true));
            GameObject botB = Track(CharacterFactory.CreateBot("Hunter", new Vector2(4f, 0f), null, true, 1, true));
            mc.StartMatch(null, new[] { botA, botB }, false);
            mc.Tick(0.1f);

            WeaponData sword = WeaponData.CreateSword();
            try
            {
                botA.GetComponent<InventorySystem>().TryAddItem(sword, 1);
                BotBrain brainA = botA.GetComponent<BotBrain>();
                brainA.EvaluateState();

                Assert.AreEqual(BotState.EngageCombat, brainA.CurrentState);
                Assert.AreSame(botB.GetComponent<HealthSystem>(), brainA.TargetEnemy);
            }
            finally
            {
                Object.DestroyImmediate(sword);
            }
        }

        [Test]
        public void BotBrain_RespectsTreeCoverLineOfSight()
        {
            GameObject treeGo = Track(new GameObject("CoverTree"));
            treeGo.transform.position = new Vector3(4f, 0f, 0f);
            TreeCover tree = treeGo.AddComponent<TreeCover>();
            tree.Configure(1.1f, 7f, 3.5f);

            GameObject bot = Track(CharacterFactory.CreateBot("Eskimo", new Vector2(0f, 0f), null, true, 0, true));
            GameObject hiddenPlayer = Track(CharacterFactory.CreatePlayer(new Vector2(7.5f, 0f)));
            Physics2D.SyncTransforms();

            BotBrain brain = bot.GetComponent<BotBrain>();
            HealthSystem spotted = brain.FindNearestVisibleEnemy(Vector2.zero, 12f);
            Assert.IsNull(spotted, "Bot must not detect a target hidden behind a tree outside close reveal radius.");
        }

        [Test]
        public void HealVisualEffect_SpawnsFivePlusParticlesOnHealAndRespectsCover()
        {
            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            HealVisualEffect fx = HealVisualEffect.SpawnFor(player.transform);

            Assert.IsNotNull(fx);
            Track(fx.gameObject);
            Assert.GreaterOrEqual(fx.PlusCount, 5);

            // Hidden bot behind cover should NOT spawn visible heal particles
            GameObject hiddenBot = Track(CharacterFactory.CreateBot("RobotGreen", new Vector2(6f, 0f), null, true, 3, true));
            hiddenBot.GetComponent<CoverVisibilityTarget>().SetVisibilityImmediate(0f);
            HealVisualEffect hiddenFx = HealVisualEffect.SpawnFor(hiddenBot.transform);
            Assert.IsNull(hiddenFx, "Hidden targets behind tree cover should not leak heal particles.");
        }

        [Test]
        public void GameHUD_MatchHeaderDisplaysTimerFromZeroZeroAndGraceBanner()
        {
            GameObject mcGo = Track(new GameObject("MatchController"));
            MatchController mc = mcGo.AddComponent<MatchController>();
            mc.Configure(5f);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            mc.StartMatch(player, null, false);

            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(player.GetComponent<HealthSystem>(), player.GetComponent<HungerSystem>(), player.GetComponent<InventorySystem>());

            hud.RefreshMatchHeaderVisuals();
            Assert.AreEqual("00:00", hud.MatchTimerDisplay);
            Assert.IsTrue(hud.IsGraceBannerVisible);

            mc.Tick(65f); // 1 min 05 sec
            hud.RefreshMatchHeaderVisuals();
            Assert.AreEqual("01:05", hud.MatchTimerDisplay);
            Assert.IsFalse(hud.IsGraceBannerVisible);
        }
    }
}
