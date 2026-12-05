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

        private bool _initialized;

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
            SampleSpriteFactory.ConfigureRenderer(
                bodyT.gameObject,
                SampleShapeType.Circle,
                bodyColor,
                SortingOrders.Character
            );

            // Facing pivot & triangle pointer
            Transform pivotT = FindOrCreateChild("FacingPivot");
            pivotT.localPosition = Vector3.zero;

            Transform pointerT = FindOrCreateChild("Pointer", pivotT);
            pointerT.localPosition = new Vector3(bodyScale * 0.62f, 0f, 0f);
            pointerT.localScale = new Vector3(0.32f, 0.28f, 1f);
            SampleSpriteFactory.ConfigureRenderer(
                pointerT.gameObject,
                SampleShapeType.Triangle,
                indicatorColor,
                SortingOrders.CharacterFacing
            );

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
