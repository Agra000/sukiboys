using Sukiboys.Combat;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.Player;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Builds sample characters (Player, Bots, test dummies) from geometric visuals plus gameplay components.
    /// </summary>
    public static class CharacterFactory
    {
        public const float BodyRadius = 0.42f;

        public static readonly Color PlayerBodyColor = new Color(0.20f, 0.56f, 0.95f, 1f);
        public static readonly Color PlayerIndicatorColor = new Color(0.96f, 0.98f, 1f, 1f);

        public static GameObject CreateCharacterBase(string name, Vector2 position, Color bodyColor, Color indicatorColor)
        {
            GameObject go = new GameObject(name);
            go.layer = GameLayers.Combatant;
            go.transform.position = new Vector3(position.x, position.y, 0f);

            EnsurePhysics(go);
            GetOrAdd<TopDownMover>(go);

            SampleCharacterVisual visual = GetOrAdd<SampleCharacterVisual>(go);
            visual.ConfigureColors(bodyColor, indicatorColor);
            return go;
        }

        public static GameObject CreatePlayer(Vector2 position)
        {
            GameObject go = CreateCharacterBase("Player", position, PlayerBodyColor, PlayerIndicatorColor);
            EnsurePlayerComponents(go);
            return go;
        }

        /// <summary>Adds everything the Player needs (safe to call on an existing scene Player).</summary>
        public static void EnsurePlayerComponents(GameObject go)
        {
            go.layer = GameLayers.Combatant;
            EnsurePhysics(go);
            GetOrAdd<TopDownMover>(go);
            GetOrAdd<PlayerMovementController>(go);
            SampleCharacterVisual visual = GetOrAdd<SampleCharacterVisual>(go);
            visual.EnsureVisuals();

            GetOrAdd<HealthSystem>(go);
            GetOrAdd<PoisonEffect>(go);
            GetOrAdd<HungerSystem>(go);
            GetOrAdd<InventorySystem>(go);
            GetOrAdd<PlayerInteractionController>(go);
            BoyCharacterAnimator boyAnim = GetOrAdd<BoyCharacterAnimator>(go);
            if (!boyAnim.HasController)
            {
                boyAnim.ConfigureSkin(CharacterSkinCatalog.PlayerSkinName);
            }
            GetOrAdd<ObstacleRaycastSensor>(go);
            GetOrAdd<CombatController>(go);
        }

        public static readonly Color DummyBodyColor = new Color(0.88f, 0.25f, 0.25f, 1f);
        public static readonly Color DummyIndicatorColor = new Color(1f, 0.85f, 0.35f, 1f);

        /// <summary>
        /// Stationary red practice target with health, a floating health bar and tree-cover visibility.
        /// Respawns a few seconds after being knocked out.
        /// </summary>
        public static GameObject CreateTrainingDummy(string name, Vector2 position, Transform parent = null, bool ySort = true)
        {
            GameObject go = new GameObject(name);
            go.layer = GameLayers.Combatant;
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = BodyRadius;
            col.isTrigger = false;

            SampleCharacterVisual visual = go.AddComponent<SampleCharacterVisual>();
            visual.ConfigureColors(DummyBodyColor, DummyIndicatorColor);

            if (ySort)
            {
                YDepthSorter sorter = go.AddComponent<YDepthSorter>();
                sorter.Configure(visual.BodyRenderer, -0.32f, false);
            }

            HealthSystem health = go.AddComponent<HealthSystem>();
            health.Configure(100f);
            health.SetFlashColor(Color.white); // red body: flash white so hits read clearly

            go.AddComponent<TrainingDummy>().Initialize();
            WorldHealthBar.Attach(go, 0.75f);

            CoverVisibilityTarget visibility = go.AddComponent<CoverVisibilityTarget>();
            visibility.RefreshRenderers();
            return go;
        }

        /// <summary>
        /// Autonomous animated Hunger Games bot using one of the 10 non-Boy character skins from CharacterSkinCatalog,
        /// equipped with InventorySystem, HungerSystem, CombatController (Sword & Bow), BotBrain AI,
        /// 4-directional animations, floating health bar, and tree-cover LOS hiding.
        /// </summary>
        public static GameObject CreateBot(
            string skinName,
            Vector2 position,
            Transform parent = null,
            bool ySort = true,
            int seedOffset = 0,
            bool useSmartAI = true)
        {
            string resolvedSkin = string.IsNullOrEmpty(skinName) || skinName == CharacterSkinCatalog.PlayerSkinName
                ? CharacterSkinCatalog.GetBotSkin(seedOffset)
                : skinName;

            GameObject go = new GameObject($"Bot_{resolvedSkin}");
            go.layer = GameLayers.Combatant;
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            go.transform.position = new Vector3(position.x, position.y, 0f);

            EnsurePhysics(go);

            TopDownMover mover = GetOrAdd<TopDownMover>(go);
            if (useSmartAI)
            {
                // Slightly below Player (5.5f) so duels and chases feel responsive and fair.
                float botSpeed = 4.35f + (seedOffset % 3) * 0.2f;
                mover.Configure(botSpeed, 1.35f);
            }
            else
            {
                float patrolSpeed = 2.15f + (seedOffset % 3) * 0.2f;
                mover.Configure(patrolSpeed, 1.35f);
            }

            SampleCharacterVisual visual = GetOrAdd<SampleCharacterVisual>(go);
            visual.ConfigureColors(DummyBodyColor, DummyIndicatorColor);

            HealthSystem health = GetOrAdd<HealthSystem>(go);
            health.Configure(100f);
            GetOrAdd<PoisonEffect>(go);

            BoyCharacterAnimator animator = GetOrAdd<BoyCharacterAnimator>(go);
            animator.SetFaceAimWhenIdle(false);
            animator.ConfigureSkin(resolvedSkin, 1.15f);

            if (!ySort)
            {
                YDepthSorter existingSorter = go.GetComponent<YDepthSorter>();
                if (existingSorter != null)
                {
                    Object.DestroyImmediate(existingSorter);
                }
            }
            else if (go.GetComponent<YDepthSorter>() == null)
            {
                YDepthSorter sorter = go.AddComponent<YDepthSorter>();
                sorter.Configure(visual.BodyRenderer, -0.32f, false);
            }

            if (useSmartAI)
            {
                HungerSystem hunger = GetOrAdd<HungerSystem>(go);
                hunger.Configure(100f, 0.38f, 1.5f, 4.0f, true);

                InventorySystem inv = GetOrAdd<InventorySystem>(go);
                inv.AutoPickup = true;

                GetOrAdd<CombatController>(go);

                BotBrain brain = GetOrAdd<BotBrain>(go);
                Vector2 defaultScatter = position.sqrMagnitude > 0.01f ? position.normalized : Vector2.right;
                brain.Configure(defaultScatter, 91f, 3.5f, seedOffset);
            }
            else
            {
                go.AddComponent<TrainingDummy>().Initialize();

                BotPatrolController patrol = go.AddComponent<BotPatrolController>();
                float orbitRadius = 1.45f + (seedOffset % 4) * 0.22f;
                float startAngle = (seedOffset * 73f) % 360f;
                bool clockwise = (seedOffset % 2) == 0;
                patrol.Configure(position, orbitRadius, startAngle, clockwise);
            }

            WorldHealthBar.Attach(go, 0.92f, resolvedSkin);

            CoverVisibilityTarget visibility = go.AddComponent<CoverVisibilityTarget>();
            visibility.RefreshRenderers();
            return go;
        }

        public static void EnsurePhysics(GameObject go)
        {
            Rigidbody2D rb = GetOrAdd<Rigidbody2D>(go);
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = GetOrAdd<CircleCollider2D>(go);
            col.radius = BodyRadius;
            col.isTrigger = false;
        }

        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T existing = go.GetComponent<T>();
            return existing != null ? existing : go.AddComponent<T>();
        }
    }
}
