using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.UI;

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
        [SerializeField] private string displayName = "";

        private static readonly Color PoisonFillColorA = new Color(0.32f, 0.82f, 0.14f, 1f);
        private static readonly Color PoisonFillColorB = new Color(0.60f, 0.96f, 0.24f, 1f);

        private HealthSystem _health;
        private PoisonEffect _poison;
        private CoverVisibilityTarget _cover;
        private Transform _root;
        private Transform _fill;
        private SpriteRenderer _fillRenderer;
        private GameObject _nameRoot;
        private CanvasGroup _nameCanvasGroup;
        private Text _nameText;

        public Color CurrentFillColor => _fillRenderer != null ? _fillRenderer.color : Color.clear;
        public string DisplayName => _nameText != null ? _nameText.text : displayName;
        public bool IsNameVisible => _nameRoot != null && _nameRoot.activeSelf && (_nameCanvasGroup == null || _nameCanvasGroup.alpha > 0.02f);

        public static WorldHealthBar Attach(GameObject target, float heightAboveRoot = 0.95f, string labelName = null)
        {
            WorldHealthBar bar = target.GetComponent<WorldHealthBar>();
            if (bar == null)
            {
                bar = target.AddComponent<WorldHealthBar>();
            }
            bar.yOffset = heightAboveRoot;
            if (labelName != null)
            {
                bar.displayName = labelName;
            }
            bar.Build();
            return bar;
        }

        public void Build()
        {
            _health = GetComponent<HealthSystem>();
            _poison = GetComponent<PoisonEffect>();
            _cover = GetComponent<CoverVisibilityTarget>();
            if (_root != null)
            {
                _root.localPosition = new Vector3(0f, yOffset, 0f);
                EnsureNameLabel();
                Refresh();
                return;
            }

            _root = new GameObject("HealthBar").transform;
            _root.SetParent(transform, false);
            _root.localPosition = new Vector3(0f, yOffset, 0f);

            Transform bg = new GameObject("Background").transform;
            bg.SetParent(_root, false);
            Sprite frame = NinjaSkin.LifeBarUnder;
            if (frame != null)
            {
                // Ninja Adventure life bar as the frame; the code-coloured fill sits inside its 1px outline.
                SpriteRenderer bgRenderer = SampleSpriteFactory.ConfigureRenderer(bg.gameObject, SampleShapeType.Square, Color.white, SortingOrders.WorldUIBg);
                bgRenderer.sprite = frame;
                bgRenderer.drawMode = SpriteDrawMode.Sliced;
                float outline = 2f / frame.pixelsPerUnit;
                bgRenderer.size = new Vector2(width + outline, height + outline);
            }
            else
            {
                bg.localScale = new Vector3(width + 0.06f, height + 0.06f, 1f);
                SampleSpriteFactory.ConfigureRenderer(bg.gameObject, SampleShapeType.Square, new Color(0.08f, 0.08f, 0.08f, 0.85f), SortingOrders.WorldUIBg);
            }

            _fill = new GameObject("Fill").transform;
            _fill.SetParent(_root, false);
            _fillRenderer = SampleSpriteFactory.ConfigureRenderer(_fill.gameObject, SampleShapeType.Square, Color.green, SortingOrders.WorldUIFill);

            EnsureNameLabel();
            Refresh();
        }

        private void EnsureNameLabel()
        {
            if (string.IsNullOrEmpty(displayName) || _root == null)
            {
                if (_nameRoot != null)
                {
                    _nameRoot.SetActive(false);
                }
                return;
            }

            if (_nameRoot == null)
            {
                GameObject labelGo = new GameObject("NameLabel");
                labelGo.transform.SetParent(_root, false);
                labelGo.transform.localPosition = new Vector3(0f, 0.21f, 0f);

                Canvas canvas = labelGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.sortingOrder = SortingOrders.WorldUIFill + 2;

                RectTransform rect = labelGo.GetComponent<RectTransform>();
                rect.localScale = Vector3.one * 0.0085f;
                rect.sizeDelta = new Vector2(220f, 32f);

                _nameCanvasGroup = labelGo.AddComponent<CanvasGroup>();
                _nameCanvasGroup.interactable = false;
                _nameCanvasGroup.blocksRaycasts = false;

                GameObject textGo = new GameObject("Text");
                textGo.transform.SetParent(labelGo.transform, false);
                RectTransform textRect = textGo.AddComponent<RectTransform>();
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                _nameText = textGo.AddComponent<Text>();
                _nameText.font = NinjaSkin.Font;
                _nameText.fontSize = 22;
                _nameText.fontStyle = FontStyle.Bold;
                _nameText.color = new Color(0.97f, 0.98f, 0.96f, 0.96f);
                _nameText.alignment = TextAnchor.MiddleCenter;
                _nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
                _nameText.verticalOverflow = VerticalWrapMode.Overflow;
                _nameText.raycastTarget = false;

                Outline outline = textGo.AddComponent<Outline>();
                outline.effectColor = new Color(0.03f, 0.04f, 0.03f, 0.95f);
                outline.effectDistance = new Vector2(1.4f, -1.4f);

                _nameRoot = labelGo;
            }

            if (_nameText != null && _nameText.text != displayName)
            {
                _nameText.text = displayName;
            }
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

            if (_poison == null)
            {
                _poison = GetComponent<PoisonEffect>();
            }

            Color c;
            if (_poison != null && _poison.IsPoisoned)
            {
                float pulse = Application.isPlaying ? (0.5f + 0.5f * Mathf.Sin(Time.time * 6f)) : 0.5f;
                c = Color.Lerp(PoisonFillColorA, PoisonFillColorB, pulse);
            }
            else
            {
                c = n > 0.5f
                    ? Color.Lerp(new Color(1f, 0.85f, 0.2f), new Color(0.3f, 0.9f, 0.35f), (n - 0.5f) * 2f)
                    : Color.Lerp(new Color(0.9f, 0.2f, 0.2f), new Color(1f, 0.85f, 0.2f), n * 2f);
            }
            c.a = _fillRenderer.color.a; // alpha is owned by CoverVisibilityTarget
            _fillRenderer.color = c;

            if (_nameRoot != null)
            {
                if (_cover == null)
                {
                    _cover = GetComponent<CoverVisibilityTarget>();
                }
                float vis = _cover != null ? _cover.CurrentVisibility : _fillRenderer.color.a;
                bool showName = !_health.IsDead && !string.IsNullOrEmpty(displayName) && vis > 0.02f;
                if (_nameRoot.activeSelf != showName)
                {
                    _nameRoot.SetActive(showName);
                }
                if (showName && _nameCanvasGroup != null)
                {
                    _nameCanvasGroup.alpha = vis;
                }
            }
        }
    }
}
