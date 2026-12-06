using System;
using System.Collections.Generic;
using Sukiboys.Progression;
using Sukiboys.Core;
using Sukiboys.Items;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sukiboys.World
{
    /// <summary>
    /// Converts tiles painted on Tilemap_Obstacles into runtime ChibiForestObstacle instances
    /// (solid colliders, TreeOccluder raycast cover, DynamicTreeShadow, canopy fade, Y-depth sorting)
    /// while preserving the Tilemap for Edit Mode Tile Palette painting.
    /// Packs surrounding world loot into interactive LootChests (2D Chests & Coins) and spawns cover dummies.
    /// </summary>
    public class TilemapObstacleConverter : MonoBehaviour
    {
        public const float DefaultMapWidth = 192f;
        public const float DefaultMapHeight = 192f;
        public const int DefaultCornucopiaChestCount = 10;
        public const int DefaultForestChestCount = 90;
        public const float DefaultMinChestSpacing = 14f;
        public const int MaxArrowsPerNormalChest = 8;

        [Header("Tilemap References")]
        [SerializeField] private Tilemap obstacleTilemap;
        [SerializeField] private Tilemap waterTilemap;
        [SerializeField] private Tilemap groundTilemap;
        [SerializeField] private Tilemap cliffTilemap;
        [SerializeField] private Tilemap pathTilemap;
        [SerializeField] private Tilemap farmTilemap;
        [SerializeField] private Tilemap waterVisualTilemap;
        [SerializeField] private Tilemap bridgeTilemap;

        [Header("Arena Bounds & Cover")]
        [SerializeField] private float mapWidth = DefaultMapWidth;
        [SerializeField] private float mapHeight = DefaultMapHeight;
        [SerializeField] private float borderThickness = 2.5f;
        [SerializeField] private float cornucopiaRadius = 9.0f;
        [SerializeField] private float closeRevealRadius = 3.5f;
        [SerializeField] private float treeShadowLength = 7.4f;

        [Header("Loot Chests & Cover Dummies")]
        [SerializeField] private bool spawnLootInChests = true;
        [SerializeField] private int cornucopiaChestCount = DefaultCornucopiaChestCount;
        [SerializeField] private int forestChestCount = DefaultForestChestCount;
        [SerializeField] private float minChestSpacing = DefaultMinChestSpacing;
        [SerializeField] private bool spawnCoverTestDummies = true;
        [SerializeField] private bool spawnAllBotSkins = true;
        [SerializeField] private int coverTestDummyCount = 10;
        [SerializeField] private int spawnSeed = 2026;

        [Header("Chest Visuals (Optional Scene Overrides)")]
        [SerializeField] private RuntimeAnimatorController chestAnimatorController;
        [SerializeField] private Sprite chestClosedSprite;
        [SerializeField] private Sprite chestOpenSprite;

        [Header("Trap Chests & Randomization")]
        [SerializeField, Range(0f, 1f)] private float trapChestChance = 0.35f;
        [SerializeField] private bool allowCornucopiaTraps = false;
        [SerializeField] private bool randomizeChestsPerMatch = true;
        [SerializeField] private bool randomizeTrapsPerMatch = true;

        private readonly List<ChibiForestObstacle> _obstacles = new List<ChibiForestObstacle>();
        private readonly List<Vector2> _chestPositions = new List<Vector2>();
        private readonly List<GameObject> _spawnedBots = new List<GameObject>();
        private Transform _viewer;
        private bool _initialized;
        private bool _customQuotasConfigured;

        public Vector2 ArenaSize => new Vector2(mapWidth, mapHeight);
        public float BorderThickness => borderThickness;
        public float CloseRevealRadius => closeRevealRadius;
        public float CornucopiaRadius => cornucopiaRadius;
        public float MinChestSpacing => minChestSpacing;
        public IReadOnlyList<ChibiForestObstacle> Obstacles => _obstacles;
        public IReadOnlyList<Vector2> ChestPositions => _chestPositions;
        public IReadOnlyList<GameObject> SpawnedBots => _spawnedBots;
        public Tilemap WaterTilemap => waterTilemap != null ? waterTilemap : (waterTilemap = FindChildTilemap("Tilemap_Water"));
        public Tilemap GroundTilemap => groundTilemap != null ? groundTilemap : (groundTilemap = FindChildTilemap("Tilemap_Ground"));
        public Tilemap CliffTilemap => cliffTilemap != null ? cliffTilemap : (cliffTilemap = FindChildTilemap("Tilemap_Cliff"));
        public Tilemap PathTilemap => pathTilemap != null ? pathTilemap : (pathTilemap = FindChildTilemap("Tilemap_Path"));
        public Tilemap FarmTilemap => farmTilemap != null ? farmTilemap : (farmTilemap = FindChildTilemap("Tilemap_FarmLand"));
        public Tilemap WaterVisualTilemap => waterVisualTilemap != null ? waterVisualTilemap : (waterVisualTilemap = FindChildTilemap("Tilemap_WaterVisual"));
        public Tilemap BridgeTilemap => bridgeTilemap != null ? bridgeTilemap : (bridgeTilemap = FindChildTilemap("Tilemap_Bridge"));

        private Tilemap FindChildTilemap(string childName)
        {
            Transform child = transform.Find(childName);
            return child != null ? child.GetComponent<Tilemap>() : null;
        }

        private void Awake()
        {
            InitializeMap();
        }

        public void ConfigureReferences(
            Tilemap obstacles,
            Tilemap water,
            float width = DefaultMapWidth,
            float height = DefaultMapHeight,
            float border = 2.5f,
            RuntimeAnimatorController chestController = null,
            Sprite closedChest = null,
            Sprite openChest = null,
            Tilemap ground = null,
            Tilemap cliff = null,
            Tilemap path = null,
            Tilemap farm = null,
            Tilemap waterVisual = null,
            Tilemap bridge = null)
        {
            obstacleTilemap = obstacles;
            waterTilemap = water;
            if (ground != null) groundTilemap = ground;
            if (cliff != null) cliffTilemap = cliff;
            if (path != null) pathTilemap = path;
            if (farm != null) farmTilemap = farm;
            if (waterVisual != null) waterVisualTilemap = waterVisual;
            if (bridge != null) bridgeTilemap = bridge;
            mapWidth = width;
            mapHeight = height;
            borderThickness = border;
            if (chestController != null) chestAnimatorController = chestController;
            if (closedChest != null) chestClosedSprite = closedChest;
            if (openChest != null) chestOpenSprite = openChest;
        }

        public void ConfigureChestQuotas(int cornucopiaCount, int forestCount, float spacing)
        {
            cornucopiaChestCount = Mathf.Max(0, cornucopiaCount);
            forestChestCount = Mathf.Max(0, forestCount);
            minChestSpacing = Mathf.Max(2f, spacing);
            _customQuotasConfigured = true;
        }

        public void ConfigureTrapSettings(float chance, bool allowCornucopia = false, bool ejectLoot = false, bool randomize = true)
        {
            trapChestChance = Mathf.Clamp01(chance);
            allowCornucopiaTraps = allowCornucopia;
            randomizeTrapsPerMatch = randomize;
        }

        public void ConfigureChestRandomization(bool randomizePerMatch, int deterministicSeed = 2026)
        {
            randomizeChestsPerMatch = randomizePerMatch;
            randomizeTrapsPerMatch = randomizePerMatch;
            spawnSeed = deterministicSeed;
        }

        public void SetViewer(Transform viewer)
        {
            _viewer = viewer;
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (_obstacles[i] != null)
                {
                    _obstacles[i].SetViewer(viewer);
                }
            }
        }

        public void InitializeMap()
        {
            if (_initialized)
            {
                return;
            }

            _obstacles.Clear();
            _chestPositions.Clear();

            EnsureWaterCollision();
            ConvertObstacleTiles();
            CollectManualObstacles();

            Physics2D.SyncTransforms();

            if (spawnLootInChests)
            {
                PopulateOrSpawnChests();
            }

            if (spawnCoverTestDummies)
            {
                SpawnCoverDummies();
            }

            _initialized = true;
        }

        private void EnsureWaterCollision()
        {
            if (waterTilemap == null)
            {
                return;
            }

            GameObject waterGo = waterTilemap.gameObject;
            waterGo.layer = GameLayers.Obstacle;

            Rigidbody2D rb = waterGo.GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = waterGo.AddComponent<Rigidbody2D>();
            }
            rb.bodyType = RigidbodyType2D.Static;
            rb.gravityScale = 0f;

            TilemapCollider2D tileCol = waterGo.GetComponent<TilemapCollider2D>();
            if (tileCol == null)
            {
                tileCol = waterGo.AddComponent<TilemapCollider2D>();
            }
            tileCol.compositeOperation = Collider2D.CompositeOperation.Merge;

            CompositeCollider2D comp = waterGo.GetComponent<CompositeCollider2D>();
            if (comp == null)
            {
                comp = waterGo.AddComponent<CompositeCollider2D>();
            }
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            comp.isTrigger = false;
        }

        private void ConvertObstacleTiles()
        {
            if (obstacleTilemap == null)
            {
                return;
            }

            Transform existingRoot = transform.Find("ConvertedObstacles");
            if (existingRoot != null)
            {
                if (Application.isPlaying) Destroy(existingRoot.gameObject);
                else DestroyImmediate(existingRoot.gameObject);
            }

            GameObject convertedRoot = new GameObject("ConvertedObstacles");
            convertedRoot.transform.SetParent(transform, false);

            BoundsInt bounds = obstacleTilemap.cellBounds;
            int index = 0;

            foreach (Vector3Int cell in bounds.allPositionsWithin)
            {
                TileBase tile = obstacleTilemap.GetTile(cell);
                if (tile == null)
                {
                    continue;
                }

                Sprite sprite = obstacleTilemap.GetSprite(cell);
                if (sprite == null)
                {
                    continue;
                }

                Vector3 cellOrigin = obstacleTilemap.CellToWorld(cell);
                Vector3 cellSize = obstacleTilemap.layoutGrid != null ? obstacleTilemap.layoutGrid.cellSize : Vector3.one;
                Vector3 worldPos = new Vector3(
                    cellOrigin.x + cellSize.x * 0.5f,
                    cellOrigin.y + cellSize.y * 0.08f,
                    0f
                );

                string assetName = !string.IsNullOrEmpty(tile.name) ? tile.name : sprite.name;
                ObstacleKind kind = ChibiForestObstacle.ClassifyFromName(assetName);

                GameObject obstacleGo = new GameObject($"{assetName}_{index:00}");
                obstacleGo.transform.SetParent(convertedRoot.transform, false);
                obstacleGo.transform.position = worldPos;

                ChibiForestObstacle obstacle = obstacleGo.AddComponent<ChibiForestObstacle>();
                obstacle.Configure(sprite, kind, closeRevealRadius, treeShadowLength);
                if (_viewer != null)
                {
                    obstacle.SetViewer(_viewer);
                }

                _obstacles.Add(obstacle);
                index++;
            }

            if (Application.isPlaying)
            {
                TilemapRenderer tr = obstacleTilemap.GetComponent<TilemapRenderer>();
                if (tr != null)
                {
                    tr.enabled = false;
                }
            }
        }

        private void CollectManualObstacles()
        {
            ChibiForestObstacle[] found = GetComponentsInChildren<ChibiForestObstacle>(false);
            for (int i = 0; i < found.Length; i++)
            {
                if (!_obstacles.Contains(found[i]))
                {
                    found[i].EnsureStructure();
                    if (_viewer != null)
                    {
                        found[i].SetViewer(_viewer);
                    }
                    _obstacles.Add(found[i]);
                }
            }
        }

        private void PopulateOrSpawnChests()
        {
            IReadOnlyList<FoodData> foods = ItemCatalog.Foods;
            if (foods.Count == 0)
            {
                return;
            }

            // Auto-upgrade legacy scenes serialized with older smaller chest quotas (4 / 60 / spacing 18).
            if (!_customQuotasConfigured)
            {
                if (cornucopiaChestCount > 0 && cornucopiaChestCount < DefaultCornucopiaChestCount)
                {
                    cornucopiaChestCount = DefaultCornucopiaChestCount;
                    cornucopiaRadius = Mathf.Max(cornucopiaRadius, 9.0f);
                }
                if (forestChestCount > 0 && forestChestCount < DefaultForestChestCount)
                {
                    forestChestCount = DefaultForestChestCount;
                }
                minChestSpacing = Mathf.Min(minChestSpacing, DefaultMinChestSpacing);
            }

            bool useFreshMatchSeed = (randomizeChestsPerMatch || randomizeTrapsPerMatch) && Application.isPlaying;
            int lootSeed = useFreshMatchSeed ? Guid.NewGuid().GetHashCode() : (spawnSeed + 505);
            int trapSeed = useFreshMatchSeed ? (lootSeed ^ 0x5A3C9E17) : (spawnSeed + 909);

            System.Random rng = new System.Random(lootSeed);
            System.Random trapRng = new System.Random(trapSeed);
            int weaponCycleOffset = rng.Next(0, 1000);
            int chestIndex = 0;

            Transform chestRoot = transform.Find("LootChests");
            if (chestRoot == null)
            {
                GameObject rootGo = new GameObject("LootChests");
                rootGo.transform.SetParent(transform, false);
                chestRoot = rootGo.transform;
            }

            // Collect pre-placed chests into a reusable pool so their positions & loot are freshly randomized
            // every match while guaranteeing the exact target count (cornucopiaChestCount + forestChestCount).
            LootChest[] existingChests = GetComponentsInChildren<LootChest>(false);
            Queue<LootChest> reusablePool = new Queue<LootChest>(existingChests);
            _chestPositions.Clear();

            List<LootChest> trapEligibleChests = new List<LootChest>();

            // 1. Place EXACTLY cornucopiaChestCount chests inside the central Cornucopia clearing.
            for (int i = 0; i < cornucopiaChestCount; i++)
            {
                Vector2 pos = FindGuaranteedChestPosition(rng, true);
                _chestPositions.Add(pos);
                LootChest chest = AcquireOrSpawnChest(reusablePool, chestRoot, pos);
                chest.SetContents(BuildChestContents(rng, foods, true, weaponCycleOffset + chestIndex++));
                chest.ConfigureTrap(false);
                if (allowCornucopiaTraps)
                {
                    trapEligibleChests.Add(chest);
                }
            }

            // 2. Place EXACTLY forestChestCount chests randomly scattered across the outer arena.
            for (int i = 0; i < forestChestCount; i++)
            {
                Vector2 pos = FindGuaranteedChestPosition(rng, false);
                _chestPositions.Add(pos);
                LootChest chest = AcquireOrSpawnChest(reusablePool, chestRoot, pos);
                chest.SetContents(BuildChestContents(rng, foods, false, weaponCycleOffset + chestIndex++));
                chest.ConfigureTrap(false);
                trapEligibleChests.Add(chest);
            }

            // Remove any leftover scene chests beyond the exact target quota so total count is always identical.
            while (reusablePool.Count > 0)
            {
                LootChest extra = reusablePool.Dequeue();
                if (extra != null)
                {
                    if (Application.isPlaying) Destroy(extra.gameObject);
                    else DestroyImmediate(extra.gameObject);
                }
            }

            // 3. Assign an exact, consistent number of trap chests at shuffled random locations each match.
            AssignShuffledTrapChests(trapEligibleChests, trapRng);
        }

        private LootChest AcquireOrSpawnChest(Queue<LootChest> pool, Transform chestRoot, Vector2 pos)
        {
            while (pool.Count > 0)
            {
                LootChest recycled = pool.Dequeue();
                if (recycled == null)
                {
                    continue;
                }
                recycled.transform.position = new Vector3(pos.x, pos.y, 0f);
                recycled.ConfigureVisuals(chestAnimatorController, chestClosedSprite, chestOpenSprite);
                return recycled;
            }

            return LootChest.Spawn(
                pos,
                null,
                chestRoot,
                chestAnimatorController,
                chestClosedSprite,
                chestOpenSprite
            );
        }

        private void AssignShuffledTrapChests(List<LootChest> eligible, System.Random trapRng)
        {
            if (eligible == null || eligible.Count == 0 || trapChestChance <= 0f)
            {
                return;
            }

            // Fisher-Yates shuffle so trap chest locations are unpredictable while their count stays consistent.
            for (int i = eligible.Count - 1; i > 0; i--)
            {
                int j = trapRng.Next(i + 1);
                LootChest tmp = eligible[i];
                eligible[i] = eligible[j];
                eligible[j] = tmp;
            }

            int trapCount = Mathf.Clamp(Mathf.RoundToInt(eligible.Count * trapChestChance), 0, eligible.Count);
            for (int i = 0; i < trapCount; i++)
            {
                eligible[i].ConfigureTrap(
                    true,
                    false,
                    ChestTrapFog.DefaultMaxRadius,
                    ChestTrapFog.DefaultDuration,
                    ChestTrapFog.DefaultDamagePerSecond,
                    ChestTrapFog.DefaultHungerDrainPerSecond
                );
            }
        }

        public static List<ChestLootEntry> BuildChestContents(System.Random rng, IReadOnlyList<FoodData> foods, bool rich, int chestIndex)
        {
            List<ChestLootEntry> list = new List<ChestLootEntry>();
            bool addedArrows = false;

            // Weapons: every Cornucopia chest holds one, forest chests often do (45% base + Lady Luck bonus).
            // At Lady Luck Lv 0 normal chests drop 0% legendaries; Lady Luck Lv 1-5 unlocks a 2%-10% chance of 1 random legendary.
            double forestWeaponChance = Math.Min(0.85, PlayerProgression.ForestWeaponChance + 0.15);
            if (rich || rng.NextDouble() < forestWeaponChance)
            {
                WeaponData weapon = ItemCatalog.PickChestWeapon(rng, chestIndex, PlayerProgression.LegendaryChestChance);
                if (weapon != null)
                {
                    list.Add(new ChestLootEntry(weapon, 1));
                    if (weapon.NeedsArrows)
                    {
                        int arrowQty = Mathf.Min(MaxArrowsPerNormalChest, 4 + rng.Next(5)); // 4-8 arrows (max 8)
                        list.Add(new ChestLootEntry(ItemCatalog.Arrows, arrowQty));
                        addedArrows = true;
                    }
                }
            }

            // Spare arrows for bows found elsewhere (only when the chest does not already hold arrows; max 8 total).
            if (!addedArrows && rng.NextDouble() < 0.25)
            {
                int spareQty = Mathf.Min(MaxArrowsPerNormalChest, 4 + rng.Next(5)); // 4-8 arrows (max 8)
                list.Add(new ChestLootEntry(ItemCatalog.Arrows, spareQty));
            }

            if (rich)
            {
                // Cornucopia / landmark chest: 2-3 higher-tier food items
                FoodData meat = foods[Mathf.Min(foods.Count - 1, 2)];
                FoodData apple = foods[Mathf.Min(foods.Count - 1, 1)];
                FoodData berry = foods[0];

                list.Add(new ChestLootEntry(meat, 1));
                list.Add(new ChestLootEntry(apple, 1 + rng.Next(2)));
                if (rng.NextDouble() < 0.65)
                {
                    list.Add(new ChestLootEntry(berry, 2));
                }
            }
            else
            {
                // Standard forest chest: 2 items (mix of berries, apples, occasional meat)
                int itemSlots = 2 + (rng.NextDouble() < 0.35 ? 1 : 0);
                for (int i = 0; i < itemSlots; i++)
                {
                    double roll = rng.NextDouble();
                    int idx = roll < PlayerProgression.ForestBerryCutoff ? 0 : (roll < PlayerProgression.ForestAppleCutoff ? 1 : 2);
                    FoodData food = foods[Mathf.Min(foods.Count - 1, idx)];
                    int qty = idx == 0 ? 1 + rng.Next(3) : 1;
                    list.Add(new ChestLootEntry(food, qty));
                }
            }

            // 30% chance a chest containing fruit (Berry/Apple) includes at most 1 poisoned fruit (never a full stack).
            InjectAtMostOnePoisonedFruit(list, rng);
            return list;
        }

        /// <summary>
        /// With 30% probability, replaces exactly 1 unit of Berry or Apple in the chest contents
        /// with its identical-looking poisoned variant (splitting the healthy stack if Count > 1).
        /// </summary>
        public static void InjectAtMostOnePoisonedFruit(List<ChestLootEntry> list, System.Random rng)
        {
            if (list == null || list.Count == 0 || rng == null)
            {
                return;
            }
            if (rng.NextDouble() >= ItemCatalog.PoisonFruitChance)
            {
                return;
            }

            List<int> fruitIndices = null;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Item is FoodData f && ItemCatalog.GetPoisonedVariant(f) != null && list[i].Count > 0)
                {
                    if (fruitIndices == null) fruitIndices = new List<int>();
                    fruitIndices.Add(i);
                }
            }
            if (fruitIndices == null || fruitIndices.Count == 0)
            {
                return;
            }

            int chosenIdx = fruitIndices[rng.Next(fruitIndices.Count)];
            ChestLootEntry entry = list[chosenIdx];
            FoodData poisoned = ItemCatalog.GetPoisonedVariant((FoodData)entry.Item);
            if (poisoned == null)
            {
                return;
            }

            if (entry.Count > 1)
            {
                entry.Count -= 1;
                list[chosenIdx] = entry;
                list.Add(new ChestLootEntry(poisoned, 1));
            }
            else
            {
                list[chosenIdx] = new ChestLootEntry(poisoned, 1);
            }
        }

        private Vector2 FindGuaranteedChestPosition(System.Random rng, bool inCornucopia)
        {
            float baseSpacing = inCornucopia ? 2.4f : minChestSpacing;
            float[] spacingScales = { 1.0f, 0.78f, 0.58f, 0.38f, 0.20f };
            for (int s = 0; s < spacingScales.Length; s++)
            {
                float spacing = Mathf.Max(1.8f, baseSpacing * spacingScales[s]);
                if (TryFindClearChestPosition(rng, inCornucopia, spacing, out Vector2 pos))
                {
                    return pos;
                }
            }

            // Final fallback: pick any random point inside the region even if slightly close to another chest.
            float fallbackAng = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float fallbackRad = inCornucopia ? 3.5f : Mathf.Min(mapWidth, mapHeight) * 0.32f;
            return new Vector2(Mathf.Cos(fallbackAng), Mathf.Sin(fallbackAng)) * fallbackRad;
        }

        private bool TryFindClearChestPosition(System.Random rng, bool inCornucopia, float requiredSpacing, out Vector2 position)
        {
            float halfW = mapWidth * 0.5f - 5.0f;
            float halfH = mapHeight * 0.5f - 5.0f;
            int blockingMask = GameLayers.ObstacleMask | GameLayers.TreeOccluderMask;
            float minOuterFromCenter = Mathf.Max(cornucopiaRadius + 6f, minChestSpacing * 0.9f);

            for (int attempt = 0; attempt < 90; attempt++)
            {
                Vector2 candidate;
                if (inCornucopia)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float radius = Mathf.Lerp(1.6f, Mathf.Max(5.8f, cornucopiaRadius - 2.2f), (float)rng.NextDouble());
                    candidate = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                else
                {
                    candidate = new Vector2(
                        (float)(rng.NextDouble() * 2.0 - 1.0) * halfW,
                        (float)(rng.NextDouble() * 2.0 - 1.0) * halfH
                    );
                    if (candidate.magnitude < minOuterFromCenter)
                    {
                        continue;
                    }
                }

                if (Physics2D.OverlapCircle(candidate, 1.15f, blockingMask) != null)
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < _chestPositions.Count; i++)
                {
                    if (Vector2.Distance(candidate, _chestPositions[i]) < requiredSpacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    position = candidate;
                    return true;
                }
            }

            position = Vector2.zero;
            return false;
        }

        private void SpawnCoverDummies()
        {
            _spawnedBots.Clear();
            int targetCount = spawnAllBotSkins ? CharacterSkinCatalog.BotCount : coverTestDummyCount;
            if (targetCount <= 0)
            {
                return;
            }

            GameObject botRoot = new GameObject("Bots");
            botRoot.transform.SetParent(transform, false);

            // Spawn all 10 unique bots around the Cornucopia ring; MatchController aligns Player + Bots on start.
            int totalRingSlots = targetCount + 1; // +1 for Player at south (-90 deg)
            float stepDeg = 360f / totalRingSlots;
            float ringRadius = MatchController.DefaultCornucopiaRingRadius;

            for (int i = 0; i < targetCount; i++)
            {
                float angleRad = (-90f + (i + 1) * stepDeg) * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * ringRadius;
                string skin = CharacterSkinCatalog.GetBotSkin(i);
                GameObject bot = CharacterFactory.CreateBot(skin, pos, botRoot.transform, true, i, true);
                _spawnedBots.Add(bot);
            }
        }
    }
}
