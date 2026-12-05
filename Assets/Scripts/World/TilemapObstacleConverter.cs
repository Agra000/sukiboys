using System.Collections.Generic;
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
        [Header("Tilemap References")]
        [SerializeField] private Tilemap obstacleTilemap;
        [SerializeField] private Tilemap waterTilemap;

        [Header("Arena Bounds & Cover")]
        [SerializeField] private float mapWidth = 60f;
        [SerializeField] private float mapHeight = 60f;
        [SerializeField] private float borderThickness = 2.5f;
        [SerializeField] private float cornucopiaRadius = 6f;
        [SerializeField] private float closeRevealRadius = 3.5f;
        [SerializeField] private float treeShadowLength = 7.4f;

        [Header("Loot Chests & Cover Dummies")]
        [SerializeField] private bool spawnLootInChests = true;
        [SerializeField] private int cornucopiaChestCount = 4;
        [SerializeField] private int forestChestCount = 12;
        [SerializeField] private float minChestSpacing = 4.2f;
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
        private Transform _viewer;
        private bool _initialized;

        public Vector2 ArenaSize => new Vector2(mapWidth, mapHeight);
        public float BorderThickness => borderThickness;
        public float CloseRevealRadius => closeRevealRadius;
        public IReadOnlyList<ChibiForestObstacle> Obstacles => _obstacles;

        private void Awake()
        {
            InitializeMap();
        }

        public void ConfigureReferences(
            Tilemap obstacles,
            Tilemap water,
            float width = 60f,
            float height = 60f,
            float border = 2.5f,
            RuntimeAnimatorController chestController = null,
            Sprite closedChest = null,
            Sprite openChest = null)
        {
            obstacleTilemap = obstacles;
            waterTilemap = water;
            mapWidth = width;
            mapHeight = height;
            borderThickness = border;
            if (chestController != null) chestAnimatorController = chestController;
            if (closedChest != null) chestClosedSprite = closedChest;
            if (openChest != null) chestOpenSprite = openChest;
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
            int remainingCornucopia = Mathf.Max(0, cornucopiaChestCount - CountChestsInRadius(cornucopiaRadius + 2f));
            int remainingForest = Mathf.Max(0, forestChestCount - Mathf.Max(0, existingChests.Length - cornucopiaChestCount));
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

            // Weapons: every Cornucopia chest holds one (alternating Sword / Arrow), forest chests sometimes do.
            IReadOnlyList<WeaponData> weapons = ItemCatalog.Weapons;
            if (weapons.Count > 0 && (rich || rng.NextDouble() < 0.3))
            {
                list.Add(new ChestLootEntry(weapons[chestIndex % weapons.Count], 1));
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
                    int idx = roll < 0.55 ? 0 : (roll < 0.85 ? 1 : 2);
                    FoodData food = foods[Mathf.Min(foods.Count - 1, idx)];
                    int qty = idx == 0 ? 1 + rng.Next(3) : 1;
                    list.Add(new ChestLootEntry(food, qty));
                }
            }
            return list;
        }

        private bool TryFindClearChestPosition(System.Random rng, bool inCornucopia, out Vector2 position)
        {
            float halfW = mapWidth * 0.5f - 4.0f;
            float halfH = mapHeight * 0.5f - 4.0f;
            int blockingMask = GameLayers.ObstacleMask | GameLayers.TreeOccluderMask;

            for (int attempt = 0; attempt < 60; attempt++)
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
                    if (candidate.magnitude < cornucopiaRadius + 2.5f)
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
                    if (Vector2.Distance(candidate, _chestPositions[i]) < (inCornucopia ? 2.6f : minChestSpacing))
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
            int targetCount = spawnAllBotSkins ? CharacterSkinCatalog.BotCount : coverTestDummyCount;
            if (targetCount <= 0)
            {
                return;
            }

            List<ChibiForestObstacle> coverObstacles = new List<ChibiForestObstacle>();
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (_obstacles[i] != null && _obstacles[i].HasCover && _obstacles[i].Kind != ObstacleKind.Building)
                {
                    Vector2 p = _obstacles[i].transform.position;
                    if (p.magnitude > cornucopiaRadius && p.magnitude < 25f)
                    {
                        coverObstacles.Add(_obstacles[i]);
                    }
                }
            }

            coverObstacles.Sort((a, b) => a.transform.position.sqrMagnitude.CompareTo(b.transform.position.sqrMagnitude));

            GameObject botRoot = new GameObject("Bots");
            botRoot.transform.SetParent(transform, false);

            List<Vector2> placedPositions = new List<Vector2>(targetCount);
            const float minBotSpacing = 3.2f;
            float[] angleOffsets = { 0f, 35f, -35f, 75f, -75f };

            for (int i = 0; i < coverObstacles.Count && placedPositions.Count < targetCount; i++)
            {
                ChibiForestObstacle obs = coverObstacles[i];
                Vector2 obsPos = obs.transform.position;
                Vector2 away = obsPos.sqrMagnitude > 0.01f ? obsPos.normalized : Vector2.right;
                float standDist = obs.OccluderRadius + 1.25f;

                for (int a = 0; a < angleOffsets.Length; a++)
                {
                    float rad = angleOffsets[a] * Mathf.Deg2Rad;
                    float cos = Mathf.Cos(rad);
                    float sin = Mathf.Sin(rad);
                    Vector2 dir = new Vector2(away.x * cos - away.y * sin, away.x * sin + away.y * cos);
                    Vector2 candidate = obsPos + new Vector2(0f, 0.55f) + dir * standDist;

                    if (!IsValidBotSpawn(candidate, placedPositions, minBotSpacing))
                    {
                        continue;
                    }

                    int botIndex = placedPositions.Count;
                    string skin = CharacterSkinCatalog.GetBotSkin(botIndex);
                    CharacterFactory.CreateBot(skin, candidate, botRoot.transform, true, botIndex);
                    placedPositions.Add(candidate);
                    break;
                }
            }

            // Guarantee all 10 bot skins spawn even if fewer than 10 cover trees had clear spots.
            if (placedPositions.Count < targetCount)
            {
                System.Random rng = new System.Random(spawnSeed + 7919);
                for (int attempt = 0; attempt < 200 && placedPositions.Count < targetCount; attempt++)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float radius = Mathf.Lerp(cornucopiaRadius + 2f, Mathf.Min(mapWidth, mapHeight) * 0.42f, (float)rng.NextDouble());
                    Vector2 candidate = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;

                    if (!IsValidBotSpawn(candidate, placedPositions, minBotSpacing))
                    {
                        continue;
                    }

                    int botIndex = placedPositions.Count;
                    string skin = CharacterSkinCatalog.GetBotSkin(botIndex);
                    CharacterFactory.CreateBot(skin, candidate, botRoot.transform, true, botIndex);
                    placedPositions.Add(candidate);
                }
            }
        }

        private bool IsValidBotSpawn(Vector2 candidate, List<Vector2> existing, float minSpacing)
        {
            float halfW = mapWidth * 0.5f - borderThickness - 1.2f;
            float halfH = mapHeight * 0.5f - borderThickness - 1.2f;
            if (Mathf.Abs(candidate.x) > halfW || Mathf.Abs(candidate.y) > halfH)
            {
                return false;
            }

            if (Physics2D.OverlapCircle(candidate, 0.55f, GameLayers.ObstacleMask) != null)
            {
                return false;
            }

            float minSq = minSpacing * minSpacing;
            for (int i = 0; i < existing.Count; i++)
            {
                if ((candidate - existing[i]).sqrMagnitude < minSq)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
