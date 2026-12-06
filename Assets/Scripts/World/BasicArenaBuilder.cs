using System.Collections.Generic;
using Sukiboys.Core;
using Sukiboys.Items;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Builds the forest ground, Cornucopia center marker, 4 solid perimeter border walls,
    /// procedural forest trees with dynamic cover shadows, and optional sample cover test dummies.
    /// </summary>
    public class BasicArenaBuilder : MonoBehaviour
    {
        [Header("Arena Dimensions")]
        [SerializeField] private float mapWidth = 60f;
        [SerializeField] private float mapHeight = 60f;
        [SerializeField] private float borderThickness = 2.5f;
        [SerializeField] private float cornucopiaRadius = 6f;
        [SerializeField] private int grassPatchCount = 75;
        [SerializeField] private int visualSeed = 2026;

        [Header("Forest Trees & Cover")]
        [SerializeField] private bool generateTrees = true;
        [SerializeField] private int treeCount = 42;
        [SerializeField] private float minTreeSpacing = 4.6f;
        [SerializeField] private float treeShadowLength = 7.0f;
        [SerializeField] private float closeRevealRadius = 3.5f;

        [Header("Milestone 2 Cover Test Dummies / Bots")]
        [SerializeField] private bool spawnCoverTestDummies = true;
        [SerializeField] private bool spawnAllBotSkins = true;
        [SerializeField] private int coverTestDummyCount = 10;

        [Header("Loot Spawning")]
        [SerializeField] private bool spawnLoot = true;
        [SerializeField] private int cornucopiaFoodCount = 6;
        [SerializeField] private int forestFoodCount = 16;
        [SerializeField] private float lootClearanceFromTrees = 0.9f;
        [SerializeField] private float minLootSpacing = 1.3f;

        [Header("Palette (Sample Geometric Colors)")]
        [SerializeField] private Color groundColor = new Color(0.24f, 0.44f, 0.22f, 1f);
        [SerializeField] private Color patchDarkColor = new Color(0.20f, 0.38f, 0.19f, 1f);
        [SerializeField] private Color patchLightColor = new Color(0.29f, 0.50f, 0.25f, 1f);
        [SerializeField] private Color cornucopiaColor = new Color(0.47f, 0.41f, 0.29f, 1f);
        [SerializeField] private Color borderColor = new Color(0.11f, 0.15f, 0.12f, 1f);

        private readonly List<TreeCover> _trees = new List<TreeCover>();
        private readonly List<Vector2> _lootPositions = new List<Vector2>();
        private readonly List<GameObject> _spawnedBots = new List<GameObject>();
        private Transform _lootRoot;
        private Transform _viewer;
        private bool _built;

        public Vector2 ArenaSize => new Vector2(mapWidth, mapHeight);
        public float BorderThickness => borderThickness;
        public float CloseRevealRadius => closeRevealRadius;
        public IReadOnlyList<TreeCover> Trees => _trees;
        public IReadOnlyList<GameObject> SpawnedBots => _spawnedBots;
        public float CornucopiaRadius => cornucopiaRadius;
        public Transform LootRoot => _lootRoot;

        private void Awake()
        {
            BuildArena();
        }

        public void SetViewer(Transform viewer)
        {
            _viewer = viewer;
            for (int i = 0; i < _trees.Count; i++)
            {
                if (_trees[i] != null)
                {
                    _trees[i].SetViewer(viewer);
                }
            }
        }

        public void BuildArena()
        {
            if (_built)
            {
                return;
            }

            ClearPreviousChildren();
            _trees.Clear();

            CreateGround();
            CreateGrassPatches();
            CreateCornucopiaMarker();
            CreateSolidBorders();

            if (generateTrees)
            {
                CreateForestTrees();
                if (spawnCoverTestDummies)
                {
                    CreateCoverTestDummies();
                }
            }

            if (spawnLoot)
            {
                CreateLoot();
            }

            Physics2D.SyncTransforms();
            _built = true;
        }

        private void ClearPreviousChildren()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (Application.isPlaying)
                {
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        private void CreateGround()
        {
            GameObject ground = new GameObject("ForestGround");
            ground.transform.SetParent(transform, false);
            ground.transform.localPosition = Vector3.zero;
            ground.transform.localScale = new Vector3(mapWidth, mapHeight, 1f);
            SampleSpriteFactory.ConfigureRenderer(ground, SampleShapeType.Square, groundColor, SortingOrders.Ground);
        }

        private void CreateGrassPatches()
        {
            GameObject patchRoot = new GameObject("GroundPatches");
            patchRoot.transform.SetParent(transform, false);

            System.Random rng = new System.Random(visualSeed);
            float halfW = mapWidth * 0.5f - 2f;
            float halfH = mapHeight * 0.5f - 2f;

            for (int i = 0; i < grassPatchCount; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * halfW;
                float y = (float)(rng.NextDouble() * 2.0 - 1.0) * halfH;
                float radius = 1.4f + (float)rng.NextDouble() * 3.0f;

                GameObject patch = new GameObject($"Patch_{i}");
                patch.transform.SetParent(patchRoot.transform, false);
                patch.transform.localPosition = new Vector3(x, y, 0f);
                patch.transform.localScale = new Vector3(radius, radius * (0.75f + (float)rng.NextDouble() * 0.45f), 1f);

                Color c = (i % 2 == 0) ? patchDarkColor : patchLightColor;
                SampleSpriteFactory.ConfigureRenderer(patch, SampleShapeType.Circle, c, SortingOrders.GroundDetail);
            }
        }

        private void CreateCornucopiaMarker()
        {
            GameObject clearing = new GameObject("CornucopiaClearing");
            clearing.transform.SetParent(transform, false);
            clearing.transform.localPosition = Vector3.zero;
            clearing.transform.localScale = new Vector3(cornucopiaRadius * 2f, cornucopiaRadius * 2f, 1f);
            SampleSpriteFactory.ConfigureRenderer(clearing, SampleShapeType.Circle, cornucopiaColor, SortingOrders.Cornucopia);

            GameObject ring = new GameObject("CornucopiaRing");
            ring.transform.SetParent(transform, false);
            ring.transform.localPosition = Vector3.zero;
            ring.transform.localScale = new Vector3(cornucopiaRadius * 2.1f, cornucopiaRadius * 2.1f, 1f);
            SampleSpriteFactory.ConfigureRenderer(
                ring,
                SampleShapeType.Ring,
                new Color(0.75f, 0.68f, 0.48f, 0.55f),
                SortingOrders.Cornucopia + 1
            );
        }

        private void CreateSolidBorders()
        {
            GameObject borderRoot = new GameObject("ArenaBorders");
            borderRoot.transform.SetParent(transform, false);

            float halfW = mapWidth * 0.5f;
            float halfH = mapHeight * 0.5f;
            float fullW = mapWidth + borderThickness * 2f;
            float fullH = mapHeight + borderThickness * 2f;

            CreateWall(borderRoot.transform, "Border_North", new Vector2(0f, halfH + borderThickness * 0.5f), new Vector2(fullW, borderThickness));
            CreateWall(borderRoot.transform, "Border_South", new Vector2(0f, -(halfH + borderThickness * 0.5f)), new Vector2(fullW, borderThickness));
            CreateWall(borderRoot.transform, "Border_East", new Vector2(halfW + borderThickness * 0.5f, 0f), new Vector2(borderThickness, fullH));
            CreateWall(borderRoot.transform, "Border_West", new Vector2(-(halfW + borderThickness * 0.5f), 0f), new Vector2(borderThickness, fullH));
        }

        private void CreateWall(Transform parent, string wallName, Vector2 position, Vector2 size)
        {
            GameObject wall = new GameObject(wallName);
            wall.layer = GameLayers.Obstacle;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = new Vector3(position.x, position.y, 0f);
            wall.transform.localScale = new Vector3(size.x, size.y, 1f);

            SampleSpriteFactory.ConfigureRenderer(wall, SampleShapeType.Square, borderColor, SortingOrders.Border);

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = Vector2.one;
            col.isTrigger = false;
        }

        private void CreateForestTrees()
        {
            GameObject treeRoot = new GameObject("ForestTrees");
            treeRoot.transform.SetParent(transform, false);

            System.Random rng = new System.Random(visualSeed + 101);
            List<Vector2> placedPositions = new List<Vector2>();

            float halfW = mapWidth * 0.5f - 3.2f;
            float halfH = mapHeight * 0.5f - 3.2f;
            float minCenterDist = cornucopiaRadius + 2.4f;

            // Place a ring of trees around the Cornucopia clearing so cover & shadows are immediately visible.
            Vector2[] innerRingAnchors =
            {
                new Vector2(6.8f, 5.2f),
                new Vector2(-6.5f, 5.6f),
                new Vector2(6.6f, -5.4f),
                new Vector2(-6.8f, -5.0f),
                new Vector2(0.4f, 8.8f),
                new Vector2(-0.6f, -8.8f)
            };

            for (int i = 0; i < innerRingAnchors.Length && placedPositions.Count < treeCount; i++)
            {
                Vector2 pos = innerRingAnchors[i];
                if (Mathf.Abs(pos.x) <= halfW && Mathf.Abs(pos.y) <= halfH)
                {
                    placedPositions.Add(pos);
                    SpawnTree(treeRoot.transform, placedPositions.Count - 1, pos, 0.95f + (float)rng.NextDouble() * 0.2f);
                }
            }

            int maxAttempts = treeCount * 20;
            int attempts = 0;
            while (placedPositions.Count < treeCount && attempts < maxAttempts)
            {
                attempts++;
                float x = (float)(rng.NextDouble() * 2.0 - 1.0) * halfW;
                float y = (float)(rng.NextDouble() * 2.0 - 1.0) * halfH;
                Vector2 candidate = new Vector2(x, y);

                if (candidate.magnitude < minCenterDist)
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < placedPositions.Count; i++)
                {
                    if (Vector2.Distance(candidate, placedPositions[i]) < minTreeSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (tooClose)
                {
                    continue;
                }

                placedPositions.Add(candidate);
                float scale = 0.85f + (float)rng.NextDouble() * 0.35f;
                SpawnTree(treeRoot.transform, placedPositions.Count - 1, candidate, scale);
            }
        }

        private void SpawnTree(Transform parent, int index, Vector2 position, float scale)
        {
            GameObject treeGo = new GameObject($"Tree_{index:00}");
            treeGo.transform.SetParent(parent, false);
            treeGo.transform.localPosition = new Vector3(position.x, position.y, 0f);

            TreeCover tree = treeGo.AddComponent<TreeCover>();
            tree.Configure(scale, treeShadowLength, closeRevealRadius);
            if (_viewer != null)
            {
                tree.SetViewer(_viewer);
            }

            _trees.Add(tree);
        }

        // ------------------------------------------------------------------ Loot

        private void CreateLoot()
        {
            GameObject lootRootGo = new GameObject("Loot");
            lootRootGo.transform.SetParent(transform, false);
            _lootRoot = lootRootGo.transform;
            LootPickup.SetDefaultParent(_lootRoot);
            _lootPositions.Clear();

            System.Random rng = new System.Random(visualSeed + 303);
            SpawnLootGroup(rng);
        }

        /// <summary>Spawns the item mix. Split out so later milestones can extend the pool.</summary>
        private void SpawnLootGroup(System.Random rng)
        {
            IReadOnlyList<FoodData> foods = ItemCatalog.Foods;
            if (foods.Count == 0)
            {
                return;
            }

            // Cornucopia: richer food (apples & meat).
            for (int i = 0; i < cornucopiaFoodCount; i++)
            {
                FoodData food = foods[Mathf.Min(foods.Count - 1, 1 + (i % 2))];
                if (TryFindLootPosition(rng, true, out Vector2 pos))
                {
                    SpawnLoot(food, 1, pos);
                }
            }

            // Cornucopia weapons: two of each common weapon (legendaries only come from chests).
            IReadOnlyList<WeaponData> weapons = ItemCatalog.Weapons;
            for (int i = 0; i < weapons.Count * 2; i++)
            {
                if (weapons[i % weapons.Count].legendary)
                {
                    continue;
                }
                if (TryFindLootPosition(rng, true, out Vector2 weaponPos))
                {
                    SpawnLoot(weapons[i % weapons.Count], 1, weaponPos);
                }
                if (weapons[i % weapons.Count].NeedsArrows && TryFindLootPosition(rng, true, out Vector2 arrowPos))
                {
                    SpawnLoot(ItemCatalog.Arrows, TilemapObstacleConverter.MaxArrowsPerNormalChest, arrowPos);
                }
            }

            // Forest: mostly berries, some apples, rare meat (30% chance a fruit spawn includes 1 poisoned fruit).
            for (int i = 0; i < forestFoodCount; i++)
            {
                double roll = rng.NextDouble();
                int index = roll < 0.6 ? 0 : roll < 0.9 ? 1 : 2;
                FoodData food = foods[Mathf.Min(foods.Count - 1, index)];
                int count = index == 0 ? 1 + rng.Next(3) : 1;
                FoodData poisoned = ItemCatalog.GetPoisonedVariant(food);
                if (poisoned != null && rng.NextDouble() < ItemCatalog.PoisonFruitChance)
                {
                    if (TryFindLootPosition(rng, false, out Vector2 poisonPos))
                    {
                        SpawnLoot(poisoned, 1, poisonPos);
                    }
                    count -= 1;
                }
                if (count > 0 && TryFindLootPosition(rng, false, out Vector2 pos))
                {
                    SpawnLoot(food, count, pos);
                }
            }
        }

        public LootPickup SpawnLoot(ItemData item, int count, Vector2 position)
        {
            _lootPositions.Add(position);
            return LootPickup.Spawn(item, count, position, null, 0f, _lootRoot);
        }

        private bool TryFindLootPosition(System.Random rng, bool inCornucopia, out Vector2 position)
        {
            float halfW = mapWidth * 0.5f - 2.5f;
            float halfH = mapHeight * 0.5f - 2.5f;

            for (int attempt = 0; attempt < 40; attempt++)
            {
                Vector2 candidate;
                if (inCornucopia)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float radius = Mathf.Lerp(1.2f, cornucopiaRadius - 1.0f, (float)rng.NextDouble());
                    candidate = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                else
                {
                    candidate = new Vector2(
                        (float)(rng.NextDouble() * 2.0 - 1.0) * halfW,
                        (float)(rng.NextDouble() * 2.0 - 1.0) * halfH);
                    if (candidate.magnitude < cornucopiaRadius + 1.5f)
                    {
                        continue;
                    }
                }

                if (IsLootPositionClear(candidate))
                {
                    position = candidate;
                    return true;
                }
            }

            position = Vector2.zero;
            return false;
        }

        private bool IsLootPositionClear(Vector2 candidate)
        {
            for (int i = 0; i < _trees.Count; i++)
            {
                if (_trees[i] != null &&
                    Vector2.Distance(candidate, _trees[i].transform.position) < _trees[i].OccluderRadius + lootClearanceFromTrees)
                {
                    return false;
                }
            }
            for (int i = 0; i < _lootPositions.Count; i++)
            {
                if (Vector2.Distance(candidate, _lootPositions[i]) < minLootSpacing)
                {
                    return false;
                }
            }
            return true;
        }

        private void CreateCoverTestDummies()
        {
            _spawnedBots.Clear();
            GameObject botRoot = new GameObject("Bots");
            botRoot.transform.SetParent(transform, false);

            int desired = spawnAllBotSkins ? CharacterSkinCatalog.BotCount : coverTestDummyCount;
            int totalRingSlots = desired + 1;
            float stepDeg = 360f / Mathf.Max(1, totalRingSlots);
            float ringRadius = MatchController.DefaultCornucopiaRingRadius;

            for (int i = 0; i < desired; i++)
            {
                float angleRad = (-90f + (i + 1) * stepDeg) * Mathf.Deg2Rad;
                Vector2 botPos = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * ringRadius;
                string skin = CharacterSkinCatalog.GetBotSkin(i);
                GameObject bot = CharacterFactory.CreateBot(skin, botPos, botRoot.transform, false, i, true);
                _spawnedBots.Add(bot);
            }
        }
    }
}
