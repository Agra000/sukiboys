using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    public enum ObstacleKind
    {
        TallTree,
        LargeRock,
        LowObstacle
    }

    /// <summary>
    /// Wraps a Chibi Forest prop sprite (Tree A/B, Larch, Silver Birch, Rock A/B, Stump, Fallen Log, Shrub)
    /// with solid Obstacle collision, TreeOccluder cover raycasting, DynamicTreeShadow, canopy fade, and Y-depth sorting.
    /// </summary>
    public class ChibiForestObstacle : MonoBehaviour
    {
        [Header("Obstacle Profile")]
        [SerializeField] private ObstacleKind kind = ObstacleKind.TallTree;
        [SerializeField] private Sprite propSprite;
        [SerializeField] private float solidColliderRadius = 0.40f;
        [SerializeField] private Vector2 solidColliderOffset = new Vector2(0f, 0.25f);

        [Header("Cover & Shadow (TallTree / LargeRock)")]
        [SerializeField] private float occluderRadius = 0.85f;
        [SerializeField] private Vector2 occluderOffset = new Vector2(0f, 0.42f);
        [SerializeField] private float shadowLength = 6.8f;
        [SerializeField] private float closeRevealRadius = 3.5f;

        [Header("Canopy Fade (TallTree)")]
        [SerializeField] private float canopyFadeHalfWidth = 1.35f;
        [SerializeField] private float canopyFadeHeight = 2.65f;
        [SerializeField] private float canopyUnderAlpha = 0.45f;
        [SerializeField] private float canopyFadeSpeed = 9f;

        private SpriteRenderer _spriteRenderer;
        private CircleCollider2D _solidCollider;
        private CircleCollider2D _occluderCollider;
        private DynamicTreeShadow _dynamicShadow;
        private YDepthSorter _depthSorter;
        private Transform _viewer;
        private float _currentAlpha = 1f;
        private bool _initialized;

        public ObstacleKind Kind => kind;
        public CircleCollider2D SolidCollider => _solidCollider;
        public CircleCollider2D OccluderCollider => _occluderCollider;
        public DynamicTreeShadow DynamicShadow => _dynamicShadow;
        public float OccluderRadius => HasCover ? occluderRadius : solidColliderRadius;
        public bool HasCover => kind == ObstacleKind.TallTree || kind == ObstacleKind.LargeRock;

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
            if (lower.Contains("tree") || lower.Contains("larch") || lower.Contains("birch") || lower.Contains("pine"))
            {
                return ObstacleKind.TallTree;
            }
            if (lower.Contains("rock"))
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
                case ObstacleKind.TallTree:
                    solidColliderRadius = 0.38f;
                    solidColliderOffset = new Vector2(0f, 0.24f);
                    occluderRadius = 0.85f;
                    occluderOffset = new Vector2(0f, 0.45f);
                    shadowLength = treeShadowLength;
                    canopyFadeHalfWidth = 1.35f;
                    canopyFadeHeight = 2.65f;
                    break;

                case ObstacleKind.LargeRock:
                    solidColliderRadius = 0.46f;
                    solidColliderOffset = new Vector2(0f, 0.32f);
                    occluderRadius = 0.62f;
                    occluderOffset = new Vector2(0f, 0.36f);
                    shadowLength = Mathf.Min(treeShadowLength, 4.4f);
                    break;

                default:
                    solidColliderRadius = 0.38f;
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

            // Root solid physics collider on Obstacle layer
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

            _solidCollider = GetComponent<CircleCollider2D>();
            if (_solidCollider == null)
            {
                _solidCollider = gameObject.AddComponent<CircleCollider2D>();
            }
            _solidCollider.radius = solidColliderRadius;
            _solidCollider.offset = solidColliderOffset;
            _solidCollider.isTrigger = false;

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
                _dynamicShadow.Configure(occluderRadius, shadowLength, closeRevealRadius, kind == ObstacleKind.TallTree ? 0.56f : 0.44f);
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

        private void Update()
        {
            if (kind != ObstacleKind.TallTree || _viewer == null || _spriteRenderer == null)
            {
                return;
            }

            Vector2 delta = (Vector2)_viewer.position - (Vector2)transform.position;
            bool viewerBehindCrown = delta.y > 0.05f && delta.y < canopyFadeHeight && Mathf.Abs(delta.x) < canopyFadeHalfWidth;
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

            if (Application.isPlaying)
            {
                Destroy(existing.gameObject);
            }
            else
            {
                DestroyImmediate(existing.gameObject);
            }
        }
    }
}
