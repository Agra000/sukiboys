using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.Player;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class BotSkinsAndFeedbackTests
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
            GameplayState.SetActive(true);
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
        public void CharacterSkinCatalog_HasTenUniqueNonBoySkins()
        {
            Assert.AreEqual(26, CharacterSkinCatalog.BotCount);
            HashSet<string> unique = new HashSet<string>();

            for (int i = 0; i < CharacterSkinCatalog.BotSkinNames.Length; i++)
            {
                string skin = CharacterSkinCatalog.BotSkinNames[i];
                Assert.IsFalse(string.IsNullOrEmpty(skin));
                Assert.AreNotEqual(CharacterSkinCatalog.PlayerSkinName, skin, "Boy skin is reserved for the Player.");
                Assert.IsTrue(unique.Add(skin), $"Duplicate bot skin found: {skin}");
            }

            Assert.AreEqual(26, unique.Count);
        }

        [Test]
        public void CreateBot_UsesRequestedNonBoySkinAndAttachesPatrolCoverAndHealth()
        {
            GameObject bot = Track(CharacterFactory.CreateBot("Knight", new Vector2(4f, 3f), null, true, 0, false));

            Assert.AreEqual("Bot_Knight", bot.name);
            Assert.AreEqual(GameLayers.Combatant, bot.layer);
            Assert.IsNotNull(bot.GetComponent<TopDownMover>());
            Assert.IsNotNull(bot.GetComponent<BotPatrolController>());
            Assert.IsNotNull(bot.GetComponent<HealthSystem>());
            Assert.IsNotNull(bot.GetComponent<TrainingDummy>());
            WorldHealthBar bar = bot.GetComponent<WorldHealthBar>();
            Assert.IsNotNull(bar);
            Assert.AreEqual("Knight", bar.DisplayName);
            Assert.IsTrue(bar.IsNameVisible);

            CoverVisibilityTarget cover = bot.GetComponent<CoverVisibilityTarget>();
            Assert.IsNotNull(cover);
            cover.SetVisibilityImmediate(0f);
            bar.Refresh();
            Assert.IsFalse(bar.IsNameVisible, "Bot name label must hide together with health bar behind cover.");
            cover.SetVisibilityImmediate(1f);
            bar.Refresh();
            Assert.IsTrue(bar.IsNameVisible);

            BoyCharacterAnimator animator = bot.GetComponent<BoyCharacterAnimator>();
            Assert.IsNotNull(animator);
            Assert.AreEqual("Knight", animator.SkinName);

            // Passing "Boy" to CreateBot must fall back to a non-Boy bot skin.
            GameObject fallbackBot = Track(CharacterFactory.CreateBot("Boy", Vector2.zero, null, true, 2));
            Assert.AreNotEqual("Boy", fallbackBot.GetComponent<BoyCharacterAnimator>().SkinName);
        }

        [Test]
        public void BotPatrolController_SteersWhenAliveAndStopsWhenDead()
        {
            GameObject bot = Track(CharacterFactory.CreateBot("Hunter", new Vector2(2f, 2f), null, true, 1, false));
            TopDownMover mover = bot.GetComponent<TopDownMover>();
            BotPatrolController patrol = bot.GetComponent<BotPatrolController>();
            HealthSystem health = bot.GetComponent<HealthSystem>();

            patrol.Tick(0.1f);
            Assert.Greater(mover.MoveInput.sqrMagnitude, 0.01f, "Living bot should steer along its patrol path.");

            health.TakeDamage(999f, null, "Test");
            patrol.Tick(0.1f);
            Assert.AreEqual(Vector2.zero, mover.MoveInput, "Dead bot must stop moving immediately.");
        }

        [Test]
        public void HealthSystem_OnAnyDamagedAndOnRevived_FireWithExpectedData()
        {
            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject bot = Track(CharacterFactory.CreateBot("Eskimo", new Vector2(2f, 0f)));
            HealthSystem botHealth = bot.GetComponent<HealthSystem>();

            HealthSystem capturedTarget = null;
            DamageInfo capturedInfo = default;
            bool revivedFired = false;

            void OnAny(HealthSystem target, DamageInfo info)
            {
                capturedTarget = target;
                capturedInfo = info;
            }

            HealthSystem.OnAnyDamaged += OnAny;
            botHealth.OnRevived += () => revivedFired = true;
            try
            {
                bool applied = botHealth.TakeDamage(25f, player, "Iron Sword");
                Assert.IsTrue(applied);
                Assert.AreSame(botHealth, capturedTarget);
                Assert.AreEqual(25f, capturedInfo.Amount);
                Assert.AreSame(player, capturedInfo.Attacker);

                botHealth.TakeDamage(200f, player, "Iron Sword");
                Assert.IsTrue(botHealth.IsDead);

                botHealth.Revive();
                Assert.IsTrue(revivedFired);
                Assert.IsFalse(botHealth.IsDead);
            }
            finally
            {
                HealthSystem.OnAnyDamaged -= OnAny;
            }
        }

        [Test]
        public void GameHUD_SpawnsDamageNumberOnlyWhenPlayerDealsDamage()
        {
            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameObject botA = Track(CharacterFactory.CreateBot("Caveman", new Vector2(3f, 0f)));
            GameObject botB = Track(CharacterFactory.CreateBot("Master", new Vector2(5f, 0f)));

            // Damage from a non-player attacker should not spawn a player damage popup.
            botA.GetComponent<HealthSystem>().TakeDamage(15f, botB, "Other");
            Assert.AreEqual(0, hud.ActiveDamagePopupCount);

            // Damage dealt by the player spawns a temporary floating damage popup.
            botA.GetComponent<HealthSystem>().TakeDamage(25f, player, "Iron Sword");
            Assert.AreEqual(1, hud.ActiveDamagePopupCount);

            // Self/starvation damage on the player should not spawn an enemy damage popup.
            player.GetComponent<HealthSystem>().TakeDamage(10f, player, "Self");
            Assert.AreEqual(1, hud.ActiveDamagePopupCount);
        }

        [Test]
        public void GameHUD_StarvingAlertActivatesOnLowAndZeroHungerAndHidesWhenFedOrDead()
        {
            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            HealthSystem health = player.GetComponent<HealthSystem>();
            HungerSystem hunger = player.GetComponent<HungerSystem>();
            InventorySystem inventory = player.GetComponent<InventorySystem>();
            hud.Bind(health, hunger, inventory);

            // Full hunger -> alert hidden
            hunger.Configure(100f, 10f, 1f, 5f, true);
            hud.RefreshStarvingAlertVisuals(1f);
            Assert.IsFalse(hud.IsStarvingAlertVisible);
            Assert.IsFalse(hud.IsStarvingVignetteVisible);

            // Drop to 15% hunger -> low hunger warning visible
            hunger.Tick(8.5f);
            hud.RefreshStarvingAlertVisuals(2f);
            Assert.IsTrue(hud.IsStarvingAlertVisible);
            Assert.IsTrue(hud.IsStarvingVignetteVisible);

            // Drop to 0% hunger -> starving alert visible
            hunger.Tick(2f);
            Assert.IsTrue(hunger.IsStarving);
            hud.RefreshStarvingAlertVisuals(3f);
            Assert.IsTrue(hud.IsStarvingAlertVisible);
            Assert.IsTrue(hud.IsStarvingVignetteVisible);

            // Eat food -> alert clears
            hunger.RestoreHunger(50f);
            hud.RefreshStarvingAlertVisuals(4f);
            Assert.IsFalse(hud.IsStarvingAlertVisible);
            Assert.IsFalse(hud.IsStarvingVignetteVisible);

            // Starving again, then player dies -> alert hides cleanly for Game Over
            hunger.Tick(10f);
            hud.RefreshStarvingAlertVisuals(5f);
            Assert.IsTrue(hud.IsStarvingAlertVisible);

            health.TakeDamage(999f, null, HungerSystem.StarvationCause);
            hud.RefreshStarvingAlertVisuals(6f);
            Assert.IsFalse(hud.IsStarvingAlertVisible);
            Assert.IsFalse(hud.IsStarvingVignetteVisible);
        }

        [Test]
        public void SwordMeleeHitbox_ConnectsAtVisualBladeTipAndMissesBeyondTip()
        {
            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            CombatController combat = player.GetComponent<CombatController>();
            WeaponData sword = WeaponData.CreateSword();
            try
            {
                Vector2 origin = combat.HandPosition;
                float effectiveRange = combat.GetEffectiveMeleeRange(sword);
                Assert.GreaterOrEqual(effectiveRange, 1.9f, "Sword hitbox should reach all the way to the visual blade tip.");

                // Bot standing right at the visual tip of the sword blade
                Vector2 atTipPos = origin + Vector2.right * (effectiveRange + combat.TargetBodyRadius - 0.05f);
                Assert.IsTrue(combat.IsInMeleeCone(origin, Vector2.right, atTipPos, sword));

                // Bot standing clearly beyond the sword tip
                Vector2 beyondTipPos = origin + Vector2.right * (effectiveRange + combat.TargetBodyRadius + 0.35f);
                Assert.IsFalse(combat.IsInMeleeCone(origin, Vector2.right, beyondTipPos, sword));
            }
            finally
            {
                Object.DestroyImmediate(sword);
            }
        }
    }
}
