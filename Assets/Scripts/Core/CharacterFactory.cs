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
            GetOrAdd<HungerSystem>(go);
            GetOrAdd<InventorySystem>(go);
            GetOrAdd<PlayerInteractionController>(go);
            GetOrAdd<BoyCharacterAnimator>(go);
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
