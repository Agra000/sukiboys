using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Forest tree sample object: solid trunk collider, Line-of-Sight occluder trigger,
    /// dual-layer canopy (fades semi-transparent when the player steps underneath), and dynamic shadow.
    /// </summary>
    public class TreeCover : MonoBehaviour
    {
        [Header("Dimensions")]
        [SerializeField] private float trunkRadius = 0.44f;
        [SerializeField] private float occluderRadius = 0.90f;
        [SerializeField] private float canopyRadius = 1.25f;
        [SerializeField] private float canopyFadeDistance = 1.65f;
        [SerializeField] private float canopyUnderAlpha = 0.42f;
        [SerializeField] private float canopyFadeSpeed = 9f;

        [Header("Sample Palette")]
        [SerializeField] private Color trunkColor = new Color(0.36f, 0.23f, 0.13f, 1f);
        [SerializeField] private Color canopyBaseColor = new Color(0.11f, 0.34f, 0.14f, 1f);
        [SerializeField] private Color canopyTopColor = new Color(0.17f, 0.46f, 0.19f, 1f);

        private SpriteRenderer _canopyBaseRenderer;
        private SpriteRenderer _canopyTopRenderer;
        private DynamicTreeShadow _dynamicShadow;
        private CircleCollider2D _occluderCollider;
        private Transform _viewer;
        private float _currentCanopyAlpha = 1f;
        private bool _initialized;

        public CircleCollider2D OccluderCollider => _occluderCollider;
        public DynamicTreeShadow DynamicShadow => _dynamicShadow;
        public float OccluderRadius => occluderRadius;

        private void Awake()
        {
            EnsureTreeStructure();
        }

        public void Configure(float scaleMultiplier, float shadowLength, float closeRevealRadius)
        {
            trunkRadius = 0.44f * scaleMultiplier;
            occluderRadius = 0.90f * scaleMultiplier;
            canopyRadius = 1.25f * scaleMultiplier;
            canopyFadeDistance = canopyRadius * 1.32f;

            _initialized = false;
            EnsureTreeStructure();

            if (_dynamicShadow != null)
            {
                _dynamicShadow.Configure(occluderRadius, shadowLength, closeRevealRadius);
            }
        }

        public void SetViewer(Transform viewer)
        {
            _viewer = viewer;
            if (_dynamicShadow != null)
            {
                _dynamicShadow.SetViewer(viewer);
            }
        }

        public void EnsureTreeStructure()
        {
            if (_initialized)
            {
                return;
            }

            // Root acts as solid trunk obstacle
            gameObject.layer = GameLayers.Obstacle;
            CircleCollider2D trunkCol = GetComponent<CircleCollider2D>();
            if (trunkCol == null)
            {
                trunkCol = gameObject.AddComponent<CircleCollider2D>();
            }
            trunkCol.radius = trunkRadius;
            trunkCol.isTrigger = false;

            // Trunk visual
            Transform trunkVisual = FindOrCreateChild("TrunkVisual");
            trunkVisual.localPosition = Vector3.zero;
            trunkVisual.localScale = new Vector3(trunkRadius * 2.1f, trunkRadius * 2.1f, 1f);
            SampleSpriteFactory.ConfigureRenderer(
                trunkVisual.gameObject,
                SampleShapeType.Circle,
                trunkColor,
                SortingOrders.TreeTrunk
            );

            // Line-of-Sight Occluder (trigger collider on TreeOccluder layer)
            Transform occluderT = FindOrCreateChild("Occluder");
            occluderT.gameObject.layer = GameLayers.TreeOccluder;
            occluderT.localPosition = Vector3.zero;
            _occluderCollider = occluderT.GetComponent<CircleCollider2D>();
            if (_occluderCollider == null)
            {
                _occluderCollider = occluderT.gameObject.AddComponent<CircleCollider2D>();
            }
            _occluderCollider.radius = occluderRadius;
            _occluderCollider.isTrigger = true;

            // Dynamic shadow cast behind tree relative to viewer
            Transform shadowT = FindOrCreateChild("DynamicShadow");
            shadowT.localPosition = Vector3.zero;
            _dynamicShadow = shadowT.GetComponent<DynamicTreeShadow>();
            if (_dynamicShadow == null)
            {
                _dynamicShadow = shadowT.gameObject.AddComponent<DynamicTreeShadow>();
            }
            _dynamicShadow.EnsureMeshSetup();
            if (_viewer != null)
            {
                _dynamicShadow.SetViewer(_viewer);
            }

            // Canopy base circle
            Transform canopyBaseT = FindOrCreateChild("CanopyBase");
            canopyBaseT.localPosition = new Vector3(0f, 0.12f, 0f);
            canopyBaseT.localScale = new Vector3(canopyRadius * 2f, canopyRadius * 2f, 1f);
            _canopyBaseRenderer = SampleSpriteFactory.ConfigureRenderer(
                canopyBaseT.gameObject,
                SampleShapeType.Circle,
                canopyBaseColor,
                SortingOrders.CanopyBase
            );

            // Canopy highlight circle
            Transform canopyTopT = FindOrCreateChild("CanopyTop");
            canopyTopT.localPosition = new Vector3(-0.14f, 0.24f, 0f);
            canopyTopT.localScale = new Vector3(canopyRadius * 1.42f, canopyRadius * 1.42f, 1f);
            _canopyTopRenderer = SampleSpriteFactory.ConfigureRenderer(
                canopyTopT.gameObject,
                SampleShapeType.Circle,
                canopyTopColor,
                SortingOrders.CanopyHighlight
            );

            _initialized = true;
        }

        private void Update()
        {
            if (_viewer == null || _canopyBaseRenderer == null || _canopyTopRenderer == null)
            {
                return;
            }

            float dist = Vector2.Distance(_viewer.position, transform.position);
            float targetAlpha = dist <= canopyFadeDistance ? canopyUnderAlpha : 1f;
            if (!Mathf.Approximately(_currentCanopyAlpha, targetAlpha))
            {
                _currentCanopyAlpha = Mathf.MoveTowards(_currentCanopyAlpha, targetAlpha, canopyFadeSpeed * Time.deltaTime);
                ApplyCanopyAlpha(_currentCanopyAlpha);
            }
        }

        private void ApplyCanopyAlpha(float alpha)
        {
            Color baseC = canopyBaseColor;
            baseC.a = alpha;
            _canopyBaseRenderer.color = baseC;

            Color topC = canopyTopColor;
            topC.a = alpha;
            _canopyTopRenderer.color = topC;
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
    }
}
