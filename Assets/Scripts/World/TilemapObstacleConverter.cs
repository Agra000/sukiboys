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
        public const int DefaultCornucopiaChestCount = 4;
        public const int DefaultForestChestCount = 60;
        public const float DefaultMinChestSpacing = 18f;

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
        [SerializeField] private float cornucopiaRadius = 6f;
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

        private readonly List<ChibiForestObstacle> _obstacles = new List<ChibiForestObstacle>();
        private readonly List<Vector2> _chestPositions = new List<Vector2>();
        private readonly List<GameObject> _spawnedBots = new List<GameObject>();
        private Transform _viewer;
        private bool _initialized;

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

            System.Random rng = new System.Random(spawnSeed + 505);
            int chestIndex = 0;

            // Populate any pre-placed scene chests first so manually positioned landmark chests always hold items.
            LootChest[] existingChests = GetComponentsInChildren<LootChest>(false);
            for (int i = 0; i < existingChests.Length; i++)
            {
                LootChest chest = existingChests[i];
                chest.ConfigureVisuals(chestAnimatorController, chestClosedSprite, chestOpenSprite);
                _chestPositions.Add(chest.transform.position);
                if (chest.ContentCount == 0)
                {
                    bool rich = ((Vector2)chest.transform.position).magnitude <= cornucopiaRadius + 2f;
                    chest.SetContents(BuildChestContents(rng, foods, rich, chestIndex++));
                }
            }

            // If scene already has placed chests covering the quota, skip extra random spawning.
            int existingCornucopia = CountChestsInRadius(cornucopiaRadius + 2f);
            int existingForest = Mathf.Max(0, existingChests.Length - existingCornucopia);
            int remainingCornucopia = Mathf.Max(0, cornucopiaChestCount - existingCornucopia);
            int remainingForest = Mathf.Max(0, forestChestCount - existingForest);
            if (remainingCornucopia == 0 && remainingForest == 0)
            {
                return;
            }

            Transform chestRoot = transform.Find("LootChests");
            if (chestRoot == null)
            {
                GameObject rootGo = new GameObject("LootChests");
                rootGo.transform.SetParent(transform, false);
                chestRoot = rootGo.transform;
            }

            // Cornucopia chests (high value: Cooked Meat + Wild Apple)
            for (int i = 0; i < remainingCornucopia; i++)
            {
                if (TryFindClearChestPosition(rng, true, out Vector2 pos))
                {
                    _chestPositions.Add(pos);
                    LootChest.Spawn(
                        pos,
                        BuildChestContents(rng, foods, true, chestIndex++),
                        chestRoot,
                        chestAnimatorController,
                        chestClosedSprite,
                        chestOpenSprite
                    );
                }
            }

            // Forest chests scattered across biomes
            for (int i = 0; i < remainingForest; i++)
            {
                if (TryFindClearChestPosition(rng, false, out Vector2 pos))
                {
                    _chestPositions.Add(pos);
                    LootChest.Spawn(
                        pos,
                        BuildChestContents(rng, foods, false, chestIndex++),
                        chestRoot,
                        chestAnimatorController,
                        chestClosedSprite,
                        chestOpenSprite
                    );
                }
            }
        }

        private int CountChestsInRadius(float radius)
        {
            int count = 0;
            for (int i = 0; i < _chestPositions.Count; i++)
            {
                if (_chestPositions[i].magnitude <= radius)
                {
                    count++;
                }
            }
            return count;
        }

        private static List<ChestLootEntry> BuildChestContents(System.Random rng, IReadOnlyList<FoodData> foods, bool rich, int chestIndex)
        {
            List<ChestLootEntry> list = new List<ChestLootEntry>();

            // Weapons: every Cornucopia chest holds one, forest chests sometimes do (legendary ones are rare).
            // Lady Luck raises the forest weapon, legendary and meat odds.
            if (rich || rng.NextDouble() < PlayerProgression.ForestWeaponChance)
            {
                WeaponData weapon = ItemCatalog.PickChestWeapon(rng, chestIndex, PlayerProgression.LegendaryChestChance);
                if (weapon != null)
                {
                    list.Add(new ChestLootEntry(weapon, 1));
                    if (weapon.NeedsArrows)
                    {
                        list.Add(new ChestLootEntry(ItemCatalog.Arrows, 8 + rng.Next(5)));
                    }
                }
            }

            // Spare arrows for bows found elsewhere.
            if (rng.NextDouble() < 0.25)
            {
                list.Add(new ChestLootEntry(ItemCatalog.Arrows, 5 + rng.Next(4)));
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
            return list;
        }

        private bool TryFindClearChestPosition(System.Random rng, bool inCornucopia, out Vector2 position)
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
                    float radius = Mathf.Lerp(2.2f, cornucopiaRadius - 0.8f, (float)rng.NextDouble());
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
                float requiredSpacing = inCornucopia ? 2.6f : minChestSpacing;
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
