using System.Collections.Generic;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Attach to any character/bot/object that should fade out and become invisible
    /// when hidden behind a tree outside the player's close reveal range.
    /// </summary>
    public class CoverVisibilityTarget : MonoBehaviour
    {
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private readonly List<float> _baseAlphas = new List<float>();

        private float _currentVisibility = 1f;
        private bool _isHidden;

        public float CurrentVisibility => _currentVisibility;
        public bool IsHidden => _isHidden;

        private void Awake()
        {
            RefreshRenderers();
        }

        private void OnEnable()
        {
            CoverVisibilitySystem.RegisterTarget(this);
        }

        private void OnDisable()
        {
            CoverVisibilitySystem.UnregisterTarget(this);
        }

        /// <summary>
        /// Re-collects child renderers (call after adding visuals such as a held weapon or health bar).
        /// Already-tracked renderers keep their original base alpha, so refreshing while faded/hidden
        /// never bakes a reduced alpha in permanently.
        /// </summary>
        public void RefreshRenderers()
        {
            Dictionary<SpriteRenderer, float> known = new Dictionary<SpriteRenderer, float>();
            for (int i = 0; i < _renderers.Count; i++)
            {
                if (_renderers[i] != null)
                {
                    known[_renderers[i]] = _baseAlphas[i];
                }
            }

            _renderers.Clear();
            _baseAlphas.Clear();

            SpriteRenderer[] found = GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < found.Length; i++)
            {
                SpriteRenderer sr = found[i];
                bool wasKnown = known.TryGetValue(sr, out float baseAlpha);
                // Never adopt renderers that were deliberately disabled/hidden (e.g., SampleCharacterVisual Pointer).
                if (!wasKnown && (!sr.enabled || !sr.gameObject.activeSelf))
                {
                    continue;
                }
                _renderers.Add(sr);
                _baseAlphas.Add(wasKnown ? baseAlpha : sr.color.a);
            }

            ApplyVisibility(_currentVisibility);
        }

        public void SetHiddenState(bool hidden, float fadeSpeed, float deltaTime)
        {
            _isHidden = hidden;
            float targetAlpha = hidden ? 0f : 1f;
            float next = fadeSpeed > 0f
                ? Mathf.MoveTowards(_currentVisibility, targetAlpha, fadeSpeed * deltaTime)
                : targetAlpha;

            if (!Mathf.Approximately(_currentVisibility, next))
            {
                _currentVisibility = next;
                ApplyVisibility(_currentVisibility);
            }
        }

        public void SetVisibilityImmediate(float visibility)
        {
            _currentVisibility = Mathf.Clamp01(visibility);
            _isHidden = _currentVisibility < 0.05f;
            ApplyVisibility(_currentVisibility);
        }

        private void ApplyVisibility(float visibilityMultiplier)
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null)
                {
                    continue;
                }

                Color c = sr.color;
                c.a = _baseAlphas[i] * visibilityMultiplier;
                sr.color = c;
                sr.enabled = c.a > 0.005f;
            }
        }
    }
}
