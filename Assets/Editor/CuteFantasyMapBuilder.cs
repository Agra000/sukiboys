using System.Collections.Generic;
using Sukiboys.CameraSystem;
using Sukiboys.Combat;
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
    /// Builds an expanded 192x192 (~10.2x area of 60x60) Hunger Games map using Cute_Fantasy_Free tiles & props:
    /// - Central Cornucopia Village Plaza (compact spawn ring with 4 grouped starter chests)
    /// - 4 Cardinal Highways + Scenic Outer Ring Trail connecting all biomes
    /// - NE Twin Highland Cliff Plateaus (Inner Plateau & Outer Summit Citadel)
    /// - NW Great Crystal Lake, Winding Western River with 3 Walkable Bridges & NW Overlook Mesa
    /// - SW Woodland Homestead Village + Expanded Farmlands + Outer Timber Camp
    /// - SE Crescent Lake, Southern Stream with 2 Walkable Bridges & Ancient Giant Oak Deepwoods
    /// - 4 Cardinal Outposts (North Camp, South River Outpost, East Lumber Yard, West Lakeside Ruin)
    /// - ~64 interactive LootChests (4 grouped at Cornucopia + ~60 widely separated across landmarks & 8x8 sectors)
    /// </summary>
    public static class CuteFantasyMapBuilder
    {
        private const string ScenePath = ProjectPaths.SampleScenePath;
        public const int MapWidth = 192;
        public const int MapHeight = 192;
        private const float BorderThickness = 2.5f;
        private const int MapSeed = 4242;

        private const float MinOuterChestSpacing = 18f;
        private const float MinOuterChestFromCenter = 18f;
        private const int TargetOuterChestCount = 60;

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

            // 1. Base Grass across 192x192 (+3 margin)
            BoundsInt groundBounds = new BoundsInt(-halfW - 3, -halfH - 3, 0, MapWidth + 6, MapHeight + 6, 1);
            TileBase[] grassBlock = new TileBase[groundBounds.size.x * groundBounds.size.y];
            for (int i = 0; i < grassBlock.Length; i++)
            {
                grassBlock[i] = grassTile;
            }
            groundMap.SetTilesBlock(groundBounds, grassBlock);

            // 2. HIGHLAND CLIFF PLATEAUS (NE Inner Plateau, NE Outer Summit Citadel, NW Overlook Mesa)
            if (cliffRule != null)
            {
                // 2a. NE Inner Highland Cliff Plateau (x: 24..44, y: 22..42)
                PaintCliffPlateau(cliffMap, cliffRule, cliffCells, 24, 22, 44, 42);
                for (int x = 33; x <= 35; x++) cliffOpenCells.Add(new Vector2Int(x, 22)); // South entry
                for (int y = 31; y <= 33; y++) cliffOpenCells.Add(new Vector2Int(24, y)); // West entry
                for (int y = 31; y <= 33; y++) cliffOpenCells.Add(new Vector2Int(44, y)); // East exit

                // 2b. NE Outer Summit Citadel (x: 58..82, y: 54..78)
                PaintCliffPlateau(cliffMap, cliffRule, cliffCells, 58, 54, 82, 78);
                for (int x = 68; x <= 71; x++) cliffOpenCells.Add(new Vector2Int(x, 54)); // South entry
                for (int y = 65; y <= 67; y++) cliffOpenCells.Add(new Vector2Int(58, y)); // West entry

                // 2c. NW Overlook Mesa (x: -82..-62, y: 58..78)
                PaintCliffPlateau(cliffMap, cliffRule, cliffCells, -82, 58, -62, 78);
                for (int x = -73; x <= -70; x++) cliffOpenCells.Add(new Vector2Int(x, 58)); // South entry
                for (int y = 66; y <= 68; y++) cliffOpenCells.Add(new Vector2Int(-62, y)); // East entry

                BuildCliffEdgeColliders(gridGo.transform, cliffCells, cliffOpenCells);
            }

            // 3. WATER & WALKABLE WOODEN BRIDGES (Lakes, Winding Rivers & Ponds)
            // Mark generous bridge zones BEFORE painting water so water renders on Tilemap_WaterVisual without solid collider
            MarkRect(bridgeCells, -49, -1, -40, 4);    // West Highway Bridge (horizontal)
            MarkRect(bridgeCells, -49, 22, -40, 26);   // NW River Crossing (horizontal)
            MarkRect(bridgeCells, -48, -24, -39, -20); // SW River Crossing (horizontal)
            MarkRect(bridgeCells, 0, -50, 6, -41);     // South Highway Bridge (vertical)
            MarkRect(bridgeCells, 25, -50, 31, -42);   // SE East Crossing (vertical)

            if (waterRule != null)
            {
                // NW Great Crystal Lake + Coves
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-50f, 46f), 11.5f, 8.5f);
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-38f, 52f), 7.5f, 6.0f);
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-58f, 38f), 6.5f, 5.2f);

                // Winding Western River flowing from NW Lake through 3 bridges to SW Pond
                PaintWaterStream(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells,
                    new Vector2(-45f, 38f), new Vector2(-43f, -36f), 1.95f, 1.5f, 0.11f);
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-42f, -40f), 5.5f, 4.2f);

                // SE Crescent Lake + Cove + Southern Winding Stream passing under 2 bridges
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(52f, -50f), 12.5f, 9.0f);
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(64f, -42f), 7.2f, 5.8f);
                PaintWaterStream(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells,
                    new Vector2(40f, -46f), new Vector2(-8f, -45f), 1.85f, 1.25f, 0.12f);

                // Scenic Outer Ponds (North & East)
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(-18f, 70f), 6.2f, 4.6f);
                PaintWaterEllipse(waterMap, waterUnderBridgeMap, waterRule, waterCenter, waterCells, bridgeCells, new Vector2(74f, 18f), 5.8f, 4.4f);

                SetupWaterColliders(waterMap.gameObject);
            }

            // Place Walkable Wooden Bridges over the 5 river crossings
            if (bridgeH != null)
            {
                bridgeMap.SetTile(new Vector3Int(-45, 1, 0), bridgeH);
                bridgeMap.SetTile(new Vector3Int(-44, 24, 0), bridgeH);
                bridgeMap.SetTile(new Vector3Int(-43, -22, 0), bridgeH);
            }
            if (bridgeV != null)
            {
                bridgeMap.SetTile(new Vector3Int(3, -45, 0), bridgeV);
                bridgeMap.SetTile(new Vector3Int(28, -46, 0), bridgeV);
            }

            // Sandy beach patches along NW Crystal Lake & SE Crescent Lake shores
            if (sandTile != null)
            {
                PaintBeachPatch(decorMap, sandTile, waterCells, -38, 37, -30, 44);
                PaintBeachPatch(decorMap, sandTile, waterCells, 37, -43, 45, -36);
            }

            // 4. ROADS, CORNUCOPIA VILLAGE PLAZA, OUTER RING TRAIL & FARMLANDS
            if (pathRule != null)
            {
                // Central Cornucopia Village Plaza (compact r ~6.2)
                PaintDisk(pathMap, pathRule, pathCells, Vector2.zero, 6.2f, waterCells);

                // 4 Main Cardinal Highways extending out to +/-82
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(0f, 5f), new Vector2(0f, 80f), 1.6f, 2.0f, 0.08f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(0f, -5f), new Vector2(4f, -80f), 1.6f, -1.6f, 0.08f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(5f, 0f), new Vector2(80f, 2f), 1.6f, 1.8f, 0.08f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(-5f, 0f), new Vector2(-80f, 1f), 1.6f, -1.5f, 0.08f, waterCells);

                // Scenic Outer Ring Trail (r ~56) connecting all 4 quadrants
                PaintRingTrail(pathMap, pathRule, pathCells, 56f, 1.35f, waterCells, cliffCells, cliffOpenCells);

                // NE Inner Plateau roads (South & West entries) + plaza
                PaintRect(pathMap, pathRule, pathCells, 33, 2, 35, 32, waterCells);
                PaintRect(pathMap, pathRule, pathCells, 2, 31, 44, 33, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(34f, 32f), 3.4f, waterCells);

                // NE Outer Summit Citadel road (South entry) + plaza
                PaintRect(pathMap, pathRule, pathCells, 68, 32, 71, 66, waterCells);
                PaintRect(pathMap, pathRule, pathCells, 45, 31, 69, 33, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(69.5f, 66f), 4.0f, waterCells);

                // NW Overlook Mesa trail (South entry) + plaza
                PaintRect(pathMap, pathRule, pathCells, -73, 46, -70, 68, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(-71.5f, 68f), 3.6f, waterCells);

                // SW Homestead Village courtyard & connecting trails
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(-26f, -26f), 4.2f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(-22f, -26f), new Vector2(0f, -24f), 1.35f, 1.2f, 0.18f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(-26f, -22f), new Vector2(-43f, -22f), 1.3f, 0.8f, 0.20f, waterCells);

                // SW Outer Timber Camp courtyard
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(-68f, -68f), 3.8f, waterCells);
                PaintWindingPath(pathMap, pathRule, pathCells, new Vector2(-65f, -65f), new Vector2(-44f, -44f), 1.3f, 1.4f, 0.14f, waterCells);

                // Cardinal Outpost Plazas
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(0f, 70f), 3.8f, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(5f, -72f), 3.6f, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(72f, 2f), 3.8f, waterCells);
                PaintDisk(pathMap, pathRule, pathCells, new Vector2(-74f, -2f), 3.6f, waterCells);
            }

            // Farmland Plots (SW Homestead Village, SW Outer Camp, North Outpost)
            if (farmRule != null)
            {
                PaintFarmPlot(farmMap, decorMap, farmRule, crops, reservedCells, rng, -36, -33, -29, -27);
                PaintFarmPlot(farmMap, decorMap, farmRule, crops, reservedCells, rng, -24, -36, -18, -31);
                PaintFarmPlot(farmMap, decorMap, farmRule, crops, reservedCells, rng, -76, -76, -69, -71);
                PaintFarmPlot(farmMap, decorMap, farmRule, crops, reservedCells, rng, 6, 66, 12, 71);
            }

            // 5. LANDMARK STRUCTURES & OBSTACLES on Tilemap_Obstacles
            // 5a. Cornucopia 4 Corner Lamp Posts & Giant Oak Cover Ring
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(4, 4), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-5, 4), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(4, -5), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-5, -5), lampPost);

            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(9, 7), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-9, 8), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(9, -8), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-9, -8), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(6, 10), rockBoulderA);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-7, -10), rockBoulderB);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-6, 10), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(7, -11), mediumOak);

            // 5b. SW Woodland Homestead Village (2 Blue-Roof Houses + Fences + Props)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-32, -23), houseBlue);
            MarkRect(reservedCells, -36, -25, -28, -15);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-20, -24), houseBlue);
            MarkRect(reservedCells, -24, -26, -16, -16);
            BuildFarmFence(obstacleMap, placedObstacles, fenceH, fenceV, fencePost, -37, -34, -28, -27);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-28, -26), signCarrot);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-27, -26), barrelCarrot);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-22, -29), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-31, -30), stumpLarge);

            // 5c. SW Outer Timber Camp (3rd Blue-Roof House + Camp Props)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-70, -64), houseBlue);
            MarkRect(reservedCells, -74, -66, -66, -56);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-64, -67), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-74, -68), fallenLog);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-65, -72), stumpLarge);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-68, -70), barrelCarrot);

            // 5d. North Outpost Camp (4th Blue-Roof House)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(0, 75), houseBlue);
            MarkRect(reservedCells, -4, 73, 4, 83);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-4, 69), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(4, 69), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(5, 72), signCarrot);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-6, 72), barrelCarrot);

            // 5e. East Lumber Yard Outpost (5th Blue-Roof House)
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(76, 6), houseBlue);
            MarkRect(reservedCells, 72, 4, 80, 14);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(70, 5), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(69, -2), fallenLog);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(75, -3), stumpLarge);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(79, -1), rockBoulderA);

            // 5f. West Lakeside Ruin & South River Outpost
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-78, 2), crystalStone);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-70, -6), rockBoulderB);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-76, -6), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-80, -4), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(1, -74), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(9, -74), lampPost);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(10, -70), barrelCarrot);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-1, -70), fallenLog);

            // 5g. NE Inner Plateau & Outer Summit Citadel Props
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(28, 38), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(40, 38), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(28, 26), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(40, 26), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(39, 33), crystalGold);

            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(63, 73), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(77, 73), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(77, 59), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(63, 59), mediumOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(74, 67), crystalGold);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(65, 67), goldOre);

            // 5h. NW Crystal Lake & Overlook Mesa Props
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-33, 45), crystalStone);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-32, 36), rockBoulderB);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-77, 73), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-66, 73), giantOak);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-76, 63), goldOre);
            PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(-67, 63), rockBoulderA);

            // 5i. SE Deep Ancient Giant Oak Woods (lush ambush groves)
            Vector2Int[] seAncientOaks =
            {
                new Vector2Int(22, -18), new Vector2Int(30, -24), new Vector2Int(38, -16),
                new Vector2Int(46, -26), new Vector2Int(58, -22), new Vector2Int(70, -28),
                new Vector2Int(24, -64), new Vector2Int(36, -70), new Vector2Int(50, -72),
                new Vector2Int(66, -68), new Vector2Int(78, -62), new Vector2Int(80, -48),
                new Vector2Int(76, -34), new Vector2Int(18, -32)
            };
            for (int i = 0; i < seAncientOaks.Length; i++)
            {
                Vector2Int cell = seAncientOaks[i];
                if (!waterCells.Contains(cell) && !pathCells.Contains(cell))
                {
                    PlaceObstacle(obstacleMap, placedObstacles, cell, i % 3 == 0 ? mediumOak : giantOak);
                }
            }

            // 5j. Organic Scatter of Trees, Rocks, Stumps & Logs across the 192x192 map
            TileBase[] rockPool = NonNull(rockBoulderA, rockBoulderB, rockSmall, crystalStone, goldOre);
            int targetInteriorObstacles = 580;
            int attempts = 0;
            while (placedObstacles.Count < targetInteriorObstacles && attempts < targetInteriorObstacles * 30)
            {
                attempts++;
                int x = rng.Next(-halfW + 5, halfW - 5);
                int y = rng.Next(-halfH + 5, halfH - 5);
                Vector2Int c = new Vector2Int(x, y);

                if (c.magnitude < 9.5f
                    || pathCells.Contains(c)
                    || reservedCells.Contains(c)
                    || IsNearAny(c, waterCells, 2)
                    || IsNearAny(c, bridgeCells, 3)
                    || IsNearAny(c, cliffOpenCells, 2)
                    || IsCliffEdge(c, cliffCells))
                {
                    continue;
                }

                bool tooClose = false;
                for (int i = 0; i < placedObstacles.Count; i++)
                {
                    Vector2Int diff = c - placedObstacles[i];
                    if (diff.sqrMagnitude < 27.04f) // 5.2f^2
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;

                double roll = rng.NextDouble();
                TileBase tile = roll < 0.48 ? giantOak
                    : (roll < 0.72 ? mediumOak
                    : (roll < 0.86 ? Pick(rockPool, rng)
                    : (roll < 0.94 ? stumpLarge : fallenLog)));

                if (tile != null)
                {
                    obstacleMap.SetTile(new Vector3Int(x, y, 0), tile);
                    placedObstacles.Add(c);
                }
            }

            // 5k. Dense 2-Row Giant Oak Perimeter Framing the 192x192 Arena (step 4 for smooth performance)
            for (int x = -halfW; x < halfW; x += 4)
            {
                PaintPerimeterTree(obstacleMap, x, halfH - 1, giantOak);
                PaintPerimeterTree(obstacleMap, x + 2, halfH - 2, mediumOak != null ? mediumOak : giantOak);
                PaintPerimeterTree(obstacleMap, x, -halfH, giantOak);
                PaintPerimeterTree(obstacleMap, x + 2, -halfH + 1, mediumOak != null ? mediumOak : giantOak);
            }
            for (int y = -halfH + 4; y < halfH - 3; y += 4)
            {
                PaintPerimeterTree(obstacleMap, -halfW, y, giantOak);
                PaintPerimeterTree(obstacleMap, -halfW + 1, y + 2, mediumOak != null ? mediumOak : giantOak);
                PaintPerimeterTree(obstacleMap, halfW - 1, y, giantOak);
                PaintPerimeterTree(obstacleMap, halfW - 2, y + 2, mediumOak != null ? mediumOak : giantOak);
            }

            // 6. LUSH WALKABLE DECOR (Flowers, Tulips, Grass Tufts, Red Mushrooms)
            for (int i = 0; i < 1200; i++)
            {
                int x = rng.Next(-halfW + 3, halfW - 3);
                int y = rng.Next(-halfH + 3, halfH - 3);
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

            // 8. Place ~64 LootChests: 4 grouped at Cornucopia + ~60 strictly separated (>= 18u apart) across all biomes!
            RuntimeAnimatorController chestController = ChestAssetSetupEditor.LoadChestController();
            ChestAssetSetupEditor.LoadChestSprites(out Sprite chestClosed, out Sprite chestOpen);

            GameObject chestRoot = new GameObject("LootChests");
            chestRoot.transform.SetParent(gridGo.transform, false);

            List<Vector2> allChestPositions = BuildSeparatedChestLayout(
                rng, halfW, halfH, waterCells, bridgeCells, cliffCells, reservedCells, obstacleMap, placedObstacles);

            for (int i = 0; i < allChestPositions.Count; i++)
            {
                GameObject cGo = new GameObject($"LootChest_{i + 1:00}");
                cGo.transform.SetParent(chestRoot.transform, false);
                cGo.transform.position = new Vector3(allChestPositions[i].x, allChestPositions[i].y, 0f);
                LootChest chest = cGo.AddComponent<LootChest>();
                chest.ConfigureVisuals(chestController, chestClosed, chestOpen);
            }

            // 9. Attach TilemapObstacleConverter (converts Tilemap_Obstacles + populates chests & bots on Play)
            TilemapObstacleConverter converter = gridGo.AddComponent<TilemapObstacleConverter>();
            converter.ConfigureReferences(
                obstacleMap,
                waterMap,
                MapWidth,
                MapHeight,
                BorderThickness,
                chestController,
                chestClosed,
                chestOpen,
                groundMap,
                cliffMap,
                pathMap,
                farmMap,
                waterUnderBridgeMap,
                bridgeMap);
            converter.ConfigureChestQuotas(4, Mathf.Max(TargetOuterChestCount, allChestPositions.Count - 4), MinOuterChestSpacing);

            // 10. Configure Player (Boy + animations + slower Hunger defaults for expanded map)
            GameObject playerGo = FindOrCreateRoot(scene, "Player");
            playerGo.transform.position = Vector3.zero;
            CharacterFactory.EnsurePlayerComponents(playerGo);

            HungerSystem playerHunger = playerGo.GetComponent<HungerSystem>();
            if (playerHunger != null)
            {
                playerHunger.Configure(
                    HungerSystem.DefaultMaxHunger,
                    HungerSystem.DefaultDrainPerSecond,
                    HungerSystem.DefaultSprintDrainMultiplier,
                    HungerSystem.DefaultStarvationDamagePerSecond,
                    true);
            }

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

            Debug.Log($"[Sukiboys] Cute Fantasy {MapWidth}x{MapHeight} Hunger Games Map + {allChestPositions.Count} LootChests + Boy Player built in {ScenePath}.");
        }

        private static List<Vector2> BuildSeparatedChestLayout(
            System.Random rng,
            int halfW,
            int halfH,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> bridgeCells,
            HashSet<Vector2Int> cliffCells,
            HashSet<Vector2Int> reservedCells,
            Tilemap obstacleMap,
            List<Vector2Int> placedObstacles)
        {
            List<Vector2> result = new List<Vector2>();

            // 1) 4 Cornucopia starter chests grouped around (0,0)
            result.Add(new Vector2(2.6f, 2.4f));
            result.Add(new Vector2(-2.8f, 2.4f));
            result.Add(new Vector2(2.6f, -2.6f));
            result.Add(new Vector2(-2.8f, -2.6f));

            List<Vector2> outerChests = new List<Vector2>();

            // 2) Curated landmark chests (1 per distinct landmark/outpost, all >= 18u apart)
            Vector2[] landmarkCandidates =
            {
                // NE Plateaus & Eastern Biome
                new Vector2(34.0f, 32.0f),   // NE Inner Highland Plateau center
                new Vector2(69.5f, 66.0f),   // NE Outer Summit Citadel center
                new Vector2(72.0f, 2.0f),    // East Lumber Yard Outpost
                new Vector2(22.0f, 6.0f),    // East Highway Midway
                new Vector2(56.0f, 28.0f),   // NE Valley Pass
                new Vector2(82.0f, 38.0f),   // Far East Highland Woods
                // NW Lakes, Bridges & Overlook
                new Vector2(-71.5f, 68.0f),  // NW Overlook Mesa center
                new Vector2(-34.0f, 40.0f),  // NW Crystal Lake Sandy Beach
                new Vector2(-56.0f, 18.0f),  // West of NW River Crossing
                new Vector2(-74.0f, -2.0f),  // West Lakeside Ruin Outpost
                new Vector2(-22.0f, 12.0f),  // NW Inner Glade
                new Vector2(-36.0f, 76.0f),  // Far North-West Shore
                // SW Homestead Village & Timber Camp
                new Vector2(-26.0f, -26.0f), // SW Homestead Courtyard
                new Vector2(-68.0f, -68.0f), // SW Outer Timber Camp
                new Vector2(-62.0f, -34.0f), // Far West River Bank
                new Vector2(-26.0f, -66.0f), // South-West Deep Forest
                new Vector2(-84.0f, -44.0f), // Far SW Border Clearing
                // SE Lakes & Ancient Oak Deepwoods
                new Vector2(40.0f, -38.0f),  // SE Crescent Lake Sandy Beach
                new Vector2(28.0f, -20.0f),  // SE Inner Ancient Grove
                new Vector2(68.0f, -24.0f),  // East-SE Clearing
                new Vector2(76.0f, -72.0f),  // Far SE Ancient Woods
                new Vector2(36.0f, -76.0f),  // South-SE Woods
                // North & South Outposts
                new Vector2(0.0f, 70.0f),    // North Camp Plaza
                new Vector2(5.0f, -72.0f),   // South River Outpost
                new Vector2(24.0f, 78.0f),   // North-East Border Grove
                new Vector2(-20.0f, 46.0f),  // North-West Meadow
                new Vector2(6.0f, -26.0f),   // South Highway Glade
                new Vector2(-2.0f, 34.0f)    // North Highway Glade
            };

            for (int i = 0; i < landmarkCandidates.Length; i++)
            {
                Vector2 candidate = landmarkCandidates[i];
                if (TryNudgeValidChestPosition(candidate, halfW, halfH, waterCells, bridgeCells, cliffCells, reservedCells, obstacleMap, placedObstacles, outerChests, out Vector2 resolved))
                {
                    outerChests.Add(resolved);
                }
            }

            // 3) Stratified 8x8 sector sweep across [-90, 90] so every region of the 192x192 map has spread-out chests
            const int sectors = 8;
            float span = (halfW - 6) * 2f;
            float sectorSize = span / sectors;
            float originX = -(halfW - 6);
            float originY = -(halfH - 6);

            List<Vector2Int> sectorCoords = new List<Vector2Int>(sectors * sectors);
            for (int sx = 0; sx < sectors; sx++)
            {
                for (int sy = 0; sy < sectors; sy++)
                {
                    sectorCoords.Add(new Vector2Int(sx, sy));
                }
            }
            // Shuffle sector order deterministically
            for (int i = sectorCoords.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                Vector2Int tmp = sectorCoords[i];
                sectorCoords[i] = sectorCoords[j];
                sectorCoords[j] = tmp;
            }

            for (int s = 0; s < sectorCoords.Count && outerChests.Count < TargetOuterChestCount; s++)
            {
                int sx = sectorCoords[s].x;
                int sy = sectorCoords[s].y;
                float minX = originX + sx * sectorSize + 2f;
                float maxX = originX + (sx + 1) * sectorSize - 2f;
                float minY = originY + sy * sectorSize + 2f;
                float maxY = originY + (sy + 1) * sectorSize - 2f;

                for (int attempt = 0; attempt < 45; attempt++)
                {
                    float cx = Mathf.Floor(Mathf.Lerp(minX, maxX, (float)rng.NextDouble())) + 0.5f;
                    float cy = Mathf.Floor(Mathf.Lerp(minY, maxY, (float)rng.NextDouble())) + 0.5f;
                    Vector2 candidate = new Vector2(cx, cy);

                    if (IsValidOuterChestPosition(candidate, halfW, halfH, waterCells, bridgeCells, cliffCells, reservedCells, obstacleMap, placedObstacles, outerChests))
                    {
                        outerChests.Add(candidate);
                        break;
                    }
                }
            }

            result.AddRange(outerChests);
            return result;
        }

        private static bool TryNudgeValidChestPosition(
            Vector2 preferred,
            int halfW,
            int halfH,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> bridgeCells,
            HashSet<Vector2Int> cliffCells,
            HashSet<Vector2Int> reservedCells,
            Tilemap obstacleMap,
            List<Vector2Int> placedObstacles,
            List<Vector2> outerChests,
            out Vector2 resolved)
        {
            Vector2[] offsets =
            {
                Vector2.zero,
                new Vector2(2f, 0f), new Vector2(-2f, 0f), new Vector2(0f, 2f), new Vector2(0f, -2f),
                new Vector2(3f, 3f), new Vector2(-3f, 3f), new Vector2(3f, -3f), new Vector2(-3f, -3f)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                Vector2 cand = preferred + offsets[i];
                if (IsValidOuterChestPosition(cand, halfW, halfH, waterCells, bridgeCells, cliffCells, reservedCells, obstacleMap, placedObstacles, outerChests))
                {
                    resolved = cand;
                    return true;
                }
            }

            resolved = Vector2.zero;
            return false;
        }

        private static bool IsValidOuterChestPosition(
            Vector2 pos,
            int halfW,
            int halfH,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> bridgeCells,
            HashSet<Vector2Int> cliffCells,
            HashSet<Vector2Int> reservedCells,
            Tilemap obstacleMap,
            List<Vector2Int> placedObstacles,
            List<Vector2> outerChests)
        {
            if (Mathf.Abs(pos.x) > halfW - 6 || Mathf.Abs(pos.y) > halfH - 6)
            {
                return false;
            }
            if (pos.magnitude < MinOuterChestFromCenter)
            {
                return false;
            }

            Vector2Int cell = new Vector2Int(Mathf.FloorToInt(pos.x), Mathf.FloorToInt(pos.y));
            if (reservedCells.Contains(cell)
                || IsNearAny(cell, waterCells, 2)
                || IsNearAny(cell, bridgeCells, 2)
                || IsNearCliffEdge(cell, cliffCells, 1)
                || obstacleMap.HasTile(new Vector3Int(cell.x, cell.y, 0)))
            {
                return false;
            }

            // Ensure clear space from nearby trees/houses/rocks
            for (int i = 0; i < placedObstacles.Count; i++)
            {
                Vector2 obsWorld = new Vector2(placedObstacles[i].x + 0.5f, placedObstacles[i].y + 0.5f);
                if ((pos - obsWorld).sqrMagnitude < 6.25f) // 2.5f clearance
                {
                    return false;
                }
            }

            // Enforce strict separation between all outer chests (>= MinOuterChestSpacing)
            float minSpacingSq = MinOuterChestSpacing * MinOuterChestSpacing;
            for (int i = 0; i < outerChests.Count; i++)
            {
                if ((pos - outerChests[i]).sqrMagnitude < minSpacingSq)
                {
                    return false;
                }
            }

            return true;
        }

        private static void PaintCliffPlateau(Tilemap cliffMap, TileBase cliffRule, HashSet<Vector2Int> cliffCells, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    bool chamfer = (x == x0 && y == y1) || (x == x1 && y == y1) || (x == x1 && y == y0);
                    if (chamfer) continue;
                    cliffMap.SetTile(new Vector3Int(x, y, 0), cliffRule);
                    cliffCells.Add(new Vector2Int(x, y));
                }
            }
        }

        private static void PaintBeachPatch(Tilemap decorMap, TileBase sandTile, HashSet<Vector2Int> waterCells, int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    Vector2Int c = new Vector2Int(x, y);
                    if (!waterCells.Contains(c))
                    {
                        decorMap.SetTile(new Vector3Int(x, y, 0), sandTile);
                    }
                }
            }
        }

        private static void PaintFarmPlot(
            Tilemap farmMap,
            Tilemap decorMap,
            TileBase farmRule,
            TileBase[] crops,
            HashSet<Vector2Int> reservedCells,
            System.Random rng,
            int x0, int y0, int x1, int y1)
        {
            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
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

        private static void BuildFarmFence(
            Tilemap obstacleMap,
            List<Vector2Int> placedObstacles,
            TileBase fenceH,
            TileBase fenceV,
            TileBase fencePost,
            int x0, int y0, int x1, int y1)
        {
            int gateX = (x0 + x1) / 2;
            for (int x = x0; x <= x1; x++)
            {
                if (x == gateX || x == gateX + 1) continue;
                TileBase f = (x == gateX - 1 || x == gateX + 2) && fencePost != null ? fencePost : fenceH;
                PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(x, y0), f);
            }
            for (int y = y0 + 1; y <= y1; y++)
            {
                PlaceObstacle(obstacleMap, placedObstacles, new Vector2Int(x0, y), fenceV);
            }
        }

        private static void PaintRingTrail(
            Tilemap map,
            TileBase tile,
            HashSet<Vector2Int> set,
            float radius,
            float brushRadius,
            HashSet<Vector2Int> waterCells,
            HashSet<Vector2Int> cliffCells,
            HashSet<Vector2Int> cliffOpenCells)
        {
            const int steps = 180;
            for (int i = 0; i < steps; i++)
            {
                float t = (i / (float)steps) * Mathf.PI * 2f;
                float r = radius + Mathf.Sin(t * 4f) * 3.0f;
                Vector2 pt = new Vector2(Mathf.Cos(t) * r, Mathf.Sin(t) * r);
                Vector2Int c = new Vector2Int(Mathf.RoundToInt(pt.x), Mathf.RoundToInt(pt.y));
                if (IsNearCliffEdge(c, cliffCells, 2) && !cliffOpenCells.Contains(c))
                {
                    continue;
                }
                PaintDisk(map, tile, set, pt, brushRadius, waterCells);
            }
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

        /// <summary>
        /// Merges contiguous cliff boundary cells into consolidated horizontal & vertical BoxCollider2D strips
        /// instead of spawning hundreds of individual 1x1 edge objects.
        /// </summary>
        private static void BuildCliffEdgeColliders(Transform parent, HashSet<Vector2Int> cliffCells, HashSet<Vector2Int> openCells)
        {
            GameObject cliffRoot = new GameObject("CliffEdgeColliders");
            cliffRoot.transform.SetParent(parent, false);

            int stripIndex = 0;
            // Collect edge segments per direction (Up/Down => horizontal strips grouped by Y, Left/Right => vertical strips grouped by X)
            BuildMergedHorizontalCliffEdges(cliffRoot.transform, cliffCells, openCells, Vector2Int.up, ref stripIndex);
            BuildMergedHorizontalCliffEdges(cliffRoot.transform, cliffCells, openCells, Vector2Int.down, ref stripIndex);
            BuildMergedVerticalCliffEdges(cliffRoot.transform, cliffCells, openCells, Vector2Int.left, ref stripIndex);
            BuildMergedVerticalCliffEdges(cliffRoot.transform, cliffCells, openCells, Vector2Int.right, ref stripIndex);
        }

        private static void BuildMergedHorizontalCliffEdges(
            Transform parent,
            HashSet<Vector2Int> cliffCells,
            HashSet<Vector2Int> openCells,
            Vector2Int dir,
            ref int stripIndex)
        {
            Dictionary<int, List<int>> rows = new Dictionary<int, List<int>>();
            foreach (Vector2Int cell in cliffCells)
            {
                if (openCells.Contains(cell) || cliffCells.Contains(cell + dir)) continue;
                if (!rows.TryGetValue(cell.y, out List<int> xs))
                {
                    xs = new List<int>();
                    rows[cell.y] = xs;
                }
                xs.Add(cell.x);
            }

            foreach (KeyValuePair<int, List<int>> kvp in rows)
            {
                int y = kvp.Key;
                List<int> xs = kvp.Value;
                xs.Sort();
                int runStart = 0;
                while (runStart < xs.Count)
                {
                    int runEnd = runStart;
                    while (runEnd + 1 < xs.Count && xs[runEnd + 1] == xs[runEnd] + 1)
                    {
                        runEnd++;
                    }

                    int x0 = xs[runStart];
                    int x1 = xs[runEnd];
                    float length = (x1 - x0) + 1f;
                    float centerX = (x0 + x1) * 0.5f + 0.5f;
                    float centerY = y + 0.5f + dir.y * 0.46f;

                    CreateCliffStrip(parent, $"CliffEdgeH_{stripIndex++}", new Vector2(centerX, centerY), new Vector2(length, 0.18f));
                    runStart = runEnd + 1;
                }
            }
        }

        private static void BuildMergedVerticalCliffEdges(
            Transform parent,
            HashSet<Vector2Int> cliffCells,
            HashSet<Vector2Int> openCells,
            Vector2Int dir,
            ref int stripIndex)
        {
            Dictionary<int, List<int>> cols = new Dictionary<int, List<int>>();
            foreach (Vector2Int cell in cliffCells)
            {
                if (openCells.Contains(cell) || cliffCells.Contains(cell + dir)) continue;
                if (!cols.TryGetValue(cell.x, out List<int> ys))
                {
                    ys = new List<int>();
                    cols[cell.x] = ys;
                }
                ys.Add(cell.y);
            }

            foreach (KeyValuePair<int, List<int>> kvp in cols)
            {
                int x = kvp.Key;
                List<int> ys = kvp.Value;
                ys.Sort();
                int runStart = 0;
                while (runStart < ys.Count)
                {
                    int runEnd = runStart;
                    while (runEnd + 1 < ys.Count && ys[runEnd + 1] == ys[runEnd] + 1)
                    {
                        runEnd++;
                    }

                    int y0 = ys[runStart];
                    int y1 = ys[runEnd];
                    float length = (y1 - y0) + 1f;
                    float centerX = x + 0.5f + dir.x * 0.46f;
                    float centerY = (y0 + y1) * 0.5f + 0.5f;

                    CreateCliffStrip(parent, $"CliffEdgeV_{stripIndex++}", new Vector2(centerX, centerY), new Vector2(0.18f, length));
                    runStart = runEnd + 1;
                }
            }
        }

        private static void CreateCliffStrip(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject edge = new GameObject(name);
            edge.layer = GameLayers.Obstacle;
            edge.transform.SetParent(parent, false);
            edge.transform.localPosition = new Vector3(center.x, center.y, 0f);
            BoxCollider2D col = edge.AddComponent<BoxCollider2D>();
            col.size = size;
            col.isTrigger = false;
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

        private static bool IsNearCliffEdge(Vector2Int cell, HashSet<Vector2Int> cliffCells, int margin)
        {
            for (int dx = -margin; dx <= margin; dx++)
            {
                for (int dy = -margin; dy <= margin; dy++)
                {
                    if (IsCliffEdge(new Vector2Int(cell.x + dx, cell.y + dy), cliffCells)) return true;
                }
            }
            return false;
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
