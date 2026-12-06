using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.Movement;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Top-right MOBA-style minimap baked from the active arena's tilemaps and obstacles.
    /// Displays the player's position, facing arrow, vision radius ring, nearby unopened chests,
    /// and ONLY enemy combatants that are within player vision range and NOT hiding behind/inside cover.
    /// </summary>
    public partial class GameHUD
    {
        private const float MinimapOuterSize = 244f;
        private const float MinimapBorderWidth = 3f;
        private const float MinimapInnerSize = MinimapOuterSize - MinimapBorderWidth * 2f;
        private const int MinimapBakeMaxRes = 192;

        private static readonly Color MinimapFrameColor = new Color(0.95f, 0.78f, 0.30f, 0.80f);
        private static readonly Color MinimapBgColor = new Color(0.05f, 0.08f, 0.06f, 0.92f);
        private static readonly Color MinimapGrassColor = new Color(0.20f, 0.38f, 0.19f, 1f);
        private static readonly Color MinimapCliffColor = new Color(0.32f, 0.45f, 0.26f, 1f);
        private static readonly Color MinimapPathColor = new Color(0.68f, 0.57f, 0.38f, 1f);
        private static readonly Color MinimapFarmColor = new Color(0.46f, 0.32f, 0.18f, 1f);
        private static readonly Color MinimapWaterColor = new Color(0.16f, 0.48f, 0.66f, 1f);
        private static readonly Color MinimapBridgeColor = new Color(0.64f, 0.44f, 0.25f, 1f);
        private static readonly Color MinimapTreeColor = new Color(0.11f, 0.23f, 0.12f, 1f);
        private static readonly Color MinimapBuildingColor = new Color(0.28f, 0.46f, 0.68f, 1f);

        private static readonly Color PlayerDotColor = new Color(0.22f, 0.78f, 1f, 1f);
        private static readonly Color EnemyDotColor = new Color(0.96f, 0.20f, 0.20f, 1f);
        private static readonly Color ChestDotColor = new Color(1f, 0.84f, 0.26f, 0.92f);
        private static readonly Color MinimapAirDropBorderColor = new Color(1f, 0.86f, 0.24f, 1f);
        private static readonly Color MinimapAirDropCoreColor = new Color(0.92f, 0.18f, 0.16f, 1f);
        private static readonly Color MinimapAirDropPulseColor = new Color(1f, 0.84f, 0.22f, 0.85f);
        private static readonly Color VisionFillColor = new Color(0.55f, 0.92f, 1f, 0.09f);
        private static readonly Color VisionRingColor = new Color(0.70f, 0.95f, 1f, 0.42f);

        private RectTransform _minimapPanel;
        private RectTransform _minimapContent;
        private RawImage _minimapTerrainImage;
        private Texture2D _minimapTexture;

        private RectTransform _minimapVisionFill;
        private RectTransform _minimapVisionRing;
        private RectTransform _minimapAirDropPulseRing;
        private Image _minimapAirDropPulseImage;
        private RectTransform _minimapAirDropMarker;
        private RectTransform _minimapPlayerMarker;
        private RectTransform _minimapPlayerArrow;

        private readonly List<RectTransform> _enemyMarkerPool = new List<RectTransform>();
        private readonly List<RectTransform> _chestMarkerPool = new List<RectTransform>();
        private readonly List<RectTransform> _stormEdgeDots = new List<RectTransform>();
        private readonly List<RectTransform> _stormNextDots = new List<RectTransform>();
        private const int MinimapStormDots = 64;
        private static readonly Color StormEdgeDotColor = new Color(0.78f, 0.52f, 1f, 0.95f);
        private static readonly Color StormNextDotColor = new Color(1f, 1f, 1f, 0.85f);

        private Transform _minimapViewer;
        private TopDownMover _minimapViewerMover;
        private Vector2 _minimapArenaSize = new Vector2(192f, 192f);
        private float _minimapVisionRadius = MinimapVisibilityHelper.DefaultVisionRadius;
        private float _minimapCloseRevealRadius = 3.5f;
        private int _visibleEnemyMarkerCount;
        private int _visibleChestMarkerCount;

        public RectTransform MinimapPanelRect => _minimapPanel;
        public Texture2D MinimapTexture => _minimapTexture;
        public int VisibleEnemyMarkerCount => _visibleEnemyMarkerCount;
        public int VisibleChestMarkerCount => _visibleChestMarkerCount;
        public bool IsAirDropMarkerVisible => _minimapAirDropMarker != null && _minimapAirDropMarker.gameObject.activeSelf;
        public float MinimapVisionRadius => _minimapVisionRadius;

        partial void BuildMinimap()
        {
            // Outer top-right frame matching VitalsPanel (top-left) and MatchHeader (top-center)
            _minimapPanel = CreateRect(
                "MinimapPanel",
                _root,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, -24f),
                new Vector2(MinimapOuterSize, MinimapOuterSize)
            );
            AddImage(_minimapPanel.gameObject, MinimapFrameColor);

            RectTransform inner = CreateRect(
                "MinimapInner",
                _minimapPanel,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero
            );
            inner.offsetMin = new Vector2(MinimapBorderWidth, MinimapBorderWidth);
            inner.offsetMax = new Vector2(-MinimapBorderWidth, -MinimapBorderWidth);
            AddImage(inner.gameObject, MinimapBgColor);
            inner.gameObject.AddComponent<RectMask2D>();
            _minimapContent = inner;
            NinjaSkin.AddFrame(_minimapPanel);

            // Baked terrain RawImage
            RectTransform terrainRect = CreateRect("TerrainMap", _minimapContent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(terrainRect);
            _minimapTerrainImage = terrainRect.gameObject.AddComponent<RawImage>();
            _minimapTerrainImage.raycastTarget = false;
            _minimapTerrainImage.color = Color.white;

            // Subtle MOBA vision circle + outline centered on player
            _minimapVisionFill = CreateCircleMarker("VisionFill", _minimapContent, VisionFillColor, 40f, SampleShapeType.Circle);
            _minimapVisionRing = CreateCircleMarker("VisionRing", _minimapContent, VisionRingColor, 40f, SampleShapeType.Ring);

            // Global Air Drop marker (pulsing gold ring + gold-framed red crate icon, visible regardless of fog-of-war)
            _minimapAirDropPulseRing = CreateCircleMarker("AirDropPulseRing", _minimapContent, MinimapAirDropPulseColor, 18f, SampleShapeType.Ring);
            _minimapAirDropPulseImage = _minimapAirDropPulseRing.GetComponent<Image>();
            _minimapAirDropPulseRing.gameObject.SetActive(false);

            _minimapAirDropMarker = CreateCircleMarker("AirDropMarker", _minimapContent, MinimapAirDropBorderColor, 11f, SampleShapeType.Square);
            RectTransform airDropCore = CreateCircleMarker("Core", _minimapAirDropMarker, MinimapAirDropCoreColor, 7f, SampleShapeType.Square);
            airDropCore.anchorMin = new Vector2(0.5f, 0.5f);
            airDropCore.anchorMax = new Vector2(0.5f, 0.5f);
            airDropCore.anchoredPosition = Vector2.zero;
            _minimapAirDropMarker.gameObject.SetActive(false);

            // Player marker (white border + bright cyan center + facing arrow)
            _minimapPlayerMarker = CreateCircleMarker("PlayerMarker", _minimapContent, Color.white, 11f, SampleShapeType.Circle);
            RectTransform playerCore = CreateCircleMarker("Core", _minimapPlayerMarker, PlayerDotColor, 7.5f, SampleShapeType.Circle);
            playerCore.anchorMin = new Vector2(0.5f, 0.5f);
            playerCore.anchorMax = new Vector2(0.5f, 0.5f);
            playerCore.anchoredPosition = Vector2.zero;

            _minimapPlayerArrow = CreateRect("FacingArrow", _minimapPlayerMarker, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));
            RectTransform arrowTip = CreateCircleMarker("Tip", _minimapPlayerArrow, Color.white, 4.5f, SampleShapeType.Circle);
            arrowTip.anchorMin = new Vector2(0.5f, 0.5f);
            arrowTip.anchorMax = new Vector2(0.5f, 0.5f);
            arrowTip.anchoredPosition = new Vector2(0f, 6.5f);

            // North compass pill on top border
            RectTransform northBg = CreateRect("NorthBadge", _minimapPanel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(22f, 18f));
            AddImage(northBg.gameObject, new Color(0.06f, 0.08f, 0.07f, 0.92f));
            Text northLabel = CreateText("N", northBg, "N", 12, new Color(0.96f, 0.84f, 0.36f, 1f), TextAnchor.MiddleCenter);
            northLabel.fontStyle = FontStyle.Bold;
            Stretch(northLabel.rectTransform);
        }

        public void ConfigureMinimap(
            Transform viewer,
            Vector2 arenaSize,
            float closeRevealRadius,
            TilemapObstacleConverter tilemapArena = null,
            BasicArenaBuilder basicArena = null,
            float visionRadius = MinimapVisibilityHelper.DefaultVisionRadius)
        {
            _minimapViewer = viewer;
            _minimapViewerMover = viewer != null ? viewer.GetComponent<TopDownMover>() : null;
            _minimapArenaSize = new Vector2(Mathf.Max(10f, arenaSize.x), Mathf.Max(10f, arenaSize.y));
            _minimapCloseRevealRadius = Mathf.Max(0.5f, closeRevealRadius);
            _minimapVisionRadius = Mathf.Max(4f, visionRadius);

            BakeMinimapTexture(tilemapArena, basicArena);
            RefreshMinimapVisuals();
        }

        partial void UpdateMinimap()
        {
            RefreshMinimapVisuals();
        }

        partial void CleanupMinimap()
        {
            ReleaseMinimapTexture();
        }

        private void ReleaseMinimapTexture()
        {
            if (_minimapTexture != null)
            {
                if (Application.isPlaying) Destroy(_minimapTexture);
                else DestroyImmediate(_minimapTexture);
                _minimapTexture = null;
            }
        }

        /// <summary>
        /// Updates player position, vision ring, visible enemy markers, and nearby chest markers.
        /// Public for deterministic EditMode tests.
        /// </summary>
        public void RefreshMinimapVisuals()
        {
            if (_minimapContent == null)
            {
                return;
            }

            if (_minimapViewer == null)
            {
                if (_minimapPlayerMarker != null) _minimapPlayerMarker.gameObject.SetActive(false);
                if (_minimapVisionFill != null) _minimapVisionFill.gameObject.SetActive(false);
                if (_minimapVisionRing != null) _minimapVisionRing.gameObject.SetActive(false);
                if (_minimapAirDropMarker != null) _minimapAirDropMarker.gameObject.SetActive(false);
                if (_minimapAirDropPulseRing != null) _minimapAirDropPulseRing.gameObject.SetActive(false);
                HideMarkersFrom(_enemyMarkerPool, 0);
                HideMarkersFrom(_chestMarkerPool, 0);
                _visibleEnemyMarkerCount = 0;
                _visibleChestMarkerCount = 0;
                return;
            }

            Vector2 viewerPos = _minimapViewer.position;
            Vector2 playerLocal = WorldToMinimapLocal(viewerPos);

            // 1. Update vision radius circle & ring scaled accurately to the arena size
            float diameterX = (_minimapVisionRadius * 2f / _minimapArenaSize.x) * MinimapInnerSize;
            float diameterY = (_minimapVisionRadius * 2f / _minimapArenaSize.y) * MinimapInnerSize;
            Vector2 visionSize = new Vector2(diameterX, diameterY);

            if (_minimapVisionFill != null)
            {
                _minimapVisionFill.gameObject.SetActive(true);
                _minimapVisionFill.anchoredPosition = playerLocal;
                _minimapVisionFill.sizeDelta = visionSize;
            }
            if (_minimapVisionRing != null)
            {
                _minimapVisionRing.gameObject.SetActive(true);
                _minimapVisionRing.anchoredPosition = playerLocal;
                _minimapVisionRing.sizeDelta = visionSize;
            }

            RefreshMinimapStorm();
            RefreshMinimapAirDrop();

            // 2. Nearby unopened chest markers (shown only within vision radius)
            int chestIdx = 0;
            IReadOnlyList<LootChest> chests = LootChest.All;
            for (int i = 0; i < chests.Count; i++)
            {
                LootChest chest = chests[i];
                if (chest == null) continue;
                Vector2 chestPos = chest.transform.position;
                if (!MinimapVisibilityHelper.IsChestVisibleOnMinimap(viewerPos, chestPos, chest.IsOpen, _minimapVisionRadius))
                {
                    continue;
                }

                RectTransform marker = GetOrCreatePooledMarker(_chestMarkerPool, chestIdx, "ChestDot", ChestDotColor, 5f, SampleShapeType.Square);
                marker.anchoredPosition = WorldToMinimapLocal(chestPos);
                chestIdx++;
            }
            HideMarkersFrom(_chestMarkerPool, chestIdx);
            _visibleChestMarkerCount = chestIdx;

            // 3. Enemy / Bot markers (strict MOBA fog-of-war + cover rule)
            int enemyIdx = 0;
            MatchController match = MatchController.Instance;
            if (match != null && match.Combatants != null)
            {
                IReadOnlyList<HealthSystem> combatants = match.Combatants;
                for (int i = 0; i < combatants.Count; i++)
                {
                    HealthSystem combatant = combatants[i];
                    if (combatant == null || combatant.transform == _minimapViewer)
                    {
                        continue;
                    }

                    CoverVisibilityTarget coverTarget = combatant.GetComponent<CoverVisibilityTarget>();
                    Vector2 enemyPos = combatant.transform.position;
                    if (!MinimapVisibilityHelper.IsEnemyVisibleOnMinimap(
                        viewerPos,
                        enemyPos,
                        combatant.IsDead,
                        coverTarget,
                        _minimapVisionRadius,
                        _minimapCloseRevealRadius))
                    {
                        continue;
                    }

                    RectTransform marker = GetOrCreatePooledMarker(_enemyMarkerPool, enemyIdx, "EnemyDot", EnemyDotColor, 8.5f, SampleShapeType.Circle);
                    marker.anchoredPosition = WorldToMinimapLocal(enemyPos);
                    enemyIdx++;
                }
            }
            HideMarkersFrom(_enemyMarkerPool, enemyIdx);
            _visibleEnemyMarkerCount = enemyIdx;

            // 4. Player marker on top of everything
            if (_minimapPlayerMarker != null)
            {
                _minimapPlayerMarker.gameObject.SetActive(true);
                _minimapPlayerMarker.anchoredPosition = playerLocal;
                _minimapPlayerMarker.SetAsLastSibling();

                if (_minimapPlayerArrow != null)
                {
                    Vector2 aim = _minimapViewerMover != null && _minimapViewerMover.AimDirection.sqrMagnitude > 0.01f
                        ? _minimapViewerMover.AimDirection
                        : Vector2.up;
                    float angleDeg = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f;
                    _minimapPlayerArrow.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                }
            }
        }

        /// <summary>Global pulsing Air Drop marker on the minimap while a drop is descending or unopened.</summary>
        private void RefreshMinimapAirDrop()
        {
            if (_minimapAirDropMarker == null || _minimapAirDropPulseRing == null)
            {
                return;
            }

            AirDropCrate activeDrop = AirDropManager.Instance != null ? AirDropManager.Instance.ActiveDrop : null;
            if (activeDrop == null)
            {
                var allDrops = AirDropCrate.All;
                for (int i = 0; i < allDrops.Count; i++)
                {
                    if (allDrops[i] != null && !allDrops[i].IsOpen)
                    {
                        activeDrop = allDrops[i];
                        break;
                    }
                }
            }

            bool show = activeDrop != null && !activeDrop.IsOpen;
            if (_minimapAirDropMarker.gameObject.activeSelf != show)
            {
                _minimapAirDropMarker.gameObject.SetActive(show);
            }
            if (_minimapAirDropPulseRing.gameObject.activeSelf != show)
            {
                _minimapAirDropPulseRing.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            Vector2 local = WorldToMinimapLocal(activeDrop.transform.position);
            _minimapAirDropMarker.anchoredPosition = local;
            _minimapAirDropMarker.SetAsLastSibling();

            _minimapAirDropPulseRing.anchoredPosition = local;
            float cycle = Application.isPlaying ? Mathf.Repeat(Time.unscaledTime * 0.9f, 1f) : 0.45f;
            float ringSize = Mathf.Lerp(12f, 30f, cycle);
            _minimapAirDropPulseRing.sizeDelta = new Vector2(ringSize, ringSize);
            if (_minimapAirDropPulseImage != null)
            {
                Color c = MinimapAirDropPulseColor;
                c.a = (1f - cycle) * 0.9f;
                _minimapAirDropPulseImage.color = c;
            }
        }

        /// <summary>Dotted rings for the storm: purple = current edge, white = next circle.</summary>
        private void RefreshMinimapStorm()
        {
            StormZone storm = StormZone.Instance;
            bool running = storm != null && storm.IsRunning;
            int used = running && storm.Radius > 0.01f
                ? PlaceDottedCircle(_stormEdgeDots, "StormEdgeDot", StormEdgeDotColor, storm.Center, storm.Radius)
                : 0;
            HideMarkersFrom(_stormEdgeDots, used);
            used = running && !storm.IsFinished && storm.NextRadius > 0.01f
                ? PlaceDottedCircle(_stormNextDots, "StormNextDot", StormNextDotColor, storm.NextCenter, storm.NextRadius)
                : 0;
            HideMarkersFrom(_stormNextDots, used);
        }

        private int PlaceDottedCircle(List<RectTransform> pool, string prefix, Color color, Vector2 center, float radius)
        {
            for (int i = 0; i < MinimapStormDots; i++)
            {
                float a = i * Mathf.PI * 2f / MinimapStormDots;
                Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                GetOrCreatePooledMarker(pool, i, prefix, color, 3f, SampleShapeType.Square).anchoredPosition = WorldToMinimapLocal(p);
            }
            return MinimapStormDots;
        }

        private Vector2 WorldToMinimapLocal(Vector2 worldPos)
        {
            Vector2 uv = MinimapVisibilityHelper.WorldToNormalized(worldPos, _minimapArenaSize);
            return new Vector2(
                (uv.x - 0.5f) * MinimapInnerSize,
                (uv.y - 0.5f) * MinimapInnerSize
            );
        }

        private RectTransform GetOrCreatePooledMarker(
            List<RectTransform> pool,
            int index,
            string prefix,
            Color color,
            float size,
            SampleShapeType shape)
        {
            while (pool.Count <= index)
            {
                RectTransform m = CreateCircleMarker($"{prefix}_{pool.Count}", _minimapContent, color, size, shape);
                pool.Add(m);
            }
            RectTransform marker = pool[index];
            if (!marker.gameObject.activeSelf)
            {
                marker.gameObject.SetActive(true);
            }
            return marker;
        }

        private static void HideMarkersFrom(List<RectTransform> pool, int startIndex)
        {
            for (int i = startIndex; i < pool.Count; i++)
            {
                if (pool[i] != null && pool[i].gameObject.activeSelf)
                {
                    pool[i].gameObject.SetActive(false);
                }
            }
        }

        private static RectTransform CreateCircleMarker(string name, Transform parent, Color color, float size, SampleShapeType shape)
        {
            RectTransform rect = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            Image img = AddImage(rect.gameObject, color);
            img.sprite = SampleSpriteFactory.GetSprite(shape);
            return rect;
        }

        // ---------------------------------------------------------------- Terrain Baking

        private void BakeMinimapTexture(TilemapObstacleConverter tilemapArena, BasicArenaBuilder basicArena)
        {
            ReleaseMinimapTexture();

            int texW = Mathf.Clamp(Mathf.RoundToInt(_minimapArenaSize.x), 64, MinimapBakeMaxRes);
            int texH = Mathf.Clamp(Mathf.RoundToInt(_minimapArenaSize.y), 64, MinimapBakeMaxRes);
            _minimapTexture = new Texture2D(texW, texH, TextureFormat.RGBA32, false)
            {
                name = "MinimapTerrainTexture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color32[] pixels = new Color32[texW * texH];
            Color32 grassCol = MinimapGrassColor;
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = grassCol;
            }

            if (tilemapArena != null)
            {
                BakeFromTilemapArena(pixels, texW, texH, tilemapArena);
            }
            else if (basicArena != null)
            {
                BakeFromBasicArena(pixels, texW, texH, basicArena);
            }

            _minimapTexture.SetPixels32(pixels);
            _minimapTexture.Apply(false, false);

            if (_minimapTerrainImage != null)
            {
                _minimapTerrainImage.texture = _minimapTexture;
            }
        }

        private void BakeFromTilemapArena(Color32[] pixels, int texW, int texH, TilemapObstacleConverter arena)
        {
            Tilemap cliff = arena.CliffTilemap;
            Tilemap path = arena.PathTilemap;
            Tilemap farm = arena.FarmTilemap;
            Tilemap water = arena.WaterTilemap;
            Tilemap waterVis = arena.WaterVisualTilemap;
            Tilemap bridge = arena.BridgeTilemap;

            Color32 cliffCol = MinimapCliffColor;
            Color32 pathCol = MinimapPathColor;
            Color32 farmCol = MinimapFarmColor;
            Color32 waterCol = MinimapWaterColor;
            Color32 bridgeCol = MinimapBridgeColor;

            float halfW = _minimapArenaSize.x * 0.5f;
            float halfH = _minimapArenaSize.y * 0.5f;

            for (int py = 0; py < texH; py++)
            {
                float wy = ((py + 0.5f) / texH) * _minimapArenaSize.y - halfH;
                int cy = Mathf.FloorToInt(wy);
                int rowOffset = py * texW;

                for (int px = 0; px < texW; px++)
                {
                    float wx = ((px + 0.5f) / texW) * _minimapArenaSize.x - halfW;
                    Vector3Int cell = new Vector3Int(Mathf.FloorToInt(wx), cy, 0);

                    if (bridge != null && bridge.HasTile(cell))
                    {
                        pixels[rowOffset + px] = bridgeCol;
                    }
                    else if ((water != null && water.HasTile(cell)) || (waterVis != null && waterVis.HasTile(cell)))
                    {
                        pixels[rowOffset + px] = waterCol;
                    }
                    else if (farm != null && farm.HasTile(cell))
                    {
                        pixels[rowOffset + px] = farmCol;
                    }
                    else if (path != null && path.HasTile(cell))
                    {
                        pixels[rowOffset + px] = pathCol;
                    }
                    else if (cliff != null && cliff.HasTile(cell))
                    {
                        pixels[rowOffset + px] = cliffCol;
                    }
                }
            }

            // Stamp trees & buildings onto the terrain texture so forests and villages read cleanly
            IReadOnlyList<ChibiForestObstacle> obstacles = arena.Obstacles;
            Color32 treeCol = MinimapTreeColor;
            Color32 buildingCol = MinimapBuildingColor;
            for (int i = 0; i < obstacles.Count; i++)
            {
                ChibiForestObstacle obs = obstacles[i];
                if (obs == null) continue;
                if (obs.Kind == ObstacleKind.Building)
                {
                    StampDisk(pixels, texW, texH, obs.transform.position, 2.5f, buildingCol);
                }
                else if (obs.Kind == ObstacleKind.GiantTree)
                {
                    StampDisk(pixels, texW, texH, obs.transform.position, 1.35f, treeCol);
                }
                else if (obs.Kind == ObstacleKind.TallTree)
                {
                    StampDisk(pixels, texW, texH, obs.transform.position, 0.9f, treeCol);
                }
            }
        }

        private void BakeFromBasicArena(Color32[] pixels, int texW, int texH, BasicArenaBuilder arena)
        {
            StampDisk(pixels, texW, texH, Vector2.zero, arena.CornucopiaRadius, MinimapPathColor);
            IReadOnlyList<TreeCover> trees = arena.Trees;
            Color32 treeCol = MinimapTreeColor;
            for (int i = 0; i < trees.Count; i++)
            {
                if (trees[i] != null)
                {
                    StampDisk(pixels, texW, texH, trees[i].transform.position, 1.2f, treeCol);
                }
            }
        }

        private void StampDisk(Color32[] pixels, int texW, int texH, Vector2 worldPos, float worldRadius, Color32 color)
        {
            Vector2 uv = MinimapVisibilityHelper.WorldToNormalized(worldPos, _minimapArenaSize);
            int cx = Mathf.RoundToInt(uv.x * (texW - 1));
            int cy = Mathf.RoundToInt(uv.y * (texH - 1));
            int rx = Mathf.Max(1, Mathf.RoundToInt((worldRadius / _minimapArenaSize.x) * texW));
            int ry = Mathf.Max(1, Mathf.RoundToInt((worldRadius / _minimapArenaSize.y) * texH));

            for (int dy = -ry; dy <= ry; dy++)
            {
                int py = cy + dy;
                if (py < 0 || py >= texH) continue;
                float ny = dy / (float)ry;

                for (int dx = -rx; dx <= rx; dx++)
                {
                    int px = cx + dx;
                    if (px < 0 || px >= texW) continue;
                    float nx = dx / (float)rx;
                    if (nx * nx + ny * ny <= 1f)
                    {
                        pixels[py * texW + px] = color;
                    }
                }
            }
        }
    }
}
