using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Builds simple geometric visuals for a sample character at runtime (no external or generative assets).
    /// </summary>
    public class SampleCharacterVisual : MonoBehaviour
    {
        [SerializeField] private Color bodyColor = new Color(0.20f, 0.56f, 0.95f, 1f);
        [SerializeField] private Color indicatorColor = new Color(0.96f, 0.98f, 1f, 1f);
        [SerializeField] private float bodyScale = 0.85f;

        [Tooltip("Optional real art for the body. When set it replaces the sample circle (tinted white).")]
        [SerializeField] private Sprite customBodySprite;
        [SerializeField] private bool useWhiteTint;
        [SerializeField] private bool showFacingPointer = true;

        private bool _initialized;
        private SpriteRenderer _bodyRenderer;
        private SpriteRenderer _pointerRenderer;
        private Transform _facingPivot;

        public SpriteRenderer BodyRenderer => _bodyRenderer;
        public Color BodyColor => (customBodySprite != null || useWhiteTint) ? Color.white : bodyColor;
        public Transform FacingPivot => _facingPivot;
        public float BodyScale => bodyScale;

        private void Awake()
        {
            EnsureVisuals();
        }

        public void ConfigureColors(Color body, Color indicator)
        {
            bodyColor = body;
            indicatorColor = indicator;
            _initialized = false;
            EnsureVisuals();
        }

        public void SetCustomBodySprite(Sprite sprite)
        {
            customBodySprite = sprite;
            useWhiteTint = sprite != null;
            _initialized = false;
            EnsureVisuals();
        }

        /// <summary>
        /// Replaces the BodyRenderer sprite in place without re-running EnsureVisuals
        /// (prevents animated characters from ever reverting to the white circle placeholder).
        /// </summary>
        public void SetBodySpriteInPlace(Sprite sprite)
        {
            customBodySprite = sprite;
            if (_bodyRenderer != null)
            {
                _bodyRenderer.sprite = sprite;
            }
        }

        public void SetUseWhiteTint(bool whiteTint)
        {
            useWhiteTint = whiteTint;
            if (_bodyRenderer != null)
            {
                Color c = BodyColor;
                c.a = _bodyRenderer.color.a;
                _bodyRenderer.color = c;
            }
        }

        public void SetBodyScale(float scale)
        {
            bodyScale = scale;
            if (_bodyRenderer != null)
            {
                _bodyRenderer.transform.localScale = new Vector3(bodyScale, bodyScale, 1f);
            }
        }

        public void SetPointerVisible(bool visible)
        {
            showFacingPointer = visible;
            if (_pointerRenderer != null)
            {
                _pointerRenderer.enabled = visible;
                _pointerRenderer.gameObject.SetActive(visible);
            }
        }

        public void EnsureVisuals()
        {
            if (_initialized)
            {
                return;
            }

            // Ground shadow
            Transform shadowT = FindOrCreateChild("Shadow");
            shadowT.localPosition = new Vector3(0f, -0.14f, 0f);
            shadowT.localScale = new Vector3(bodyScale * 0.95f, bodyScale * 0.55f, 1f);
            SampleSpriteFactory.ConfigureRenderer(
                shadowT.gameObject,
                SampleShapeType.Circle,
                new Color(0f, 0f, 0f, 0.28f),
                SortingOrders.CharacterShadow
            );

            // Body circle
            Transform bodyT = FindOrCreateChild("Body");
            bodyT.localPosition = Vector3.zero;
            bodyT.localScale = new Vector3(bodyScale, bodyScale, 1f);
            _bodyRenderer = SampleSpriteFactory.ConfigureRenderer(
                bodyT.gameObject,
                SampleShapeType.Circle,
                BodyColor,
                SortingOrders.Character
            );
            if (customBodySprite != null)
            {
                _bodyRenderer.sprite = customBodySprite;
            }

            // Facing pivot & triangle pointer
            Transform pivotT = FindOrCreateChild("FacingPivot");
            pivotT.localPosition = Vector3.zero;
            _facingPivot = pivotT;

            Transform pointerT = FindOrCreateChild("Pointer", pivotT);
            pointerT.localPosition = new Vector3(bodyScale * 0.62f, 0f, 0f);
            pointerT.localScale = new Vector3(0.32f, 0.28f, 1f);
            _pointerRenderer = SampleSpriteFactory.ConfigureRenderer(
                pointerT.gameObject,
                SampleShapeType.Triangle,
                indicatorColor,
                SortingOrders.CharacterFacing
            );
            _pointerRenderer.enabled = showFacingPointer;

            TopDownMover mover = GetComponent<TopDownMover>();
            if (mover != null)
            {
                mover.SetFacingPivot(pivotT);
            }

            _initialized = true;
        }

        private Transform FindOrCreateChild(string childName, Transform parent = null)
        {
            Transform targetParent = parent != null ? parent : transform;
            Transform existing = targetParent.Find(childName);
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(childName);
            go.transform.SetParent(targetParent, false);
            return go.transform;
        }
    }
}
