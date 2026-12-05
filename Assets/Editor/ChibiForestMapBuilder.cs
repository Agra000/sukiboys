using System;
using System.Collections.Generic;
using System.IO;
using Sukiboys.CameraSystem;
using Sukiboys.Core;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Sukiboys.Editor
{
    public static class ChibiForestMapBuilder
    {
        private const string ScenePath = ProjectPaths.SampleScenePath;
        private const string PackRoot = ProjectPaths.ChibiForestMapRoot + "/Rubys2DWorlds/Chibi Style/Forest Free";
        private const string TilesRoot = PackRoot + "/Tiles";

        private const int MapWidth = 60;
        private const int MapHeight = 60;
        private const float BorderThickness = 2.5f;
        private const int MapSeed = 2026;

        [MenuItem("Sukiboys/1. Import Chibi Forest Pack")]
        public static void ImportChibiForestPack()
        {
            string groundTilePath = TilesRoot + "/Terrain/Ground 01.asset";
            if (AssetDatabase.LoadAssetAtPath<TileBase>(groundTilePath) != null)
            {
                Debug.Log("[Sukiboys] Chibi Forest Environment Pack is already imported.");
                return;
            }

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string cacheRoot = Path.Combine(appData, "Unity", "Asset Store-5.x", "Rubys Studio");
            if (!Directory.Exists(cacheRoot))
            {
                Debug.LogError("[Sukiboys] Could not find Asset Store cache folder: " + cacheRoot +
                    ". Please import 'Rubys2DWorlds - Chibi Forest Environment Pack (Free)' via Window > Package Manager > My Assets.");
                return;
            }

            string[] packages = Directory.GetFiles(cacheRoot, "*Chibi Forest*.unitypackage", SearchOption.AllDirectories);
            if (packages.Length == 0)
            {
                Debug.LogError("[Sukiboys] Chibi Forest .unitypackage not found in " + cacheRoot +
                    ". Please download & import it from Package Manager > My Assets.");
                return;
            }

            Debug.Log("[Sukiboys] Importing Chibi Forest pack from: " + packages[0]);
            AssetDatabase.ImportPackage(packages[0], false);
        }

        [MenuItem("Sukiboys/3. Build Chibi Forest Tilemap Scene")]
        public static void BuildChibiForestScene()
        {
            PaintRichHungerGamesMap();
        }

        [MenuItem("Sukiboys/4. Paint Rich Hunger Games Forest Map")]
        public static void PaintRichHungerGamesMap()
        {
            TileBase groundTile = LoadTile("Terrain/Ground 01.asset");
            if (groundTile == null)
            {
                Debug.LogError("[Sukiboys] Chibi Forest tiles not found at " + TilesRoot +
                    ". Run 'Sukiboys > 1. Import Chibi Forest Pack' first and wait for import to finish.");
                return;
            }

            if (BoyAssetSetupEditor.LoadBoyController() == null)
            {
                BoyAssetSetupEditor.SetupBoySpritesAndAnimator();
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            RemoveRootIfExists(scene, "Arena");
            RemoveRootIfExists(scene, "ForestMapGrid");

            // Root Grid (1x1 cell = 128 PPU Chibi Forest standard)
            GameObject gridGo = new GameObject("ForestMapGrid");
            SceneManager.MoveGameObjectToScene(gridGo, scene);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            // Layered Tilemaps ordered cleanly for Rule Tiles + Ledge/Ramp blending
            Tilemap groundMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Ground", SortingOrders.Ground, 0);
            Tilemap ledgeMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Ledge", SortingOrders.Ground + 6, 0);
            Tilemap roadMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Road", SortingOrders.GroundDetail, 0);
            Tilemap rampMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Ramps", SortingOrders.GroundDetail + 2, 0);
            Tilemap waterMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Water", SortingOrders.GroundDetail + 5, GameLayers.Obstacle);
            Tilemap decorMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Decor", SortingOrders.Cornucopia + 10, 0);
            Tilemap obstacleMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Obstacles", 0, 0);

            // Load Terrain & Area Rule Tiles
            TileBase roadTile = LoadTile("Area/Road.asset");
            TileBase waterTile = LoadTile("Area/Water.asset");
            TileBase ledgeTile = LoadTile("Area/Ledge.asset");
            TileBase rampSouthConn = LoadTile("Entrance/Ramp South Connected.asset");
            TileBase rampWest = LoadTile("Entrance/Ramp West.asset");

            // Load Specific Props for Biome Painting
            TileBase treeA = LoadTile("Props/Tree A.asset");
            TileBase treeB = LoadTile("Props/Tree B.asset");
            TileBase larch = LoadTile("Area Props/Larch.asset");
            TileBase silverBirch = LoadTile("Area Props/Silver Birch.asset");
            TileBase youngPine = LoadTile("Free Props/Young Pine.asset");
            TileBase youngBirch = LoadTile("Free Props/Young Birch.asset");
            TileBase rockA = LoadTile("Props/Rock A.asset");
            TileBase rockB = LoadTile("Props/Rock B.asset");
            TileBase stump = LoadTile("Props/Stump.asset");
            TileBase fallenLog = LoadTile("Free Props/Fallen Log.asset");
            TileBase elderShrub = LoadTile("Free Props/Elder Shrub.asset");
            TileBase hazelShrub = LoadTile("Free Props/Hazel Shrub.asset");
            TileBase pondProp = LoadTile("Props/Pond.asset");

            TileBase curledFern = LoadTile("Free Props/Curled Fern.asset");
            TileBase swordFern = LoadTile("Free Props/Sword Fern.asset");
            TileBase oakLeaves = LoadTile("Free Props/Oak Leaves.asset");
            TileBase birchLeaves = LoadTile("Free Props/Birch Leaves.asset");
            TileBase redLeaves = LoadTile("Free Props/Red Leaves.asset");
            TileBase mushroomA = LoadTile("Props/Mushroom A.asset");
            TileBase mushroomB = LoadTile("Props/Mushroom B.asset");

            TileBase[] allTrees = NonNull(treeA, treeB, larch, silverBirch);
            TileBase[] allRocks = NonNull(rockA, rockB);
            TileBase[] allShrubs = NonNull(elderShrub, hazelShrub);
            TileBase[] allFerns = NonNull(curledFern, swordFern);
            TileBase[] allMushrooms = NonNull(mushroomA, mushroomB);
            TileBase[] allLeaves = NonNull(oakLeaves, birchLeaves, redLeaves);

            int halfW = MapWidth / 2;
            int halfH = MapHeight / 2;
            System.Random rng = new System.Random(MapSeed);

            // 1. Base Forest Ground across entire arena (+3 margin under borders)
            for (int x = -halfW - 3; x < halfW + 3; x++)
            {
                for (int y = -halfH - 3; y < halfH + 3; y++)
                {
                    groundMap.SetTile(new Vector3Int(x, y, 0), groundTile);
                }
            }

            // Track painted regions so props, trails, water, and ramps compose harmoniously
            HashSet<Vector2Int> roadCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> waterCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> ledgeCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> rampCells = new HashSet<Vector2Int>();
            List<Vector2Int> placedObstacles = new List<Vector2Int>();

            // 2. NORTHEAST BIOME: Silver Birch Elevated Plateau (Ledge + South Connected Ramp + West Grass Ramp)
            if (ledgeTile != null)
            {
                for (int x = 10; x <= 22; x++)
                {
                    for (int y = 9; y <= 20; y++)
                    {
                        // Chamfer outer corners slightly for an organic plateau silhouette
                        bool cornerCut = (x == 10 && y == 20) || (x == 22 && y == 20) || (x == 22 && y == 9);
                        if (cornerCut)
                        {
                            continue;
                        }
                        ledgeMap.SetTile(new Vector3Int(x, y, 0), ledgeTile);
                        ledgeCells.Add(new Vector2Int(x, y));
                    }
                }

                // South Connected Ramp leading road onto the plateau (cells x=15..16, y=9 facing south)
                if (rampSouthConn != null)
                {
                    for (int rx = 15; rx <= 16; rx++)
                    {
                        rampMap.SetTile(new Vector3Int(rx, 9, 0), rampSouthConn);
                        rampCells.Add(new Vector2Int(rx, 9));
                    }
                }

                // West Grass Ramp for flanking onto/off the plateau (cells x=10, y=14..15 facing west)
                if (rampWest != null)
                {
                    for (int ry = 14; ry <= 15; ry++)
                    {
                        rampMap.SetTile(new Vector3Int(10, ry, 0), rampWest);
                        rampCells.Add(new Vector2Int(10, ry));
                    }
                }

                BuildLedgeCliffColliders(gridGo.transform, ledgeCells, rampCells);
            }

            // 3. ROADS: Central Cornucopia Plaza + 4 Winding Trails + Outer Flanking Loop + Plateau Camp
            if (roadTile != null)
            {
                // Central sculpted Cornucopia clearing (radius ~5.6)
                PaintDisk(roadMap, roadTile, roadCells, new Vector2(0f, 0f), 5.6f);

                // North, South, East, West main winding trails (3 cells wide for clean Rule Tile edges)
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(0f, 5f), new Vector2(-1f, 22f), 1.45f, 1.8f, 0.22f);
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(0f, -5f), new Vector2(1f, -22f), 1.45f, -1.6f, 0.24f);
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(5f, 0f), new Vector2(22f, -1f), 1.45f, 1.5f, 0.23f);
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(-5f, 0f), new Vector2(-22f, 1f), 1.45f, -1.5f, 0.22f);

                // Road spur climbing up the NE Plateau through South Connected Ramp (x=15..16, y=9)
                PaintRect(roadMap, roadTile, roadCells, 15, 0, 16, 15);
                PaintDisk(roadMap, roadTile, roadCells, new Vector2(16f, 15f), 2.8f); // Plateau overlook plaza

                // SW Logger's Glade camp clearing & connecting trail
                PaintDisk(roadMap, roadTile, roadCells, new Vector2(-14f, -13f), 3.4f);
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(-14f, -10f), new Vector2(-14f, 0f), 1.25f, 1.0f, 0.3f);
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(-11f, -13f), new Vector2(0f, -13f), 1.25f, -0.8f, 0.3f);

                // NW Lakeside trail curving south/east of Twin Pine Lake
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(-1f, 18f), new Vector2(-9f, 9f), 1.25f, 1.2f, 0.25f);

                // SE Ambush trail curving around Crescent Lake
                PaintWindingPath(roadMap, roadTile, roadCells, new Vector2(2f, -18f), new Vector2(11f, -7f), 1.25f, -1.1f, 0.25f);
            }

            // 4. WATER LAKES (with solid CompositeCollider2D on Obstacle layer)
            if (waterTile != null)
            {
                // NW Biome: Twin Pine Lake (organic two-lobed forest lake)
                PaintEllipse(waterMap, waterTile, waterCells, new Vector2(-16.5f, 14.5f), 4.8f, 3.6f);
                PaintEllipse(waterMap, waterTile, waterCells, new Vector2(-12.5f, 17.5f), 3.4f, 2.8f);

                // SE Biome: Crescent Larch Lake (two-lobed lake tucked in deep larch woods)
                PaintEllipse(waterMap, waterTile, waterCells, new Vector2(16.5f, -15.5f), 5.0f, 3.5f);
                PaintEllipse(waterMap, waterTile, waterCells, new Vector2(19.5f, -11.5f), 3.2f, 2.8f);

                SetupWaterColliders(waterMap.gameObject);
            }

            // 5. HANDCRAFTED LANDMARK PROPS & BIOME TREES on Tilemap_Obstacles
            // 5a. Cornucopia Tactical Cover Ring (trees & mossy rocks framing the clearing)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(7, 5), treeA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-8, 6), treeB, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(7, -6), larch, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-8, -6), treeA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(5, 8), rockA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-6, -8), rockB, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-6, 8), silverBirch, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(6, -9), treeB, roadCells, waterCells, rampCells);

            // 5b. NE Silver Birch Plateau Grove
            Vector2Int[] birchSpots =
            {
                new Vector2Int(12, 18), new Vector2Int(19, 18), new Vector2Int(20, 12),
                new Vector2Int(12, 11), new Vector2Int(18, 11), new Vector2Int(14, 18)
            };
            for (int i = 0; i < birchSpots.Length; i++)
            {
                TileBase tile = i % 3 == 0 ? youngBirch : silverBirch;
                PlaceObstacle(obstacleMap, placedObstacles, birchSpots[i], tile != null ? tile : treeA, roadCells, waterCells, rampCells);
            }
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(20, 15), rockA, roadCells, waterCells, rampCells);

            // 5c. SW Logger's Glade (Stumps + Fallen Logs + Oak Trees)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-17, -14), stump, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-12, -16), fallenLog, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-16, -10), fallenLog, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-11, -10), stump, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-19, -11), treeA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-18, -18), treeB, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-10, -19), treeA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-21, -15), rockB, roadCells, waterCells, rampCells);

            // 5d. NW Twin Pine Lake Shoreline Rocks, Logs & Pines
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-11, 13), rockA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-22, 15), rockB, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-17, 10), fallenLog, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-19, 19), larch, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-22, 11), treeB, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-8, 19), youngPine, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-21, 6), pondProp, roadCells, waterCells, rampCells);

            // 5e. SE Deep Larch Ambush Woods around Crescent Lake
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(11, -14), larch, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(14, -20), larch, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(22, -17), larch, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(14, -10), rockA, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(21, -7), elderShrub, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(9, -18), hazelShrub, roadCells, waterCells, rampCells);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(18, -21), youngPine, roadCells, waterCells, rampCells);

            // 5f. Organic Biome-Aware Forest Scatter filling the rest of the 60x60 woods
            int targetProps = 86;
            int attempts = 0;
            while (placedObstacles.Count < targetProps && attempts < targetProps * 30)
            {
                attempts++;
                int x = rng.Next(-halfW + 3, halfW - 3);
                int y = rng.Next(-halfH + 3, halfH - 3);
                Vector2Int c = new Vector2Int(x, y);

                if (c.magnitude < 7.2f || roadCells.Contains(c) || IsNearAny(c, waterCells, 2) || IsNearAny(c, rampCells, 2))
                {
                    continue;
                }

                // Avoid crowding the exact ledge rim
                if (IsLedgeEdge(c, ledgeCells))
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < placedObstacles.Count; i++)
                {
                    if (Vector2Int.Distance(c, placedObstacles[i]) < 4.0f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose)
                {
                    continue;
                }

                TileBase chosen = PickBiomeObstacle(c, rng, treeA, treeB, larch, silverBirch, youngPine, youngBirch, allRocks, allShrubs, stump, fallenLog, allTrees);
                if (chosen != null)
                {
                    obstacleMap.SetTile(new Vector3Int(x, y, 0), chosen);
                    placedObstacles.Add(c);
                }
            }

            // 5g. Lush 2-Row Forest Perimeter Frame around all 4 arena edges
            if (allTrees.Length > 0)
            {
                for (int x = -halfW; x < halfW; x += 2)
                {
                    PaintBorderTree(obstacleMap, x, halfH - 1, allTrees, rng);
                    PaintBorderTree(obstacleMap, x + 1, halfH - 2, NonNull(youngPine, youngBirch, larch, treeB), rng);
                    PaintBorderTree(obstacleMap, x, -halfH, allTrees, rng);
                    PaintBorderTree(obstacleMap, x + 1, -halfH + 1, NonNull(youngPine, youngBirch, treeA, larch), rng);
                }
                for (int y = -halfH + 2; y < halfH - 2; y += 2)
                {
                    PaintBorderTree(obstacleMap, -halfW, y, allTrees, rng);
                    PaintBorderTree(obstacleMap, -halfW + 1, y + 1, NonNull(youngPine, youngBirch, treeA, treeB), rng);
                    PaintBorderTree(obstacleMap, halfW - 1, y, allTrees, rng);
                    PaintBorderTree(obstacleMap, halfW - 2, y + 1, NonNull(youngPine, youngBirch, larch, silverBirch), rng);
                }
            }

            // 6. BIOME-THEMED WALKABLE DECORATIONS (Ferns near lakes, Birch Leaves on plateau, Red/Oak Leaves & Mushrooms in SW)
            for (int i = 0; i < 190; i++)
            {
                int x = rng.Next(-halfW + 2, halfW - 2);
                int y = rng.Next(-halfH + 2, halfH - 2);
                Vector2Int c = new Vector2Int(x, y);
                if (roadCells.Contains(c) || waterCells.Contains(c) || rampCells.Contains(c) || obstacleMap.HasTile(new Vector3Int(x, y, 0)))
                {
                    continue;
                }

                TileBase decor = null;
                if (IsNearAny(c, waterCells, 3) && allFerns.Length > 0)
                {
                    decor = rng.NextDouble() < 0.75 ? allFerns[rng.Next(allFerns.Length)] : Pick(allMushrooms, rng);
                }
                else if (ledgeCells.Contains(c) || (c.x > 6 && c.y > 6))
                {
                    decor = rng.NextDouble() < 0.65 ? birchLeaves : Pick(allFerns, rng);
                }
                else if (c.x < -5 && c.y < -5)
                {
                    double r = rng.NextDouble();
                    decor = r < 0.45 ? redLeaves : (r < 0.75 ? oakLeaves : Pick(allMushrooms, rng));
                }
                else if (c.x > 5 && c.y < -5)
                {
                    decor = rng.NextDouble() < 0.6 ? Pick(allFerns, rng) : Pick(allMushrooms, rng);
                }
                else
                {
                    decor = rng.NextDouble() < 0.5 ? Pick(allLeaves, rng) : Pick(allFerns, rng);
                }

                if (decor != null)
                {
                    decorMap.SetTile(new Vector3Int(x, y, 0), decor);
                }
            }

            // Force Rule Tiles to refresh neighbor connections immediately
            groundMap.RefreshAllTiles();
            ledgeMap.RefreshAllTiles();
            roadMap.RefreshAllTiles();
            rampMap.RefreshAllTiles();
            waterMap.RefreshAllTiles();

            // 7. Solid 4-Wall Arena Border Colliders
            BuildPerimeterBorders(gridGo.transform, MapWidth, MapHeight, BorderThickness);

            // 8. TilemapObstacleConverter (converts Tilemap_Obstacles -> ChibiForestObstacle + Food Loot + Cover Dummies at Play)
            TilemapObstacleConverter converter = gridGo.AddComponent<TilemapObstacleConverter>();
            converter.ConfigureReferences(obstacleMap, waterMap, MapWidth, MapHeight, BorderThickness);

            // 9. Configure Player (Boy Animator + YDepthSorter + ObstacleRaycastSensor + Vitals/Inventory)
            GameObject playerGo = FindOrCreateRoot(scene, "Player");
            playerGo.transform.position = Vector3.zero;
            CharacterFactory.EnsurePlayerComponents(playerGo);

            BoyCharacterAnimator boyAnim = playerGo.GetComponent<BoyCharacterAnimator>();
            RuntimeAnimatorController boyController = BoyAssetSetupEditor.LoadBoyController();
            Sprite idleSprite = BoyAssetSetupEditor.LoadDefaultIdleSprite();
            if (boyAnim != null && boyController != null)
            {
                boyAnim.Configure(boyController, idleSprite, 1.15f);
            }

            // 10. CoverVisibilitySystem
            GameObject coverGo = FindOrCreateRoot(scene, "CoverVisibilitySystem");
            CoverVisibilitySystem coverSystem = CharacterFactory.GetOrAdd<CoverVisibilitySystem>(coverGo);
            coverSystem.SetViewer(playerGo.transform);
            coverSystem.Configure(converter.CloseRevealRadius);

            // 11. Main Camera
            Camera mainCam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 7.5f;
            mainCam.backgroundColor = new Color(0.08f, 0.13f, 0.09f, 1f);
            mainCam.transform.position = new Vector3(0f, 0f, -10f);

            CameraFollow2D follow = CharacterFactory.GetOrAdd<CameraFollow2D>(mainCam.gameObject);
            follow.SetTarget(playerGo.transform);
            follow.ConfigureBounds(converter.ArenaSize, converter.BorderThickness);

            EditorUtility.SetDirty(gridGo);
            EditorUtility.SetDirty(playerGo);
            EditorUtility.SetDirty(coverGo);
            EditorUtility.SetDirty(follow);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[Sukiboys] Painted handcrafted 60x60 Hunger Games Chibi Forest Map (4 biomes: Twin Pine Lake, Silver Birch Plateau w/ Ledge & Ramps, Logger's Red Glade, Larch Ambush Hollow) in " + ScenePath);
        }

        private static TileBase PickBiomeObstacle(
            Vector2Int cell,
            System.Random rng,
            TileBase treeA,
            TileBase treeB,
            TileBase larch,
            TileBase silverBirch,
            TileBase youngPine,
            TileBase youngBirch,
            TileBase[] allRocks,
            TileBase[] allShrubs,
            TileBase stump,
            TileBase fallenLog,
            TileBase[] fallbackTrees)
        {
            double roll = rng.NextDouble();

            // Northeast: Silver Birch & mossy rocks
            if (cell.x >= 0 && cell.y >= 0)
            {
                if (roll < 0.55) return silverBirch != null ? silverBirch : Pick(fallbackTrees, rng);
                if (roll < 0.72) return youngBirch != null ? youngBirch : treeA;
                if (roll < 0.88) return Pick(allRocks, rng);
                return Pick(allShrubs, rng);
            }

            // Northwest: Mixed pines & oaks near Twin Pine Lake
            if (cell.x < 0 && cell.y >= 0)
            {
                if (roll < 0.35) return treeA;
                if (roll < 0.65) return treeB;
                if (roll < 0.80) return youngPine != null ? youngPine : larch;
                if (roll < 0.92) return Pick(allRocks, rng);
                return fallenLog;
            }

            // Southwest: Logger's glade (oaks, stumps, fallen logs)
            if (cell.x < 0 && cell.y < 0)
            {
                if (roll < 0.48) return rng.NextDouble() < 0.5 ? treeA : treeB;
                if (roll < 0.68) return stump;
                if (roll < 0.84) return fallenLog;
                if (roll < 0.94) return Pick(allRocks, rng);
                return Pick(allShrubs, rng);
            }

            // Southeast: Dense Larch ambush woods & shrubs
            if (roll < 0.55) return larch != null ? larch : treeB;
            if (roll < 0.72) return youngPine != null ? youngPine : treeA;
            if (roll < 0.88) return Pick(allShrubs, rng);
            return Pick(allRocks, rng);
        }

        private static void PlaceObstacle(
            Tilemap obstacleMap,
            List<Vector2Int> placed,
            Vector2Int cell,
            TileBase tile,
            HashSet<Vector2Int> roadCells,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> rampCells)
        {
            if (tile == null || roadCells.Contains(cell) || waterCells.Contains(cell) || rampCells.Contains(cell))
            {
                return;
            }
            obstacleMap.SetTile(new Vector3Int(cell.x, cell.y, 0), tile);
            placed.Add(cell);
        }

        private static void PaintBorderTree(Tilemap obstacleMap, int x, int y, TileBase[] candidates, System.Random rng)
        {
            if (candidates.Length == 0)
            {
                return;
            }
            Vector3Int pos = new Vector3Int(x, y, 0);
            if (!obstacleMap.HasTile(pos))
            {
                obstacleMap.SetTile(pos, candidates[rng.Next(candidates.Length)]);
            }
        }

        private static void BuildLedgeCliffColliders(Transform parent, HashSet<Vector2Int> ledgeCells, HashSet<Vector2Int> rampCells)
        {
            GameObject cliffRoot = new GameObject("LedgeCliffColliders");
            cliffRoot.transform.SetParent(parent, false);

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (Vector2Int cell in ledgeCells)
            {
                if (rampCells.Contains(cell))
                {
                    continue;
                }

                for (int i = 0; i < dirs.Length; i++)
                {
                    Vector2Int neighbor = cell + dirs[i];
                    if (ledgeCells.Contains(neighbor))
                    {
                        continue;
                    }

                    // Place a thin solid cliff collider along each exposed non-ramp plateau edge
                    GameObject edge = new GameObject($"Cliff_{cell.x}_{cell.y}_{i}");
                    edge.layer = GameLayers.Obstacle;
                    edge.transform.SetParent(cliffRoot.transform, false);

                    Vector2 center = new Vector2(cell.x + 0.5f, cell.y + 0.5f) + (Vector2)dirs[i] * 0.46f;
                    edge.transform.localPosition = new Vector3(center.x, center.y, 0f);

                    BoxCollider2D col = edge.AddComponent<BoxCollider2D>();
                    col.size = dirs[i].x != 0 ? new Vector2(0.16f, 1.0f) : new Vector2(1.0f, 0.16f);
                    col.isTrigger = false;
                }
            }
        }

        private static bool IsLedgeEdge(Vector2Int cell, HashSet<Vector2Int> ledgeCells)
        {
            if (!ledgeCells.Contains(cell))
            {
                return false;
            }
            return !ledgeCells.Contains(cell + Vector2Int.up)
                || !ledgeCells.Contains(cell + Vector2Int.down)
                || !ledgeCells.Contains(cell + Vector2Int.left)
                || !ledgeCells.Contains(cell + Vector2Int.right);
        }

        private static Tilemap CreateTilemapLayer(Transform parent, string layerName, int sortingOrder, int physicsLayer)
        {
            GameObject go = new GameObject(layerName);
            go.layer = physicsLayer;
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;
            Material builtinSpriteMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            if (builtinSpriteMat != null)
            {
                tr.sharedMaterial = builtinSpriteMat;
            }
            return tm;
        }

        private static void SetupWaterColliders(GameObject waterGo)
        {
            waterGo.layer = GameLayers.Obstacle;
            Rigidbody2D rb = waterGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            rb.gravityScale = 0f;

            TilemapCollider2D tileCol = waterGo.AddComponent<TilemapCollider2D>();
            tileCol.compositeOperation = Collider2D.CompositeOperation.Merge;

            CompositeCollider2D comp = waterGo.AddComponent<CompositeCollider2D>();
            comp.geometryType = CompositeCollider2D.GeometryType.Polygons;
            comp.isTrigger = false;
        }

        private static void BuildPerimeterBorders(Transform parent, float width, float height, float thickness)
        {
            GameObject borderRoot = new GameObject("ArenaBorders");
            borderRoot.transform.SetParent(parent, false);

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float fullW = width + thickness * 2f;
            float fullH = height + thickness * 2f;

            CreateBorderWall(borderRoot.transform, "Border_North", new Vector2(0f, halfH + thickness * 0.5f), new Vector2(fullW, thickness));
            CreateBorderWall(borderRoot.transform, "Border_South", new Vector2(0f, -(halfH + thickness * 0.5f)), new Vector2(fullW, thickness));
            CreateBorderWall(borderRoot.transform, "Border_East", new Vector2(halfW + thickness * 0.5f, 0f), new Vector2(thickness, fullH));
            CreateBorderWall(borderRoot.transform, "Border_West", new Vector2(-(halfW + thickness * 0.5f), 0f), new Vector2(thickness, fullH));
        }

        private static void CreateBorderWall(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject wall = new GameObject(name);
            wall.layer = GameLayers.Obstacle;
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = new Vector3(position.x, position.y, 0f);

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;
        }

        private static void PaintDisk(Tilemap map, TileBase tile, HashSet<Vector2Int> set, Vector2 center, float radius)
        {
            int minX = Mathf.FloorToInt(center.x - radius);
            int maxX = Mathf.CeilToInt(center.x + radius);
            int minY = Mathf.FloorToInt(center.y - radius);
            int maxY = Mathf.CeilToInt(center.y + radius);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) <= radius)
                    {
                        map.SetTile(new Vector3Int(x, y, 0), tile);
                        set.Add(new Vector2Int(x, y));
                    }
                }
            }
        }

        private static void PaintRect(Tilemap map, TileBase tile, HashSet<Vector2Int> set, int x0, int y0, int x1, int y1)
        {
            int minX = Mathf.Min(x0, x1);
            int maxX = Mathf.Max(x0, x1);
            int minY = Mathf.Min(y0, y1);
            int maxY = Mathf.Max(y0, y1);
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    map.SetTile(new Vector3Int(x, y, 0), tile);
                    set.Add(new Vector2Int(x, y));
                }
            }
        }

        private static void PaintWindingPath(
            Tilemap map,
            TileBase tile,
            HashSet<Vector2Int> set,
            Vector2 start,
            Vector2 end,
            float brushRadius,
            float swayAmplitude,
            float swayFrequency)
        {
            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length < 0.1f)
            {
                return;
            }
            Vector2 dir = delta / length;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int steps = Mathf.CeilToInt(length * 2f);

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float sway = Mathf.Sin(t * length * swayFrequency) * swayAmplitude * Mathf.Sin(t * Mathf.PI);
                Vector2 point = Vector2.Lerp(start, end, t) + perp * sway;
                PaintDisk(map, tile, set, point, brushRadius);
            }
        }

        private static void PaintEllipse(Tilemap map, TileBase tile, HashSet<Vector2Int> set, Vector2 center, float rx, float ry)
        {
            int minX = Mathf.FloorToInt(center.x - rx);
            int maxX = Mathf.CeilToInt(center.x + rx);
            int minY = Mathf.FloorToInt(center.y - ry);
            int maxY = Mathf.CeilToInt(center.y + ry);

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    float nx = (x + 0.5f - center.x) / rx;
                    float ny = (y + 0.5f - center.y) / ry;
                    if (nx * nx + ny * ny <= 1f)
                    {
                        map.SetTile(new Vector3Int(x, y, 0), tile);
                        set.Add(new Vector2Int(x, y));
                    }
                }
            }
        }

        private static bool IsNearAny(Vector2Int cell, HashSet<Vector2Int> targetSet, int margin)
        {
            for (int dx = -margin; dx <= margin; dx++)
            {
                for (int dy = -margin; dy <= margin; dy++)
                {
                    if (targetSet.Contains(new Vector2Int(cell.x + dx, cell.y + dy)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static TileBase LoadTile(string relativePath)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>(TilesRoot + "/" + relativePath);
        }

        private static TileBase[] NonNull(params TileBase[] tiles)
        {
            List<TileBase> list = new List<TileBase>();
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != null)
                {
                    list.Add(tiles[i]);
                }
            }
            return list.ToArray();
        }

        private static TileBase Pick(TileBase[] arr, System.Random rng)
        {
            return (arr != null && arr.Length > 0) ? arr[rng.Next(arr.Length)] : null;
        }

        private static GameObject FindOrCreateRoot(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == objectName)
                {
                    return root;
                }
            }

            GameObject created = new GameObject(objectName);
            SceneManager.MoveGameObjectToScene(created, scene);
            return created;
        }

        private static void RemoveRootIfExists(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == objectName)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    return;
                }
            }
        }
    }
}
