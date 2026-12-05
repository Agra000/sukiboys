using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sukiboys.Editor
{
    /// <summary>
    /// Slices Cute_Fantasy_Free 16x16 pixel-art tiles & outdoor decorations (Point filter, PPU 16),
    /// creates Unity RuleTiles (Path, Water, Cliff, FarmLand) + prop Tiles,
    /// and generates a ready-to-paint CuteFantasy_Palette.prefab for Window > 2D > Tile Palette.
    /// </summary>
    public static class CuteFantasyAssetSetupEditor
    {
        public const string PackRoot = "Assets/Cute_Fantasy_Free/Cute_Fantasy_Free";
        public const string TilesPngRoot = PackRoot + "/Tiles";
        public const string DecorPngRoot = PackRoot + "/Outdoor decoration";
        public const string GeneratedTilesFolder = "Assets/Cute_Fantasy_Free/GeneratedTiles";
        public const string PaletteFolder = "Assets/Cute_Fantasy_Free/Palettes";
        public const string PalettePrefabPath = PaletteFolder + "/CuteFantasy_Palette.prefab";

        private static readonly Vector2 CenterPivot = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 BottomPivot = new Vector2(0.5f, 0.12f);

        [MenuItem("Sukiboys/1. Setup Cute Fantasy Tiles & Palette")]
        public static void SetupCuteFantasyTilesAndPalette()
        {
            if (!AssetDatabase.IsValidFolder(PackRoot))
            {
                Debug.LogError("[Sukiboys] Cute_Fantasy_Free folder not found at " + PackRoot);
                return;
            }

            // Ensure Boy and Chest assets are also sliced & animated
            if (BoyAssetSetupEditor.LoadBoyController() == null)
            {
                BoyAssetSetupEditor.SetupBoySpritesAndAnimator();
            }
            if (ChestAssetSetupEditor.LoadChestController() == null)
            {
                ChestAssetSetupEditor.SetupChestAssets();
            }

            SliceAllCuteFantasyTextures();

            EnsureFolder(GeneratedTilesFolder);
            EnsureFolder(PaletteFolder);

            List<TileBase> terrainPaletteTiles = new List<TileBase>();
            List<TileBase> decorPaletteTiles = new List<TileBase>();
            List<TileBase> structurePaletteTiles = new List<TileBase>();
            List<TileBase> obstaclePaletteTiles = new List<TileBase>();

            // 1. Base Ground & Simple Tiles
            TileBase grassTile = CreateSimpleTile("CF_Grass", LoadSingleSprite(TilesPngRoot + "/Grass_Middle.png"));
            TileBase pathCenterTile = CreateSimpleTile("CF_Path_Center", LoadSingleSprite(TilesPngRoot + "/Path_Middle.png"));
            TileBase waterCenterTile = CreateSimpleTile("CF_Water_Center", LoadSingleSprite(TilesPngRoot + "/Water_Middle.png"));

            // 2. Auto-tiling RuleTiles (Path, Water, Cliff, FarmLand)
            RuleTile pathRule = Create3x6RuleTile("CF_Rule_Path", TilesPngRoot + "/Path_Tile.png", LoadSingleSprite(TilesPngRoot + "/Path_Middle.png"));
            RuleTile waterRule = Create3x6RuleTile("CF_Rule_Water", TilesPngRoot + "/Water_Tile.png", LoadSingleSprite(TilesPngRoot + "/Water_Middle.png"));
            RuleTile cliffRule = Create3x6RuleTile("CF_Rule_Cliff", TilesPngRoot + "/Cliff_Tile.png", LoadSingleSprite(TilesPngRoot + "/Grass_Middle.png"));
            RuleTile farmRule = Create3x3RuleTile("CF_Rule_FarmLand", TilesPngRoot + "/FarmLand_Tile.png");

            Dictionary<string, Sprite> beachSprites = LoadSpritesByName(TilesPngRoot + "/Beach_Tile.png");
            TileBase sandTile = CreateSimpleTile("CF_Beach_Sand", GetSpriteOrFallback(beachSprites, "Beach_r1c1", LoadSingleSprite(TilesPngRoot + "/Path_Middle.png")));

            AddNonNull(terrainPaletteTiles, grassTile, pathRule, waterRule, cliffRule, farmRule, sandTile, pathCenterTile, waterCenterTile);

            // 3. Bridges & Fences
            Dictionary<string, Sprite> bridgeSprites = LoadSpritesByName(DecorPngRoot + "/Bridge_Wood.png");
            TileBase bridgeH = CreateSimpleTile("CF_Bridge_H", GetSpriteOrFallback(bridgeSprites, "Bridge_Horizontal", null));
            TileBase bridgeV = CreateSimpleTile("CF_Bridge_V", GetSpriteOrFallback(bridgeSprites, "Bridge_Vertical_A", null));

            Dictionary<string, Sprite> fenceSprites = LoadSpritesByName(DecorPngRoot + "/Fences.png");
            TileBase fenceH = CreateSimpleTile("CF_Fence_H", GetSpriteOrFallback(fenceSprites, "Fence_r0c2", null));
            TileBase fenceV = CreateSimpleTile("CF_Fence_V", GetSpriteOrFallback(fenceSprites, "Fence_r1c0", null));
            TileBase fencePost = CreateSimpleTile("CF_Fence_Post", GetSpriteOrFallback(fenceSprites, "Fence_r3c0", null));

            AddNonNull(structurePaletteTiles, bridgeH, bridgeV, fenceH, fenceV, fencePost);

            // 4. Outdoor Decorations (Walkable Decor + Obstacle Props)
            Dictionary<string, Sprite> decorSprites = LoadSpritesByName(DecorPngRoot + "/Outdoor_Decor_Free.png");

            string[] walkableNames =
            {
                "GrassTuft_A", "GrassTuft_B", "GrassTuft_C",
                "WildFlowers_A", "WildFlowers_B", "WildFlowers_C",
                "Tulip_Red", "Tulip_Yellow", "Flower_Red", "Flower_Yellow",
                "BellFlower_Red", "BellFlower_Yellow", "Mushroom_Red",
                "Crop_Carrot_A", "Crop_Carrot_B", "Crop_Wheat_A", "Crop_Wheat_B"
            };
            for (int i = 0; i < walkableNames.Length; i++)
            {
                if (decorSprites.TryGetValue(walkableNames[i], out Sprite sp))
                {
                    AddNonNull(decorPaletteTiles, CreateSimpleTile("CF_" + walkableNames[i], sp));
                }
            }

            // 5. Giant Oak Tree (4x5 units!), Medium Oak Tree (2x3 units!), House (6x8 units!), Rocks, Stump, Fallen Log, LampPost
            Sprite giantOakSprite = LoadSingleSprite(DecorPngRoot + "/Oak_Tree.png");
            Dictionary<string, Sprite> smallOakSprites = LoadSpritesByName(DecorPngRoot + "/Oak_Tree_Small.png");
            Sprite houseSprite = LoadSingleSprite(DecorPngRoot + "/House_1_Wood_Base_Blue.png");

            TileBase giantOakTile = CreateSimpleTile("CF_Oak_Tree", giantOakSprite);
            TileBase mediumOakTile = CreateSimpleTile("CF_Oak_Tree_Small", GetSpriteOrFallback(smallOakSprites, "Oak_Tree_Medium", null));
            TileBase houseTile = CreateSimpleTile("CF_House_Wood_Blue", houseSprite);
            AddNonNull(obstaclePaletteTiles, giantOakTile, mediumOakTile, houseTile);

            string[] obstacleDecorNames =
            {
                "Stump_Large", "Fallen_Log", "LampPost",
                "Rock_Small", "Rock_Flat", "Rock_Boulder_A", "Rock_Boulder_B",
                "Crystal_Stone", "Gold_Ore_A", "Crystal_Gold", "Sign_Carrot", "Barrel_Carrot"
            };
            for (int i = 0; i < obstacleDecorNames.Length; i++)
            {
                if (decorSprites.TryGetValue(obstacleDecorNames[i], out Sprite sp))
                {
                    AddNonNull(obstaclePaletteTiles, CreateSimpleTile("CF_" + obstacleDecorNames[i], sp));
                }
            }

            // 6. Build Tile Palette Prefab (ready for Window > 2D > Tile Palette)
            BuildTilePalettePrefab(terrainPaletteTiles, decorPaletteTiles, structurePaletteTiles, obstaclePaletteTiles);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Sukiboys] Cute Fantasy Tiles, RuleTiles (Path/Water/Cliff/FarmLand) & Palette created at " + PalettePrefabPath);
        }

        public static TileBase LoadGeneratedTile(string tileName)
        {
            return AssetDatabase.LoadAssetAtPath<TileBase>($"{GeneratedTilesFolder}/{tileName}.asset");
        }

        private static void SliceAllCuteFantasyTextures()
        {
            ConfigureSingleSprite(TilesPngRoot + "/Grass_Middle.png", CenterPivot);
            ConfigureSingleSprite(TilesPngRoot + "/Path_Middle.png", CenterPivot);
            ConfigureSingleSprite(TilesPngRoot + "/Water_Middle.png", CenterPivot);

            SliceUniformGrid(TilesPngRoot + "/Path_Tile.png", 3, 6, 16, 16, "Path", CenterPivot);
            SliceUniformGrid(TilesPngRoot + "/Water_Tile.png", 3, 6, 16, 16, "Water", CenterPivot);
            SliceUniformGrid(TilesPngRoot + "/Cliff_Tile.png", 3, 6, 16, 16, "Cliff", CenterPivot);
            SliceUniformGrid(TilesPngRoot + "/FarmLand_Tile.png", 3, 3, 16, 16, "Farm", CenterPivot);
            SliceUniformGrid(TilesPngRoot + "/Beach_Tile.png", 5, 3, 16, 16, "Beach", CenterPivot);

            // Trees (Giant 64x80 = 4x5 units; Medium 32x48 = 2x3 units) & House (96x128 = 6x8 units)
            ConfigureSingleSprite(DecorPngRoot + "/Oak_Tree.png", new Vector2(0.5f, 0.16f));
            ConfigureSingleSprite(DecorPngRoot + "/House_1_Wood_Base_Blue.png", new Vector2(0.5f, 0.08f));

            SliceCustomRects(DecorPngRoot + "/Oak_Tree_Small.png", new[]
            {
                MakeRect("Oak_Stump_Small", 0, 0, 32, 48, new Vector2(0.5f, 0.14f)),
                MakeRect("Oak_Tree_Medium", 32, 0, 32, 48, new Vector2(0.5f, 0.14f)),
                MakeRect("Oak_Tree_Medium_Clean", 64, 0, 32, 48, new Vector2(0.5f, 0.14f))
            });

            SliceCustomRects(DecorPngRoot + "/Bridge_Wood.png", new[]
            {
                MakeRect("Bridge_Horizontal", 0, 0, 48, 48, CenterPivot),
                MakeRect("Bridge_Vertical_A", 48, 0, 48, 48, CenterPivot),
                MakeRect("Bridge_Vertical_B", 96, 0, 48, 48, CenterPivot)
            });

            SliceUniformGrid(DecorPngRoot + "/Fences.png", 4, 4, 16, 16, "Fence", BottomPivot);

            // Outdoor_Decor_Free.png (112x192 = 7 cols x 12 rows of 16x16; y=0 at bottom)
            SliceCustomRects(DecorPngRoot + "/Outdoor_Decor_Free.png", new[]
            {
                // Row 0 (top, y=176)
                MakeRect("GrassTuft_A", 0, 176, 16, 16, CenterPivot),
                MakeRect("GrassTuft_B", 16, 176, 16, 16, CenterPivot),
                MakeRect("GrassTuft_C", 32, 176, 16, 16, CenterPivot),
                MakeRect("Sign_Carrot", 48, 176, 16, 16, BottomPivot),
                MakeRect("Barrel_Carrot", 64, 176, 16, 16, BottomPivot),
                MakeRect("Sign_Wheat", 80, 176, 16, 16, BottomPivot),
                MakeRect("Barrel_Wheat", 96, 176, 16, 16, BottomPivot),
                // Row 1 (y=160)
                MakeRect("WildFlowers_A", 0, 160, 16, 16, CenterPivot),
                MakeRect("WildFlowers_B", 16, 160, 16, 16, CenterPivot),
                MakeRect("WildFlowers_C", 32, 160, 16, 16, CenterPivot),
                // Row 2 (y=144)
                MakeRect("Stump_Large", 0, 144, 16, 16, BottomPivot),
                MakeRect("Rock_Small", 16, 144, 16, 16, BottomPivot),
                MakeRect("Rock_Flat", 32, 144, 16, 16, BottomPivot),
                MakeRect("Crop_Carrot_A", 48, 144, 16, 16, CenterPivot),
                MakeRect("Crop_Carrot_B", 64, 144, 16, 16, CenterPivot),
                MakeRect("Crop_Wheat_A", 80, 144, 16, 16, CenterPivot),
                MakeRect("Crop_Wheat_B", 96, 144, 16, 16, CenterPivot),
                // Row 3 (y=128)
                MakeRect("Rock_Boulder_A", 0, 128, 16, 16, BottomPivot),
                MakeRect("Rock_Boulder_B", 16, 128, 16, 16, BottomPivot),
                MakeRect("Rock_Cluster", 32, 128, 16, 16, BottomPivot),
                MakeRect("Crystal_Stone", 48, 128, 16, 16, BottomPivot),
                // Row 5 (y=96) + tall LampPost (16x48 at x=64, y=80)
                MakeRect("Gold_Ore_A", 0, 96, 16, 16, BottomPivot),
                MakeRect("Gold_Ore_B", 16, 96, 16, 16, BottomPivot),
                MakeRect("Crystal_Gold", 48, 96, 16, 16, BottomPivot),
                MakeRect("LampPost", 64, 80, 16, 48, new Vector2(0.5f, 0.08f)),
                // Row 7 (y=64)
                MakeRect("Fallen_Log", 0, 64, 32, 16, BottomPivot),
                MakeRect("Mushroom_Red", 32, 64, 16, 16, CenterPivot),
                // Flowers (bottom rows y=0..48)
                MakeRect("Tulip_Red", 0, 48, 16, 16, CenterPivot),
                MakeRect("Tulip_Yellow", 16, 48, 16, 16, CenterPivot),
                MakeRect("Flower_Red", 0, 16, 16, 16, CenterPivot),
                MakeRect("Flower_Yellow", 16, 16, 16, 16, CenterPivot),
                MakeRect("BellFlower_Red", 0, 0, 16, 16, CenterPivot),
                MakeRect("BellFlower_Yellow", 16, 0, 16, 16, CenterPivot)
            });
        }

        private static RuleTile Create3x6RuleTile(string assetName, string sheetPath, Sprite centerFallback)
        {
            string path = $"{GeneratedTilesFolder}/{assetName}.asset";
            RuleTile existing = AssetDatabase.LoadAssetAtPath<RuleTile>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            Dictionary<string, Sprite> s = LoadSpritesByName(sheetPath);
            string prefix = Path.GetFileNameWithoutExtension(sheetPath).Split('_')[0];

            Sprite GetCell(int r, int c) => GetSpriteOrFallback(s, $"{prefix}_r{r}c{c}", centerFallback);

            RuleTile rule = ScriptableObject.CreateInstance<RuleTile>();
            rule.m_DefaultSprite = GetCell(1, 1);
            rule.m_DefaultColliderType = Tile.ColliderType.Sprite;
            rule.m_TilingRules = new List<RuleTile.TilingRule>();

            const int T = RuleTile.TilingRuleOutput.Neighbor.This;
            const int N = RuleTile.TilingRuleOutput.Neighbor.NotThis;
            const int A = 0; // Don't care

            // Outer corners (3x3 block top)
            AddRule(rule, GetCell(0, 0), new[] { A, N, A, N, T, A, T, A }); // Top-Left
            AddRule(rule, GetCell(0, 2), new[] { A, N, A, T, N, A, T, A }); // Top-Right
            AddRule(rule, GetCell(2, 0), new[] { A, T, A, N, T, A, N, A }); // Bottom-Left
            AddRule(rule, GetCell(2, 2), new[] { A, T, A, T, N, A, N, A }); // Bottom-Right

            // Straight edges
            AddRule(rule, GetCell(0, 1), new[] { A, N, A, T, T, A, T, A }); // Top edge
            AddRule(rule, GetCell(2, 1), new[] { A, T, A, T, T, A, N, A }); // Bottom edge
            AddRule(rule, GetCell(1, 0), new[] { A, T, A, N, T, A, T, A }); // Left edge
            AddRule(rule, GetCell(1, 2), new[] { A, T, A, T, N, A, T, A }); // Right edge

            // Inner concave corners (middle 2x2 block rows 3..4)
            AddRule(rule, GetCell(3, 0), new[] { A, T, A, T, T, A, T, N }); // Missing BR
            AddRule(rule, GetCell(3, 1), new[] { A, T, A, T, T, N, T, A }); // Missing BL
            AddRule(rule, GetCell(4, 0), new[] { A, T, N, T, T, A, T, A }); // Missing TR
            AddRule(rule, GetCell(4, 1), new[] { N, T, A, T, T, A, T, A }); // Missing TL

            // Interior randomized fill (center + bottom row variations)
            RuleTile.TilingRule centerRule = new RuleTile.TilingRule
            {
                m_Output = RuleTile.TilingRuleOutput.OutputSprite.Random,
                m_Sprites = new[] { GetCell(1, 1), GetCell(1, 1), GetCell(1, 1), GetCell(5, 0), GetCell(5, 1), GetCell(5, 2) },
                m_PerlinScale = 0.45f,
                m_NeighborPositions = Default8Neighbors(),
                m_Neighbors = new List<int> { T, T, T, T, T, T, T, T }
            };
            rule.m_TilingRules.Add(centerRule);

            AssetDatabase.CreateAsset(rule, path);
            return rule;
        }

        private static RuleTile Create3x3RuleTile(string assetName, string sheetPath)
        {
            string path = $"{GeneratedTilesFolder}/{assetName}.asset";
            if (AssetDatabase.LoadAssetAtPath<RuleTile>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            Dictionary<string, Sprite> s = LoadSpritesByName(sheetPath);
            Sprite GetCell(int r, int c) => GetSpriteOrFallback(s, $"Farm_r{r}c{c}", null);

            RuleTile rule = ScriptableObject.CreateInstance<RuleTile>();
            rule.m_DefaultSprite = GetCell(1, 1);
            rule.m_DefaultColliderType = Tile.ColliderType.None;
            rule.m_TilingRules = new List<RuleTile.TilingRule>();

            const int T = RuleTile.TilingRuleOutput.Neighbor.This;
            const int N = RuleTile.TilingRuleOutput.Neighbor.NotThis;
            const int A = 0;

            AddRule(rule, GetCell(0, 0), new[] { A, N, A, N, T, A, T, A });
            AddRule(rule, GetCell(0, 2), new[] { A, N, A, T, N, A, T, A });
            AddRule(rule, GetCell(2, 0), new[] { A, T, A, N, T, A, N, A });
            AddRule(rule, GetCell(2, 2), new[] { A, T, A, T, N, A, N, A });
            AddRule(rule, GetCell(0, 1), new[] { A, N, A, T, T, A, T, A });
            AddRule(rule, GetCell(2, 1), new[] { A, T, A, T, T, A, N, A });
            AddRule(rule, GetCell(1, 0), new[] { A, T, A, N, T, A, T, A });
            AddRule(rule, GetCell(1, 2), new[] { A, T, A, T, N, A, T, A });
            AddRule(rule, GetCell(1, 1), new[] { A, T, A, T, T, A, T, A });

            AssetDatabase.CreateAsset(rule, path);
            return rule;
        }

        private static void AddRule(RuleTile rule, Sprite sprite, int[] neighbors8)
        {
            if (sprite == null)
            {
                return;
            }
            List<Vector3Int> positions = new List<Vector3Int>();
            List<int> rules = new List<int>();
            List<Vector3Int> all8 = Default8Neighbors();

            for (int i = 0; i < 8; i++)
            {
                if (neighbors8[i] != 0)
                {
                    positions.Add(all8[i]);
                    rules.Add(neighbors8[i]);
                }
            }

            rule.m_TilingRules.Add(new RuleTile.TilingRule
            {
                m_Sprites = new[] { sprite },
                m_NeighborPositions = positions,
                m_Neighbors = rules
            });
        }

        private static List<Vector3Int> Default8Neighbors()
        {
            return new List<Vector3Int>
            {
                new Vector3Int(-1, 1, 0), new Vector3Int(0, 1, 0), new Vector3Int(1, 1, 0),
                new Vector3Int(-1, 0, 0),                           new Vector3Int(1, 0, 0),
                new Vector3Int(-1, -1, 0), new Vector3Int(0, -1, 0), new Vector3Int(1, -1, 0)
            };
        }

        private static TileBase CreateSimpleTile(string tileName, Sprite sprite)
        {
            if (sprite == null)
            {
                return null;
            }

            string path = $"{GeneratedTilesFolder}/{tileName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            bool created = tile == null;
            if (created)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
            }
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.colliderType = Tile.ColliderType.None;

            if (created) AssetDatabase.CreateAsset(tile, path);
            else EditorUtility.SetDirty(tile);
            return tile;
        }

        private static void BuildTilePalettePrefab(
            List<TileBase> terrain,
            List<TileBase> decor,
            List<TileBase> structures,
            List<TileBase> obstacles)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PalettePrefabPath) != null)
            {
                AssetDatabase.DeleteAsset(PalettePrefabPath);
            }

            GameObject root = new GameObject("CuteFantasy_Palette");
            Grid grid = root.AddComponent<Grid>();
            grid.cellSize = Vector3.one;
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            GameObject layerGo = new GameObject("Layer1");
            layerGo.transform.SetParent(root.transform, false);
            Tilemap tm = layerGo.AddComponent<Tilemap>();
            TilemapRenderer tr = layerGo.AddComponent<TilemapRenderer>();
            Material mat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            if (mat != null) tr.sharedMaterial = mat;

            PlacePaletteRow(tm, terrain, 0, 1);
            PlacePaletteRow(tm, structures, -2, 2);
            PlacePaletteRow(tm, decor, -4, 1);
            PlacePaletteRow(tm, obstacles, -7, 3);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PalettePrefabPath);
            Object.DestroyImmediate(root);

            GridPalette palette = ScriptableObject.CreateInstance<GridPalette>();
            palette.name = "Palette Settings";
            palette.cellSizing = GridPalette.CellSizing.Automatic;
            AssetDatabase.AddObjectToAsset(palette, prefab);
            EditorUtility.SetDirty(prefab);
        }

        private static void PlacePaletteRow(Tilemap tm, List<TileBase> tiles, int startY, int spacingX)
        {
            int colsPerRow = spacingX == 1 ? 9 : 6;
            for (int i = 0; i < tiles.Count; i++)
            {
                int col = (i % colsPerRow) * spacingX;
                int rowOffset = (i / colsPerRow) * (spacingX > 1 ? 2 : 1);
                tm.SetTile(new Vector3Int(col, startY - rowOffset, 0), tiles[i]);
            }
        }

        private static void ConfigureSingleSprite(string path, Vector2 pivot)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            ConfigureCommonImporter(importer, SpriteImportMode.Single);
            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void SliceUniformGrid(string path, int cols, int rows, int cellW, int cellH, string prefix, Vector2 pivot)
        {
            List<SpriteRect> rects = new List<SpriteRect>(cols * rows);
            for (int r = 0; r < rows; r++)
            {
                int yBottom = (rows - 1 - r) * cellH;
                for (int c = 0; c < cols; c++)
                {
                    rects.Add(MakeRect($"{prefix}_r{r}c{c}", c * cellW, yBottom, cellW, cellH, pivot));
                }
            }
            SliceCustomRects(path, rects.ToArray());
        }

        private static void SliceCustomRects(string path, SpriteRect[] rects)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            ConfigureCommonImporter(importer, SpriteImportMode.Multiple);

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(rects);
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static SpriteRect MakeRect(string name, float x, float y, float w, float h, Vector2 pivot)
        {
            return new SpriteRect
            {
                name = name,
                spriteID = GUID.Generate(),
                rect = new Rect(x, y, w, h),
                alignment = SpriteAlignment.Custom,
                pivot = pivot
            };
        }

        private static void ConfigureCommonImporter(TextureImporter importer, SpriteImportMode mode)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
        }

        private static Sprite LoadSingleSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Dictionary<string, Sprite> LoadSpritesByName(string path)
        {
            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite sp)
                {
                    map[sp.name] = sp;
                }
            }
            return map;
        }

        private static Sprite GetSpriteOrFallback(Dictionary<string, Sprite> map, string key, Sprite fallback)
        {
            return map != null && map.TryGetValue(key, out Sprite sp) ? sp : fallback;
        }

        private static void AddNonNull(List<TileBase> list, params TileBase[] items)
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] != null) list.Add(items[i]);
            }
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath)?.Replace("\\", "/");
            string name = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }
    }
}
