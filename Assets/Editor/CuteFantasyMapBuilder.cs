using System.Collections.Generic;
using Sukiboys.CameraSystem;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Sukiboys.Editor
{
    /// <summary>
    /// Builds a rich, handcrafted 60x60 Hunger Games map using Cute_Fantasy_Free tiles & props
    /// (Cornucopia Village Plaza, River + 2 Walkable Wooden Bridges, Highland Cliff Plateau,
    /// Woodland Homestead + Fenced Farm, Crystal Lake & Sandy Shore, Giant Oak Woods)
    /// with 16 interactive LootChests (2D Chests & Coins) and Player Boy.
    /// </summary>
    public static class CuteFantasyMapBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";
        private const int MapWidth = 60;
        private const int MapHeight = 60;
        private const float BorderThickness = 2.5f;
        private const int MapSeed = 4242;

        [MenuItem("Sukiboys/2. Build Cute Fantasy Hunger Games Map")]
        public static void BuildCuteFantasyMapScene()
        {
            if (CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Grass") == null)
            {
                CuteFantasyAssetSetupEditor.SetupCuteFantasyTilesAndPalette();
            }
            if (BoyAssetSetupEditor.LoadBoyController() == null)
            {
                BoyAssetSetupEditor.SetupBoySpritesAndAnimator();
            }
            if (ChestAssetSetupEditor.LoadChestController() == null)
            {
                ChestAssetSetupEditor.SetupChestAssets();
            }

            TileBase grassTile = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Grass");
            if (grassTile == null)
            {
                Debug.LogError("[Sukiboys] Cute Fantasy tiles missing. Run 'Sukiboys > 1. Setup Cute Fantasy Tiles & Palette' first.");
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // Replace old arena grids cleanly
            RemoveRootIfExists(scene, "Arena");
            RemoveRootIfExists(scene, "ForestMapGrid");
            RemoveRootIfExists(scene, "CuteFantasyMapGrid");

            GameObject gridGo = new GameObject("CuteFantasyMapGrid");
            SceneManager.MoveGameObjectToScene(gridGo, scene);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            // Multi-layer Tilemaps (all editable via Window > 2D > Tile Palette -> CuteFantasy_Palette)
            Tilemap groundMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Ground", SortingOrders.Ground, 0);
            Tilemap cliffMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Cliff", SortingOrders.Ground + 6, 0);
            Tilemap pathMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Path", SortingOrders.GroundDetail, 0);
            Tilemap farmMap = CreateTilemapLayer(gridGo.transform, "Tilemap_FarmLand", SortingOrders.GroundDetail + 2, 0);
            Tilemap waterUnderBridgeMap = CreateTilemapLayer(gridGo.transform, "Tilemap_WaterVisual", SortingOrders.GroundDetail + 4, 0);
            Tilemap waterMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Water", SortingOrders.GroundDetail + 5, GameLayers.Obstacle);
            Tilemap bridgeMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Bridge", SortingOrders.Cornucopia, 0);
            Tilemap decorMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Decor", SortingOrders.Cornucopia + 10, 0);
            Tilemap obstacleMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Obstacles", 0, 0);

            // Load Tiles & RuleTiles
            TileBase pathRule = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rule_Path");
            TileBase waterRule = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rule_Water");
            TileBase waterCenter = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Water_Center");
            TileBase cliffRule = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rule_Cliff");
            TileBase farmRule = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rule_FarmLand");
            TileBase sandTile = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Beach_Sand");

            TileBase bridgeH = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Bridge_H");
            TileBase bridgeV = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Bridge_V");
            TileBase fenceH = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Fence_H");
            TileBase fenceV = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Fence_V");
            TileBase fencePost = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Fence_Post");

            TileBase giantOak = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Oak_Tree");
            TileBase mediumOak = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Oak_Tree_Small");
            TileBase houseBlue = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_House_Wood_Blue");
            TileBase stumpLarge = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Stump_Large");
            TileBase fallenLog = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Fallen_Log");
            TileBase lampPost = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_LampPost");
            TileBase rockBoulderA = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rock_Boulder_A");
            TileBase rockBoulderB = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rock_Boulder_B");
            TileBase rockSmall = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Rock_Small");
            TileBase crystalStone = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Crystal_Stone");
            TileBase goldOre = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Gold_Ore_A");
            TileBase crystalGold = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Crystal_Gold");
            TileBase signCarrot = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Sign_Carrot");
            TileBase barrelCarrot = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Barrel_Carrot");

            TileBase[] grassTufts = NonNull(
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_GrassTuft_A"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_GrassTuft_B"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_GrassTuft_C")
            );
            TileBase[] flowers = NonNull(
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_WildFlowers_A"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_WildFlowers_B"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_WildFlowers_C"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Tulip_Red"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Tulip_Yellow"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Flower_Red"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Flower_Yellow"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_BellFlower_Red"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_BellFlower_Yellow")
            );
            TileBase mushroomRed = CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Mushroom_Red");
            TileBase[] crops = NonNull(
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Crop_Carrot_A"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Crop_Carrot_B"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Crop_Wheat_A"),
                CuteFantasyAssetSetupEditor.LoadGeneratedTile("CF_Crop_Wheat_B")
            );

            int halfW = MapWidth / 2;
            int halfH = MapHeight / 2;
            System.Random rng = new System.Random(MapSeed);

            HashSet<Vector2Int> pathCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> waterCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> bridgeCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> cliffCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> cliffOpenCells = new HashSet<Vector2Int>();
            HashSet<Vector2Int> reservedCells = new HashSet<Vector2Int>();
            List<Vector2Int> placedObstacles = new List<Vector2Int>();

            // 1. Base Grass across 60x60 (+3 margin)
            for (int x = -halfW - 3; x < halfW + 3; x++)
            {
                for (int y = -halfH - 3; y < halfH + 3; y++)
                {
                    groundMap.SetTile(new Vector3Int(x, y, 0), grassTile);
                }
            }

            // 2. NORTHEAST BIOME: Highland Cliff Plateau (x: 10..23, y: 10..22) with South & West entry openings
            if (cliffRule != null)
            {
                for (int x = 10; x <= 23; x++)
                {
                    for (int y = 10; y <= 22; y++)
                    {
                        bool chamfer = (x == 10 && y == 22) || (x == 23 && y == 22) || (x == 23 && y == 10);
                        if (chamfer) continue;
                        cliffMap.SetTile(new Vector3Int(x, y, 0), cliffRule);
                        cliffCells.Add(new Vector2Int(x, y));
                    }
                }
                // Wide entry openings on south (x=15..17, y=10) & west (x=10, y=15..16)
                for (int x = 15; x <= 17; x++) cliffOpenCells.Add(new Vector2Int(x, 10));
                for (int y = 15; y <= 16; y++) cliffOpenCells.Add(new Vector2Int(10, y));
                BuildCliffEdgeColliders(gridGo.transform, cliffCells, cliffOpenCells);
            }

            // 3. WATER & WOODEN BRIDGES: NW Crystal Lake -> Winding Forest Stream -> SE Lake
            // Bridge zones (walkable! Water renders on Tilemap_WaterVisual without collider under these cells)
            // West Bridge crossing (horizontal bridge at x=-15..-13, y=2..4)
            MarkRect(bridgeCells, -16, 1, -12, 4);
            // South-East Bridge crossing (vertical bridge at x=4..6, y=-15..-12)
            MarkRect(bridgeCells, 3, -16, 6, -12);

            if (waterRule != null)
            {
                // NW Crystal Lake
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-16.5f, 15.5f), 5.2f, 4.0f);
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-12.5f, 18.5f), 3.6f, 3.0f);

                // Winding western stream south from NW Lake through West Bridge toward SW shore
                PaintWaterStream(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells,
                    new Vector2(-15f, 12f), new Vector2(-14f, -4f), 1.65f, 1.4f, 0.25f);

                // SE Crescent Lake & eastern stream passing under South-East Bridge
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(15.5f, -15.5f), 5.0f, 3.8f);
                PaintWaterStream(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells,
                    new Vector2(12f, -14f), new Vector2(-1f, -14f), 1.55f, 1.0f, 0.28f);

                SetupWaterColliders(waterMap.gameObject);
            }

            // Place Walkable Wooden Bridges over the two river crossings
            if (bridgeH != null)
            {
                bridgeMap.SetTile(new Vector3Int(-14, 2, 0), bridgeH);
            }
            if (bridgeV != null)
            {
                bridgeMap.SetTile(new Vector3Int(5, -14, 0), bridgeV);
            }

            // Sandy beach patch along NW Crystal Lake south-east shore
            if (sandTile != null)
            {
                for (int x = -12; x <= -8; x++)
                {
                    for (int y = 13; y <= 16; y++)
                    {
                        Vector2Int c = new Vector2Int(x, y);
                        if (!waterCells.Contains(c))
                        {
                            decorMap.SetTile(new Vector3Int(x, y, 0), sandTile);
                        }
                    }
                }
            }

            // 4. ROADS & CORNUCOPIA VILLAGE PLAZA + HOMESTEAD FARMLAND
            if (pathRule != null)
            {
                // Central Cornucopia Village Plaza (r ~5.8)
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(0f, 0f), 5.8f, waterCells);

                // Main cardinal roads (3 tiles wide for clean RuleTile edges)
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(0f, 5f), new Vector2(0f, 22f), 1.45f, 1.6f, 0.22f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(0f, -5f), new Vector2(5f, -22f), 1.45f, -1.2f, 0.22f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(5f, 0f), new Vector2(22f, 0f), 1.45f, 1.3f, 0.22f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(-5f, 0f), new Vector2(-22f, 2f), 1.45f, -1.0f, 0.20f, waterCells);

                // Road climbing onto NE Highland Cliff Plateau through South Entry (x=15..17, y=10)
                PaintRect(pathMap, pathRule, pathCells, 15, 0, 17, 16, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(16.5f, 16.5f), 2.8f, waterCells);

                // Side trail from North Road into West Plateau Entry (x=10, y=15..16)
                PaintRect(pathMap, pathRule, pathCells, 1, 15, 14, 16, waterCells);

                // SW Woodland Homestead courtyard & connecting trail
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(-13f, -14f), 3.6f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(-10f, -14f), new Vector2(0f, -10f), 1.25f, 0.8f, 0.28f, waterCells);
            }

            // SW Homestead FarmLand Plot (tilled soil + crops)
            if (farmRule != null)
            {
                for (int x = -22; x <= -17; x++)
                {
                    for (int y = -18; y <= -13; y++)
                    {
                        farmMap.SetTile(new Vector3Int(x, y, 0), farmRule);
                        reservedCells.Add(new Vector2Int(x, y));
                        if (crops.Length > 0 && (x + y) % 2 == 0)
                        {
                            decorMap.SetTile(new Vector3Int(x, y, 0), crops[rng.Next(crops.Length)]);
                        }
                    }
                }
            }

            // 5. LANDMARK STRUCTURES & OBSTACLES on Tilemap_Obstacles
            // 5a. Cornucopia 4 Corner Lamp Posts & Giant Oak Cover Ring (trees much taller than Boy!)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(4, 4), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-5, 4), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(4, -5), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-5, -5), lampPost);

            // Ring of Giant Oak Trees & Boulders around Cornucopia (immediately visible stealth cover!)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(8, 6), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-8, 7), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(8, -7), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-8, -7), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(6, 9), rockBoulderA);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-7, -9), rockBoulderB);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-6, 9), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(7, -10), mediumOak);

            // 5b. SW Woodland Homestead: Blue-Roof Wooden House (6x8u) + Fences + Farm Props
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-18, -10), houseBlue);
            MarkRect(reservedCells, -22, -12, -14, -3); // Keep yard & roof footprint clean of random trees

            // Wooden Fences bordering the SW Farm plot
            for (int x = -23; x <= -16; x++)
            {
                if (x == -19 || x == -18) continue; // Gate opening
                TileBase f = (x == -20 || x == -17) && fencePost != null ? fencePost : fenceH;
                PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(x, -19), f);
            }
            for (int y = -18; y <= -13; y++)
            {
                PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-23, y), fenceV);
            }
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-16, -12), signCarrot);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-15, -12), barrelCarrot);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-11, -17), stumpLarge);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-15, -18), fallenLog);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-10, -11), lampPost);

            // 5c. NE Highland Cliff Plateau Giant Oaks & Crystals
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(13, 19), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(20, 19), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(20, 13), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(12, 12), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(21, 16), crystalGold);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(14, 13), rockBoulderA);

            // 5d. NW Crystal Lake Shore Rocks, Crystals & Giant Oaks
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-9, 17), crystalStone);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-10, 12), rockBoulderB);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-22, 16), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-22, 10), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-8, 21), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-18, 21), goldOre);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-19, 8), fallenLog);

            // 5e. SE Deep Ancient Giant Oak Woods (lush stealth/cover ambush forest!)
            Vector2Int[] seGiantOaks =
            {
                new Vector2Int(12, -9), new Vector2Int(18, -9), new Vector2Int(23, -11),
                new Vector2Int(11, -19), new Vector2Int(17, -22), new Vector2Int(22, -19),
                new Vector2Int(14, -4), new Vector2Int(21, -5)
            };
            for (int i = 0; i < seGiantOaks.Length; i++)
            {
                if (!waterCells.Contains(seGiantOaks[i]) && !pathCells.Contains(seGiantOaks[i]))
                {
                    PlaceObstacle(obstacleMap, placedObstacles, seGiantOaks[i], i % 3 == 0 ? mediumOak : giantOak);
                }
            }
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(9, -16), rockBoulderA);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(22, -15), stumpLarge);

            // 5f. Organic Scatter of Giant Oaks (4x5u), Medium Oaks (2x3u), Rocks, Stumps & Logs across remaining forest
            TileBase[] rockPool = NonNull(rockBoulderA, rockBoulderB, rockSmall, crystalStone, goldOre);
            int targetTotal = 95;
            int attempts = 0;
            while (placedObstacles.Count < targetTotal && attempts < targetTotal * 30)
            {
                attempts++;
                int x = rng.Next(-halfW + 4, halfW - 4);
                int y = rng.Next(-halfH + 4, halfH - 4);
                Vector2Int c = new Vector2Int(x, y);

                if (c.magnitude < 7.8f
                    || pathCells.Contains(c)
                    || reservedCells.Contains(c)
                    || IsNearAny(c, waterCells, 2)
                    || IsNearAny(c, bridgeCells, 2)
                    || IsNearAny(c, cliffOpenCells, 2)
                    || IsCliffEdge(c, cliffCells))
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < placedObstacles.Count; i++)
                {
                    if (Vector2Int.Distance(c, placedObstacles[i]) < 4.5f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                double roll = rng.NextDouble();
                TileBase tile = roll < 0.50 ? giantOak
                    : (roll < 0.72 ? mediumOak
                    : (roll < 0.86 ? Pick(rockPool, rng)
                    : (roll < 0.94 ? stumpLarge : fallenLog)));

                if (tile != null)
                {
                    obstacleMap.SetTile(new Vector3Int(x, y, 0), tile);
                    placedObstacles.Add(c);
                }
            }

            // 5g. Dense 2-Row Giant Oak Perimeter Framing the 60x60 Arena
            for (int x = -halfW; x < halfW; x += 3)
            {
                PaintPerimeterTree(obstacleMap, x, halfH - 1, giantOak);
                PaintPerimeterTree(obstacleMap, x + 1, halfH - 2, mediumOak != null ? mediumOak : giantOak);
                PaintPerimeterTree(obstacleMap, x, -halfH, giantOak);
                PaintPerimeterTree(obstacleMap, x + 1, -halfH + 1, mediumOak != null ? mediumOak : giantOak);
            }
            for (int y = -halfH + 3; y < halfH - 2; y += 3)
            {
                PaintPerimeterTree(obstacleMap, -halfW, y, giantOak);
                PaintPerimeterTree(obstacleMap, -halfW + 1, y + 1, mediumOak != null ? mediumOak : giantOak);
                PaintPerimeterTree(obstacleMap, halfW - 1, y, giantOak);
                PaintPerimeterTree(obstacleMap, halfW - 2, y + 1, mediumOak != null ? mediumOak : giantOak);
            }

            // 6. LUSH WALKABLE DECOR (Flowers, Tulips, Grass Tufts, Red Mushrooms)
            for (int i = 0; i < 230; i++)
            {
                int x = rng.Next(-halfW + 2, halfW - 2);
                int y = rng.Next(-halfH + 2, halfH - 2);
                Vector2Int c = new Vector2Int(x, y);
                if (pathCells.Contains(c)
                    || waterCells.Contains(c)
                    || bridgeCells.Contains(c)
                    || reservedCells.Contains(c)
                    || obstacleMap.HasTile(new Vector3Int(x, y, 0))
                    || decorMap.HasTile(new Vector3Int(x, y, 0)))
                {
                    continue;
                }

                double roll = rng.NextDouble();
                TileBase decor = roll < 0.45 ? Pick(grassTufts, rng)
                    : (roll < 0.85 ? Pick(flowers, rng) : mushroomRed);
                if (decor != null)
                {
                    decorMap.SetTile(new Vector3Int(x, y, 0), decor);
                }
            }

            // Refresh all Rule Tiles so edges & corners render cleanly
            groundMap.RefreshAllTiles();
            cliffMap.RefreshAllTiles();
            pathMap.RefreshAllTiles();
            farmMap.RefreshAllTiles();
            waterUnderBridgeMap.RefreshAllTiles();
            waterMap.RefreshAllTiles();

            // 7. Solid 4-Wall Perimeter Border Colliders
            BuildPerimeterBorders(gridGo.transform, MapWidth, MapHeight, BorderThickness);

            // 8. Place 16 Landmark LootChests (2D Chests & Coins) across Cornucopia & all biomes!
            RuntimeAnimatorController chestController = ChestAssetSetupEditor.LoadChestController();
            ChestAssetSetupEditor.LoadChestSprites(out Sprite chestClosed, out Sprite chestOpen);

            GameObject chestRoot = new GameObject("LootChests");
            chestRoot.transform.SetParent(gridGo.transform, false);

            Vector2[] landmarkChestPositions =
            {
                // 4 Cornucopia Plaza Chests (immediately visible at spawn!)
                new Vector2(2.6f, 2.4f),
                new Vector2(-2.8f, 2.4f),
                new Vector2(2.6f, -2.6f),
                new Vector2(-2.8f, -2.6f),
                // 2 Woodland Homestead Chests (front courtyard & farm side)
                new Vector2(-13.5f, -13.0f),
                new Vector2(-16.5f, -14.5f),
                // 3 NE Highland Cliff Plateau Chests
                new Vector2(16.5f, 16.8f),
                new Vector2(13.5f, 16.0f),
                new Vector2(19.5f, 15.5f),
                // 3 NW Crystal Lake & Bridge Chests
                new Vector2(-10.0f, 14.5f),
                new Vector2(-10.5f, 4.5f),
                new Vector2(-4.5f, 18.5f),
                // 4 SE Giant Oak Woods & South Bridge Chests
                new Vector2(10.5f, -12.0f),
                new Vector2(16.5f, -6.5f),
                new Vector2(20.5f, -21.0f),
                new Vector2(3.5f, -18.5f)
            };

            for (int i = 0; i < landmarkChestPositions.Length; i++)
            {
                GameObject cGo = new GameObject($"LootChest_{i + 1:00}");
                cGo.transform.SetParent(chestRoot.transform, false);
                cGo.transform.position = new Vector3(landmarkChestPositions[i].x, landmarkChestPositions[i].y, 0f);
                LootChest chest = cGo.AddComponent<LootChest>();
                chest.ConfigureVisuals(chestController, chestClosed, chestOpen);
            }

            // 9. Attach TilemapObstacleConverter (converts Tilemap_Obstacles + populates chests & cover dummies on Play)
            TilemapObstacleConverter converter = gridGo.AddComponent<TilemapObstacleConverter>();
            converter.ConfigureReferences(obstacleMap, waterMap, MapWidth, MapHeight, BorderThickness, chestController, chestClosed, chestOpen);

            // 10. Configure Player (Boy with 4-dir animations + YDepthSorter + ObstacleRaycastSensor + Vitals/Inventory)
            GameObject playerGo = FindOrCreateRoot(scene, "Player");
            playerGo.transform.position = Vector3.zero;
            CharacterFactory.EnsurePlayerComponents(playerGo);

            BoyCharacterAnimator boyAnim = playerGo.GetComponent<BoyCharacterAnimator>();
            RuntimeAnimatorController boyController = BoyAssetSetupEditor.LoadBoyController();
            Sprite idleSprite = BoyAssetSetupEditor.LoadDefaultIdleSprite();
            if (boyAnim != null && boyController != null)
            {
                boyAnim.Configure(boyController, idleSprite, 1.12f);
            }

            // 11. CoverVisibilitySystem
            GameObject coverGo = FindOrCreateRoot(scene, "CoverVisibilitySystem");
            CoverVisibilitySystem coverSystem = CharacterFactory.GetOrAdd<CoverVisibilitySystem>(coverGo);
            coverSystem.SetViewer(playerGo.transform);
            coverSystem.Configure(converter.CloseRevealRadius);

            // 12. Main Camera
            Camera mainCam = Object.FindFirstObjectByType<Camera>();
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            mainCam.orthographic = true;
            mainCam.orthographicSize = 7.5f;
            mainCam.backgroundColor = new Color(0.11f, 0.24f, 0.13f, 1f);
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

            Debug.Log("[Sukiboys] Cute Fantasy 60x60 Hunger Games Map + 16 LootChests + Boy Player built in " + ScenePath +
                ". Open Window > 2D > Tile Palette and select 'CuteFantasy_Palette' to paint/edit anytime!");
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
            if (builtinSpriteMat != null) tr.sharedMaterial = builtinSpriteMat;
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

        private static void BuildCliffEdgeColliders(Transform parent, HashSet<Vector2Int> cliffCells, HashSet<Vector2Int> openCells)
        {
            GameObject cliffRoot = new GameObject("CliffEdgeColliders");
            cliffRoot.transform.SetParent(parent, false);

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (Vector2Int cell in cliffCells)
            {
                if (openCells.Contains(cell)) continue;
                for (int i = 0; i < dirs.Length; i++)
                {
                    if (cliffCells.Contains(cell + dirs[i])) continue;
                    GameObject edge = new GameObject($"CliffEdge_{cell.x}_{cell.y}_{i}");
                    edge.layer = GameLayers.Obstacle;
                    edge.transform.SetParent(cliffRoot.transform, false);
                    Vector2 center = new Vector2(cell.x + 0.5f, cell.y + 0.5f) + (Vector2)dirs[i] * 0.46f;
                    edge.transform.localPosition = new Vector3(center.x, center.y, 0f);
                    BoxCollider2D col = edge.AddComponent<BoxCollider2D>();
                    col.size = dirs[i].x != 0 ? new Vector2(0.16f, 1f) : new Vector2(1f, 0.16f);
                    col.isTrigger = false;
                }
            }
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

        private static void PlaceWaterCell(
            Tilemap solidWaterMap,
            Tilemap visualUnderBridgeMap,
            TileBase waterRule,
            TileBase waterCenter,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> bridgeCells,
            int x,
            int y)
        {
            Vector2Int c = new Vector2Int(x, y);
            Vector3Int pos = new Vector3Int(x, y, 0);
            if (bridgeCells.Contains(c))
            {
                visualUnderBridgeMap.SetTile(pos, waterCenter != null ? waterCenter : waterRule);
            }
            else
            {
                solidWaterMap.SetTile(pos, waterRule);
                waterCells.Add(c);
            }
        }

        private static void PaintWaterEllipse(
            Tilemap solidWaterMap,
            Tilemap visualUnderBridgeMap,
            TileBase waterRule,
            TileBase waterCenter,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> bridgeCells,
            Vector2 center,
            float rx,
            float ry)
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
                        PlaceWaterCell(solidWaterMap, visualUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, x, y);
                    }
                }
            }
        }

        private static void PaintWaterStream(
            Tilemap solidWaterMap,
            Tilemap visualUnderBridgeMap,
            TileBase waterRule,
            TileBase waterCenter,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> bridgeCells,
            Vector2 start,
            Vector2 end,
            float radius,
            float swayAmp,
            float swayFreq)
        {
            Vector2 delta = end - start;
            float len = delta.magnitude;
            if (len < 0.1f) return;
            Vector2 dir = delta / len;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int steps = Mathf.CeilToInt(len * 2f);

            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float sway = Mathf.Sin(t * len * swayFreq) * swayAmp * Mathf.Sin(t * Mathf.PI);
                Vector2 pt = Vector2.Lerp(start, end, t) + perp * sway;
                PaintWaterEllipse(solidWaterMap, visualUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, pt, radius, radius);
            }
        }

        private static void PaintDisk(Tilemap map, TileBase tile, HashSet<Vector2Int> set, Vector2 center, float radius, HashSet<Vector2Int> blocked)
        {
            int minX = Mathf.FloorToInt(center.x - radius);
            int maxX = Mathf.CeilToInt(center.x + radius);
            int minY = Mathf.FloorToInt(center.y - radius);
            int maxY = Mathf.CeilToInt(center.y + radius);
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector2Int c = new Vector2Int(x, y);
                    if (blocked.Contains(c)) continue;
                    if (Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) <= radius)
                    {
                        map.SetTile(new Vector3Int(x, y, 0), tile);
                        set.Add(c);
                    }
                }
            }
        }

        private static void PaintRect(Tilemap map, TileBase tile, HashSet<Vector2Int> set, int x0, int y0, int x1, int y1, HashSet<Vector2Int> blocked)
        {
            for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
            {
                for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                {
                    Vector2Int c = new Vector2Int(x, y);
                    if (blocked.Contains(c)) continue;
                    map.SetTile(new Vector3Int(x, y, 0), tile);
                    set.Add(c);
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
            float swayAmp,
            float swayFreq,
            HashSet<Vector2Int> blocked)
        {
            Vector2 delta = end - start;
            float len = delta.magnitude;
            if (len < 0.1f) return;
            Vector2 dir = delta / len;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            int steps = Mathf.CeilToInt(len * 2f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float sway = Mathf.Sin(t * len * swayFreq) * swayAmp * Mathf.Sin(t * Mathf.PI);
                Vector2 pt = Vector2.Lerp(start, end, t) + perp * sway;
                PaintDisk(map, tile, set, pt, brushRadius, blocked);
            }
        }

        private static void PlaceObstacle(Tilemap obstacleMap, List<Vector2Int> placed, Vector2Int cell, TileBase tile)
        {
            if (tile == null) return;
            obstacleMap.SetTile(new Vector3Int(cell.x, cell.y, 0), tile);
            placed.Add(cell);
        }

        private static void PaintPerimeterTree(Tilemap obstacleMap, int x, int y, TileBase tile)
        {
            if (tile == null) return;
            Vector3Int pos = new Vector3Int(x, y, 0);
            if (!obstacleMap.HasTile(pos))
            {
                obstacleMap.SetTile(pos, tile);
            }
        }

        private static void MarkRect(HashSet<Vector2Int> set, int x0, int y0, int x1, int y1)
        {
            for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
            {
                for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                {
                    set.Add(new Vector2Int(x, y));
                }
            }
        }

        private static bool IsNearAny(Vector2Int cell, HashSet<Vector2Int> set, int margin)
        {
            for (int dx = -margin; dx <= margin; dx++)
            {
                for (int dy = -margin; dy <= margin; dy++)
                {
                    if (set.Contains(new Vector2Int(cell.x + dx, cell.y + dy))) return true;
                }
            }
            return false;
        }

        private static bool IsCliffEdge(Vector2Int cell, HashSet<Vector2Int> cliffCells)
        {
            if (!cliffCells.Contains(cell)) return false;
            return !cliffCells.Contains(cell + Vector2Int.up)
                || !cliffCells.Contains(cell + Vector2Int.down)
                || !cliffCells.Contains(cell + Vector2Int.left)
                || !cliffCells.Contains(cell + Vector2Int.right);
        }

        private static TileBase[] NonNull(params TileBase[] tiles)
        {
            List<TileBase> list = new List<TileBase>();
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] != null) list.Add(tiles[i]);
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
                if (root.name == objectName) return root;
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
                    Object.DestroyImmediate(root);
                    return;
                }
            }
        }
    }
}
