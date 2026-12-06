using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    public enum ObstacleKind
    {
        GiantTree,
        TallTree,
        Building,
        LargeRock,
        LowObstacle
    }

    /// <summary>
    /// Wraps environment prop sprites (Cute Fantasy Free Oak_Tree/House/Rocks/Fences/Logs/Stumps
    /// or Chibi Forest props) with solid Obstacle collision, TreeOccluder cover raycasting,
    /// DynamicTreeShadow, canopy/roof fade, and Y-depth sorting.
    /// </summary>
    public class ChibiForestObstacle : MonoBehaviour
    {
        [Header("Obstacle Profile")]
        [SerializeField] private ObstacleKind kind = ObstacleKind.TallTree;
        [SerializeField] private Sprite propSprite;
        [SerializeField] private float solidColliderRadius = 0.40f;
        [SerializeField] private Vector2 solidColliderOffset = new Vector2(0f, 0.25f);
        [SerializeField] private Vector2 buildingBoxSize = new Vector2(4.6f, 2.9f);
        [SerializeField] private Vector2 buildingBoxOffset = new Vector2(0f, 1.5f);

        [Header("Cover & Shadow")]
        [SerializeField] private float occluderRadius = 0.85f;
        [SerializeField] private Vector2 occluderOffset = new Vector2(0f, 0.42f);
        [SerializeField] private float shadowLength = 6.8f;
        [SerializeField] private float closeRevealRadius = 3.5f;

        [Header("Canopy / Roof Fade")]
        [SerializeField] private float canopyFadeHalfWidth = 1.35f;
        [SerializeField] private float canopyFadeMinY = 0.05f;
        [SerializeField] private float canopyFadeMaxY = 2.65f;
        [SerializeField] private float canopyUnderAlpha = 0.45f;
        [SerializeField] private float canopyFadeSpeed = 9f;

        private SpriteRenderer _spriteRenderer;
        private Collider2D _solidCollider;
        private CircleCollider2D _occluderCollider;
        private DynamicTreeShadow _dynamicShadow;
        private YDepthSorter _depthSorter;
        private Transform _viewer;
        private float _currentAlpha = 1f;
        private bool _initialized;

        public ObstacleKind Kind => kind;
        public Collider2D SolidCollider => _solidCollider;
        public CircleCollider2D OccluderCollider => _occluderCollider;
        public DynamicTreeShadow DynamicShadow => _dynamicShadow;
        public float OccluderRadius => HasCover ? occluderRadius : solidColliderRadius;
        public bool HasCover => kind == ObstacleKind.GiantTree
            || kind == ObstacleKind.TallTree
            || kind == ObstacleKind.Building
            || kind == ObstacleKind.LargeRock;

        private void Awake()
        {
            EnsureStructure();
        }

        public static ObstacleKind ClassifyFromName(string assetName)
        {
            if (string.IsNullOrEmpty(assetName))
            {
                return ObstacleKind.LowObstacle;
            }

            string lower = assetName.ToLowerInvariant();
            if (lower.Contains("house") || lower.Contains("cabin") || lower.Contains("building"))
            {
                return ObstacleKind.Building;
            }
            if (lower.Contains("oak_tree_small") || lower.Contains("oak_medium") || lower.Contains("small_tree"))
            {
                return ObstacleKind.TallTree;
            }
            if (lower.Contains("oak_tree") || lower.Contains("giant"))
            {
                return ObstacleKind.GiantTree;
            }
            if (lower.Contains("tree") || lower.Contains("larch") || lower.Contains("birch") || lower.Contains("pine"))
            {
                return ObstacleKind.TallTree;
            }
            if (lower.Contains("rock") || lower.Contains("ore") || lower.Contains("crystal") || lower.Contains("boulder"))
            {
                return ObstacleKind.LargeRock;
            }
            return ObstacleKind.LowObstacle;
        }

        public void Configure(Sprite sprite, ObstacleKind obstacleKind, float revealRadius = 3.5f, float treeShadowLength = 6.8f)
        {
            propSprite = sprite;
            kind = obstacleKind;
            closeRevealRadius = revealRadius;

            switch (obstacleKind)
            {
                case ObstacleKind.GiantTree:
                    solidColliderRadius = 0.56f;
                    solidColliderOffset = new Vector2(0f, 0.35f);
                    occluderRadius = 1.22f;
                    occluderOffset = new Vector2(0f, 0.72f);
                    shadowLength = Mathf.Max(treeShadowLength, 8.2f);
                    canopyFadeHalfWidth = 2.05f;
                    canopyFadeMinY = 0.15f;
                    canopyFadeMaxY = 4.45f;
                    break;

                case ObstacleKind.TallTree:
                    solidColliderRadius = 0.38f;
                    solidColliderOffset = new Vector2(0f, 0.24f);
                    occluderRadius = 0.85f;
                    occluderOffset = new Vector2(0f, 0.45f);
                    shadowLength = treeShadowLength;
                    canopyFadeHalfWidth = 1.35f;
                    canopyFadeMinY = 0.05f;
                    canopyFadeMaxY = 2.65f;
                    break;

                case ObstacleKind.Building:
                    buildingBoxSize = new Vector2(4.6f, 2.9f);
                    buildingBoxOffset = new Vector2(0f, 1.50f);
                    occluderRadius = 2.35f;
                    occluderOffset = new Vector2(0f, 1.85f);
                    shadowLength = Mathf.Max(treeShadowLength, 9.5f);
                    canopyFadeHalfWidth = 2.95f;
                    canopyFadeMinY = 2.85f;
                    canopyFadeMaxY = 7.20f;
                    break;

                case ObstacleKind.LargeRock:
                    solidColliderRadius = 0.44f;
                    solidColliderOffset = new Vector2(0f, 0.30f);
                    occluderRadius = 0.62f;
                    occluderOffset = new Vector2(0f, 0.34f);
                    shadowLength = Mathf.Min(treeShadowLength, 4.2f);
                    break;

                default:
                    solidColliderRadius = 0.36f;
                    solidColliderOffset = new Vector2(0f, 0.22f);
                    occluderRadius = 0f;
                    shadowLength = 0f;
                    break;
            }

            _initialized = false;
            EnsureStructure();
        }

        public void SetViewer(Transform viewer)
        {
            _viewer = viewer;
            if (_dynamicShadow != null)
            {
                _dynamicShadow.SetViewer(viewer);
            }
        }

        public void EnsureStructure()
        {
            if (_initialized)
            {
                return;
            }

            gameObject.layer = GameLayers.Obstacle;

            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null)
            {
                _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            if (propSprite != null)
            {
                _spriteRenderer.sprite = propSprite;
            }
            _spriteRenderer.color = Color.white;
            _spriteRenderer.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();

            _depthSorter = GetComponent<YDepthSorter>();
            if (_depthSorter == null)
            {
                _depthSorter = gameObject.AddComponent<YDepthSorter>();
            }
            _depthSorter.Configure(_spriteRenderer, 0f, true);

            ConfigureSolidCollider();

            if (HasCover)
            {
                Transform occluderT = FindOrCreateChild("Occluder");
                occluderT.gameObject.layer = GameLayers.TreeOccluder;
                occluderT.localPosition = new Vector3(occluderOffset.x, occluderOffset.y, 0f);

                _occluderCollider = occluderT.GetComponent<CircleCollider2D>();
                if (_occluderCollider == null)
                {
                    _occluderCollider = occluderT.gameObject.AddComponent<CircleCollider2D>();
                }
                _occluderCollider.radius = occluderRadius;
                _occluderCollider.isTrigger = true;

                Transform shadowT = FindOrCreateChild("DynamicShadow");
                shadowT.localPosition = new Vector3(occluderOffset.x, occluderOffset.y, 0f);
                _dynamicShadow = shadowT.GetComponent<DynamicTreeShadow>();
                if (_dynamicShadow == null)
                {
                    _dynamicShadow = shadowT.gameObject.AddComponent<DynamicTreeShadow>();
                }
                float shadowAlpha = (kind == ObstacleKind.GiantTree || kind == ObstacleKind.Building) ? 0.60f
                    : (kind == ObstacleKind.TallTree ? 0.56f : 0.44f);
                _dynamicShadow.Configure(occluderRadius, shadowLength, closeRevealRadius, shadowAlpha);
                if (_viewer != null)
                {
                    _dynamicShadow.SetViewer(_viewer);
                }
            }
            else
            {
                RemoveChildIfExists("Occluder");
                RemoveChildIfExists("DynamicShadow");
                _occluderCollider = null;
                _dynamicShadow = null;
            }

            _initialized = true;
        }

        private void ConfigureSolidCollider()
        {
            if (kind == ObstacleKind.Building)
            {
                CircleCollider2D oldCircle = GetComponent<CircleCollider2D>();
                if (oldCircle != null)
                {
                    if (Application.isPlaying) Destroy(oldCircle);
                    else DestroyImmediate(oldCircle);
                }

                BoxCollider2D box = GetComponent<BoxCollider2D>();
                if (box == null)
                {
                    box = gameObject.AddComponent<BoxCollider2D>();
                }
                box.size = buildingBoxSize;
                box.offset = buildingBoxOffset;
                box.isTrigger = false;
                _solidCollider = box;
            }
            else
            {
                BoxCollider2D oldBox = GetComponent<BoxCollider2D>();
                if (oldBox != null)
                {
                    if (Application.isPlaying) Destroy(oldBox);
                    else DestroyImmediate(oldBox);
                }

                CircleCollider2D circle = GetComponent<CircleCollider2D>();
                if (circle == null)
                {
                    circle = gameObject.AddComponent<CircleCollider2D>();
                }
                circle.radius = solidColliderRadius;
                circle.offset = solidColliderOffset;
                circle.isTrigger = false;
                _solidCollider = circle;
            }
        }

        private void Update()
        {
            bool supportsFade = kind == ObstacleKind.GiantTree || kind == ObstacleKind.TallTree || kind == ObstacleKind.Building;
            if (!supportsFade || _viewer == null || _spriteRenderer == null)
            {
                return;
            }

            Vector2 delta = (Vector2)_viewer.position - (Vector2)transform.position;
            if (delta.sqrMagnitude > 64f && _currentAlpha >= 0.999f)
            {
                return;
            }

            bool viewerBehindCrown = delta.y > canopyFadeMinY
                && delta.y < canopyFadeMaxY
                && Mathf.Abs(delta.x) < canopyFadeHalfWidth;
            float targetAlpha = viewerBehindCrown ? canopyUnderAlpha : 1f;

            if (!Mathf.Approximately(_currentAlpha, targetAlpha))
            {
                _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, canopyFadeSpeed * Time.deltaTime);
                Color c = _spriteRenderer.color;
                c.a = _currentAlpha;
                _spriteRenderer.color = c;
            }
        }

        private Transform FindOrCreateChild(string childName)
        {
            Transform existing = transform.Find(childName);
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.transform;
        }

        private void RemoveChildIfExists(string childName)
        {
            Transform existing = transform.Find(childName);
            if (existing == null)
            {
                return;
            }

            if (Application.isPlaying) Destroy(existing.gameObject);
            else DestroyImmediate(existing.gameObject);
        }
    }
}
