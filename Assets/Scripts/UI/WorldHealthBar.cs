using Sukiboys.Combat;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.UI
{
    /// <summary>
    /// Small sprite health bar floating above a character. Built from SpriteRenderers so
    /// CoverVisibilityTarget hides it together with the character when behind cover.
    /// </summary>
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private float width = 0.9f;
        [SerializeField] private float height = 0.1f;
        [SerializeField] private float yOffset = 0.95f;

        private HealthSystem _health;
        private Transform _root;
        private Transform _fill;
        private SpriteRenderer _fillRenderer;

        public static WorldHealthBar Attach(GameObject target, float heightAboveRoot = 0.95f)
        {
            WorldHealthBar bar = target.GetComponent<WorldHealthBar>();
            if (bar == null)
            {
                bar = target.AddComponent<WorldHealthBar>();
            }
            bar.yOffset = heightAboveRoot;
            bar.Build();
            return bar;
        }

        public void Build()
        {
            _health = GetComponent<HealthSystem>();
            if (_root != null)
            {
                _root.localPosition = new Vector3(0f, yOffset, 0f);
                return;
            }

            _root = new GameObject("HealthBar").transform;
            _root.SetParent(transform, false);
            _root.localPosition = new Vector3(0f, yOffset, 0f);

            Transform bg = new GameObject("Background").transform;
            bg.SetParent(_root, false);
            bg.localScale = new Vector3(width + 0.06f, height + 0.06f, 1f);
            SampleSpriteFactory.ConfigureRenderer(bg.gameObject, SampleShapeType.Square, new Color(0.08f, 0.08f, 0.08f, 0.85f), SortingOrders.WorldUIBg);

            _fill = new GameObject("Fill").transform;
            _fill.SetParent(_root, false);
            _fillRenderer = SampleSpriteFactory.ConfigureRenderer(_fill.gameObject, SampleShapeType.Square, Color.green, SortingOrders.WorldUIFill);
            Refresh();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (_fill == null || _health == null)
            {
                return;
            }

            float n = Mathf.Clamp01(_health.Normalized);
            _fill.localScale = new Vector3(width * n, height, 1f);
            _fill.localPosition = new Vector3(-width * 0.5f + width * n * 0.5f, 0f, 0f);

            Color c = n > 0.5f
                ? Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.9f, 0.35f), (n - 0.5f) * 2f)
                : Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(1f, 0.85f, 0.2f), n * 2f);
            c.a = _fillRenderer.color.a; // alpha is owned by CoverVisibilityTarget
            _fillRenderer.color = c;
        }
    }
}
