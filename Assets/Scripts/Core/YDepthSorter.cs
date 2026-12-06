using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Dynamically adjusts a SpriteRenderer's sortingOrder from world Y position
    /// so characters render in front of obstacles when south of them and behind when north of them.
    /// </summary>
    public class YDepthSorter : MonoBehaviour
    {
        public const int DefaultBaseOrder = 3000;
        public const float DefaultPrecision = 20f;

        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private int baseOrder = DefaultBaseOrder;
        [SerializeField] private float precision = DefaultPrecision;
        [SerializeField] private float yOffset = 0f;
        [SerializeField] private bool isStatic = false;

        public SpriteRenderer TargetRenderer => targetRenderer;
        public int CurrentOrder => targetRenderer != null ? targetRenderer.sortingOrder : CalculateOrder(transform.position.y);

        private void Awake()
        {
            if (baseOrder == 800)
            {
                baseOrder = DefaultBaseOrder;
            }
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
            ApplySortOrder();
        }

        private void LateUpdate()
        {
            if (!isStatic)
            {
                ApplySortOrder();
            }
        }

        public void Configure(SpriteRenderer rendererToSort, float footYOffset = 0f, bool staticObject = false)
        {
            if (baseOrder == 800)
            {
                baseOrder = DefaultBaseOrder;
            }
            targetRenderer = rendererToSort;
            yOffset = footYOffset;
            isStatic = staticObject;
            ApplySortOrder();
        }

        public int CalculateOrder(float worldY)
        {
            return baseOrder - Mathf.RoundToInt((worldY + yOffset) * precision);
        }

        public void ApplySortOrder()
        {
            if (targetRenderer == null)
            {
                return;
            }
            targetRenderer.sortingOrder = CalculateOrder(transform.position.y);
        }
    }
}
