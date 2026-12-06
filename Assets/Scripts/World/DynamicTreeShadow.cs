using Sukiboys.Core;
using Sukiboys.Movement;
using Sukiboys.Player;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Renders a dynamic 2D shadow cone behind an obstacle relative to the viewer (Player) position.
    /// Shadows only render when the obstacle lies on the cardinal side (Up, Down, Left, Right) the player
    /// is currently looking toward, preventing visual clutter from all-around shadows.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class DynamicTreeShadow : MonoBehaviour
    {
        [SerializeField] private float occluderRadius = 0.85f;
        [SerializeField] private float maxShadowLength = 7.0f;
        [SerializeField] private float closeRevealRadius = 3.5f;
        [SerializeField] private float maxAlpha = 0.58f;
        [SerializeField] private float minAlphaNear = 0.14f;
        [SerializeField] private float maxActiveDistance = 26f;
        [SerializeField] private bool requireViewerLooking = true;
        [SerializeField] private float lookFadeSpeed = 10f;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _mesh;
        private Transform _viewer;
        private BoyCharacterAnimator _viewerAnimator;
        private TopDownMover _viewerMover;
        private float _lookVisibility;
        private bool _hasUpdatedLook;

        private readonly Vector3[] _vertices = new Vector3[4];
        private readonly Color[] _colors = new Color[4];
        private static readonly int[] Triangles = { 0, 2, 1, 0, 3, 2 };

        public Mesh ShadowMesh => _mesh;
        public bool IsShadowVisible => _meshRenderer != null && _meshRenderer.enabled;
        public float LookVisibility => _lookVisibility;
        public bool RequireViewerLooking
        {
            get => requireViewerLooking;
            set => requireViewerLooking = value;
        }

        private void Awake()
        {
            EnsureMeshSetup();
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_mesh);
                }
                else
                {
                    DestroyImmediate(_mesh);
                }
            }
        }

        public void Configure(float radius, float shadowLength, float revealRadius, float shadowMaxAlpha = 0.58f)
        {
            occluderRadius = radius;
            maxShadowLength = shadowLength;
            closeRevealRadius = revealRadius;
            maxAlpha = shadowMaxAlpha;
            EnsureMeshSetup();
        }

        public void SetViewer(Transform viewer)
        {
            _viewer = viewer;
            _viewerAnimator = viewer != null ? viewer.GetComponent<BoyCharacterAnimator>() : null;
            _viewerMover = viewer != null ? viewer.GetComponent<TopDownMover>() : null;
            _hasUpdatedLook = false;
        }

        /// <summary>
        /// Returns true when this obstacle sits on the same cardinal side (Up, Down, Left, Right)
        /// relative to viewerWorldPos as viewerLookDir.
        /// </summary>
        public bool IsOnViewerLookSide(Vector2 viewerWorldPos, Vector2 viewerLookDir)
        {
            if (viewerLookDir.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            Vector2 fromViewer = (Vector2)transform.position - viewerWorldPos;
            if (fromViewer.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            Vector2 lookSide = BoyCharacterAnimator.SnapToCardinal(viewerLookDir);
            Vector2 objectSide = BoyCharacterAnimator.SnapToCardinal(fromViewer);
            return objectSide == lookSide;
        }

        public void EnsureMeshSetup()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }
            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
            }
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "DynamicTreeShadowMesh" };
                _mesh.MarkDynamic();
                _mesh.vertices = _vertices;
                _mesh.triangles = Triangles;
                _mesh.colors = _colors;
                _meshFilter.sharedMesh = _mesh;
            }

            _meshRenderer.sharedMaterial = SampleSpriteFactory.GetDefaultSpriteMaterial();
            _meshRenderer.sortingOrder = SortingOrders.TreeShadow;
            _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
        }

        private Vector2 ResolveViewerLookDirection()
        {
            if (_viewerAnimator != null)
            {
                return _viewerAnimator.LastFacing;
            }
            if (_viewerMover != null && _viewerMover.AimDirection.sqrMagnitude > 0.0001f)
            {
                return BoyCharacterAnimator.SnapToCardinal(_viewerMover.AimDirection);
            }
            return Vector2.zero;
        }

        private void LateUpdate()
        {
            if (_viewer == null)
            {
                return;
            }

            Vector2 viewerPos = _viewer.position;
            Vector2 delta = (Vector2)transform.position - viewerPos;
            float maxDistSq = maxActiveDistance * maxActiveDistance;
            if (delta.sqrMagnitude > maxDistSq)
            {
                if (_meshRenderer != null && _meshRenderer.enabled)
                {
                    _lookVisibility = 0f;
                    _hasUpdatedLook = true;
                    _meshRenderer.enabled = false;
                }
                return;
            }

            UpdateShadowGeometry(viewerPos, ResolveViewerLookDirection(), Time.deltaTime);
        }

        /// <summary>
        /// Updates the procedural shadow quad extending behind this tree away from viewerWorldPos
        /// without applying a directional look filter. Public for deterministic unit testing.
        /// </summary>
        public void UpdateShadowGeometry(Vector2 viewerWorldPos)
        {
            UpdateShadowGeometry(viewerWorldPos, Vector2.zero, 0f);
        }

        /// <summary>
        /// Updates the procedural shadow quad extending behind this obstacle away from viewerWorldPos,
        /// rendering only when the viewer is looking toward this obstacle's cardinal side (4-way vision).
        /// Pass deltaTime <= 0 to snap visibility immediately (for deterministic tests).
        /// </summary>
        public void UpdateShadowGeometry(Vector2 viewerWorldPos, Vector2 viewerLookDir, float deltaTime = 0f)
        {
            EnsureMeshSetup();

            Vector2 treePos = transform.position;
            Vector2 fromViewer = treePos - viewerWorldPos;
            float dist = fromViewer.magnitude;

            if (dist > maxActiveDistance)
            {
                _lookVisibility = 0f;
                _hasUpdatedLook = true;
                _meshRenderer.enabled = false;
                return;
            }

            bool isLookedAt = !requireViewerLooking || IsOnViewerLookSide(viewerWorldPos, viewerLookDir);
            float targetVisibility = isLookedAt ? 1f : 0f;

            if (!_hasUpdatedLook || deltaTime <= 0f || lookFadeSpeed <= 0f)
            {
                _lookVisibility = targetVisibility;
                _hasUpdatedLook = true;
            }
            else
            {
                _lookVisibility = Mathf.MoveTowards(_lookVisibility, targetVisibility, lookFadeSpeed * deltaTime);
            }

            if (_lookVisibility <= 0.001f)
            {
                _meshRenderer.enabled = false;
                return;
            }

            _meshRenderer.enabled = true;

            Vector2 dir = dist > 0.001f ? (fromViewer / dist) : Vector2.up;
            Vector2 perp = new Vector2(-dir.y, dir.x);

            // Strength scales from subtle when very close to full darkness outside closeRevealRadius.
            float rangeFactor = Mathf.InverseLerp(occluderRadius * 1.1f, closeRevealRadius, dist);
            float shadowLength = Mathf.Lerp(occluderRadius * 1.4f, maxShadowLength, rangeFactor);
            float nearAlpha = Mathf.Lerp(minAlphaNear, maxAlpha, rangeFactor) * _lookVisibility;
            float farAlpha = 0.04f * _lookVisibility;

            // Tangent points on left/right sides of the tree relative to viewer.
            Vector2 leftLocal = perp * occluderRadius;
            Vector2 rightLocal = -perp * occluderRadius;

            Vector2 leftWorld = treePos + leftLocal;
            Vector2 rightWorld = treePos + rightLocal;

            // Project shadow edges away from viewer, clamping extreme spread when viewer is very close.
            Vector2 leftRay = (leftWorld - viewerWorldPos).normalized;
            Vector2 rightRay = (rightWorld - viewerWorldPos).normalized;
            if (dist < occluderRadius * 1.6f)
            {
                leftRay = Vector2.Lerp(dir, leftRay, 0.35f).normalized;
                rightRay = Vector2.Lerp(dir, rightRay, 0.35f).normalized;
            }

            Vector2 farLeftLocal = leftLocal + leftRay * shadowLength;
            Vector2 farRightLocal = rightLocal + rightRay * shadowLength;

            // Vertex order counter-clockwise for front-facing 2D quad.
            _vertices[0] = new Vector3(leftLocal.x, leftLocal.y, 0f);
            _vertices[1] = new Vector3(rightLocal.x, rightLocal.y, 0f);
            _vertices[2] = new Vector3(farRightLocal.x, farRightLocal.y, 0f);
            _vertices[3] = new Vector3(farLeftLocal.x, farLeftLocal.y, 0f);

            Color nearColor = new Color(0.02f, 0.05f, 0.03f, nearAlpha);
            Color farColor = new Color(0.02f, 0.05f, 0.03f, farAlpha);

            _colors[0] = nearColor;
            _colors[1] = nearColor;
            _colors[2] = farColor;
            _colors[3] = farColor;

            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
        }
    }
}
