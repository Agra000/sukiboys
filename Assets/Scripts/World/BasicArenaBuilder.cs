using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Builds the basic forest ground, Cornucopia center marker, and 4 solid perimeter border walls.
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

        [Header("Palette (Sample Geometric Colors)")]
        [SerializeField] private Color groundColor = new Color(0.24f, 0.44f, 0.22f, 1f);
        [SerializeField] private Color patchDarkColor = new Color(0.20f, 0.38f, 0.19f, 1f);
        [SerializeField] private Color patchLightColor = new Color(0.29f, 0.50f, 0.25f, 1f);
        [SerializeField] private Color cornucopiaColor = new Color(0.47f, 0.41f, 0.29f, 1f);
        [SerializeField] private Color borderColor = new Color(0.11f, 0.15f, 0.12f, 1f);

        private bool _built;

        public Vector2 ArenaSize => new Vector2(mapWidth, mapHeight);
        public float BorderThickness => borderThickness;

        private void Awake()
        {
            BuildArena();
        }

        public void BuildArena()
        {
            if (_built)
            {
                return;
            }

            ClearPreviousChildren();
            CreateGround();
            CreateGrassPatches();
            CreateCornucopiaMarker();
            CreateSolidBorders();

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
    }
}
