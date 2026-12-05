using System.Collections.Generic;
using Sukiboys.Core;
using Sukiboys.Items;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sukiboys.World
{
    /// <summary>
    /// Converts tiles painted on Tilemap_Obstacles (using Chibi Forest Terrain Palette) into runtime
    /// ChibiForestObstacle instances with solid physics colliders, TreeOccluder raycast cover,
    /// DynamicTreeShadow, canopy fade, and Y-depth sorting — while preserving the Tilemap for Edit Mode painting.
    /// Also spawns Milestone 3 food loot and cover test dummies on clear ground.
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
        [SerializeField] private float treeShadowLength = 6.8f;

        [Header("Food Loot & Cover Dummies")]
        [SerializeField] private bool spawnFoodLoot = true;
        [SerializeField] private int cornucopiaFoodCount = 6;
        [SerializeField] private int forestFoodCount = 20;
        [SerializeField] private float minLootSpacing = 2.4f;
        [SerializeField] private bool spawnCoverTestDummies = true;
        [SerializeField] private int coverTestDummyCount = 6;
        [SerializeField] private int spawnSeed = 2026;

        private readonly List<ChibiForestObstacle> _obstacles = new List<ChibiForestObstacle>();
        private readonly List<Vector2> _lootPositions = new List<Vector2>();
        private Transform _viewer;
        private Transform _lootRoot;
        private bool _initialized;

        public Vector2 ArenaSize => new Vector2(mapWidth, mapHeight);
        public float BorderThickness => borderThickness;
        public float CloseRevealRadius => closeRevealRadius;
        public IReadOnlyList<ChibiForestObstacle> Obstacles => _obstacles;

        private void Awake()
        {
            InitializeMap();
        }

        public void ConfigureReferences(Tilemap obstacles, Tilemap water, float width = 60f, float height = 60f, float border = 2.5f)
        {
            obstacleTilemap = obstacles;
            waterTilemap = water;
            mapWidth = width;
            mapHeight = height;
            borderThickness = border;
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
            _lootPositions.Clear();

            EnsureWaterCollision();
            ConvertObstacleTiles();
            CollectManualObstacles();

            Physics2D.SyncTransforms();

            if (spawnFoodLoot)
            {
                SpawnFoodLoot();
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

                // Place bottom-center pivoted Chibi Forest props near the bottom-center of their tile cell.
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

            // Hide the authoring TilemapRenderer at runtime so tiles aren't drawn twice,
            // while keeping all painted tiles untouched for Edit Mode Tile Palette editing.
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

        private void SpawnFoodLoot()
        {
            IReadOnlyList<FoodData> foods = ItemCatalog.Foods;
            if (foods.Count == 0)
            {
                return;
            }

            GameObject lootRootGo = new GameObject("FoodLoot");
            lootRootGo.transform.SetParent(transform, false);
            _lootRoot = lootRootGo.transform;

            System.Random rng = new System.Random(spawnSeed + 303);

            for (int i = 0; i < cornucopiaFoodCount; i++)
            {
                FoodData food = foods[Mathf.Min(foods.Count - 1, 1 + (i % 2))];
                if (TryFindClearPosition(rng, true, out Vector2 pos))
                {
                    _lootPositions.Add(pos);
                    LootPickup.Spawn(food, 1, pos, null, 0f, _lootRoot);
                }
            }

            for (int i = 0; i < forestFoodCount; i++)
            {
                double roll = rng.NextDouble();
                int idx = roll < 0.6 ? 0 : roll < 0.9 ? 1 : 2;
                FoodData food = foods[Mathf.Min(foods.Count - 1, idx)];
                int count = idx == 0 ? 1 + rng.Next(3) : 1;
                if (TryFindClearPosition(rng, false, out Vector2 pos))
                {
                    _lootPositions.Add(pos);
                    LootPickup.Spawn(food, count, pos, null, 0f, _lootRoot);
                }
            }
        }

        private bool TryFindClearPosition(System.Random rng, bool inCornucopia, out Vector2 position)
        {
            float halfW = mapWidth * 0.5f - 3.0f;
            float halfH = mapHeight * 0.5f - 3.0f;
            int blockingMask = GameLayers.ObstacleMask | GameLayers.TreeOccluderMask;

            for (int attempt = 0; attempt < 50; attempt++)
            {
                Vector2 candidate;
                if (inCornucopia)
                {
                    float angle = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                    float radius = Mathf.Lerp(1.5f, cornucopiaRadius - 1.0f, (float)rng.NextDouble());
                    candidate = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                else
                {
                    candidate = new Vector2(
                        (float)(rng.NextDouble() * 2.0 - 1.0) * halfW,
                        (float)(rng.NextDouble() * 2.0 - 1.0) * halfH
                    );
                    if (candidate.magnitude < cornucopiaRadius + 1.8f)
                    {
                        continue;
                    }
                }

                if (Physics2D.OverlapCircle(candidate, 0.85f, blockingMask) != null)
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < _lootPositions.Count; i++)
                {
                    if (Vector2.Distance(candidate, _lootPositions[i]) < minLootSpacing)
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
            // Pick inner cover obstacles (closest to center) so cover invisibility is easy to test right away.
            List<ChibiForestObstacle> coverObstacles = new List<ChibiForestObstacle>();
            for (int i = 0; i < _obstacles.Count; i++)
            {
                if (_obstacles[i] != null && _obstacles[i].HasCover)
                {
                    Vector2 p = _obstacles[i].transform.position;
                    if (p.magnitude > cornucopiaRadius && p.magnitude < 16f)
                    {
                        coverObstacles.Add(_obstacles[i]);
                    }
                }
            }

            coverObstacles.Sort((a, b) => a.transform.position.sqrMagnitude.CompareTo(b.transform.position.sqrMagnitude));

            GameObject dummyRoot = new GameObject("CoverTestDummies");
            dummyRoot.transform.SetParent(transform, false);

            int placed = 0;
            for (int i = 0; i < coverObstacles.Count && placed < coverTestDummyCount; i++)
            {
                ChibiForestObstacle obs = coverObstacles[i];
                Vector2 obsPos = obs.transform.position;
                Vector2 away = obsPos.sqrMagnitude > 0.01f ? obsPos.normalized : Vector2.right;
                Vector2 dummyPos = obsPos + new Vector2(0f, 0.35f) + away * (obs.OccluderRadius + 1.1f);

                if (Physics2D.OverlapCircle(dummyPos, 0.45f, GameLayers.ObstacleMask) != null)
                {
                    continue;
                }

                GameObject dummyGo = new GameObject($"CoverDummy_{placed + 1}");
                dummyGo.layer = GameLayers.Combatant;
                dummyGo.transform.SetParent(dummyRoot.transform, false);
                dummyGo.transform.position = new Vector3(dummyPos.x, dummyPos.y, 0f);

                CircleCollider2D col = dummyGo.AddComponent<CircleCollider2D>();
                col.radius = CharacterFactory.BodyRadius;
                col.isTrigger = false;

                SampleCharacterVisual visual = dummyGo.AddComponent<SampleCharacterVisual>();
                visual.ConfigureColors(
                    new Color(0.88f, 0.25f, 0.25f, 1f),
                    new Color(1f, 0.85f, 0.35f, 1f)
                );

                YDepthSorter sorter = dummyGo.AddComponent<YDepthSorter>();
                sorter.Configure(visual.BodyRenderer, -0.32f, false);

                CoverVisibilityTarget visibilityTarget = dummyGo.AddComponent<CoverVisibilityTarget>();
                visibilityTarget.RefreshRenderers();
                placed++;
            }
        }
    }
}
