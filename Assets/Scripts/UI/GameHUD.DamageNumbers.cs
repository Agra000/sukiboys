using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Spawns temporary, rising floating damage numbers over enemies whenever the Player deals damage.
    /// Projected from world space onto the HUD overlay so numbers remain razor-sharp at any zoom level.
    /// </summary>
    public partial class GameHUD
    {
        private const float DamageNumberDuration = 0.78f;
        private const float DamageNumberRiseUnits = 1.05f;
        private const float DamageNumberPopSeconds = 0.12f;

        private static readonly Color NormalDamageColor = new Color(1f, 0.90f, 0.36f, 1f);
        private static readonly Color HeavyDamageColor = new Color(1f, 0.44f, 0.28f, 1f);

        private RectTransform _damageNumbersRoot;
        private readonly List<ActiveDamagePopup> _activeDamagePopups = new List<ActiveDamagePopup>();
        private bool _damageEventsSubscribed;

        public int ActiveDamagePopupCount => _activeDamagePopups.Count;

        private class ActiveDamagePopup
        {
            public RectTransform Rect;
            public Text Label;
            public Vector3 WorldPosition;
            public float HorizontalDrift;
            public float Elapsed;
            public float Duration;
            public Color BaseColor;
        }

        partial void BuildDamageNumbersLayer()
        {
            _damageNumbersRoot = CreateRect("DamageNumbersLayer", _root, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(_damageNumbersRoot);

            if (!_damageEventsSubscribed)
            {
                HealthSystem.OnAnyDamaged += HandleAnyHealthDamaged;
                _damageEventsSubscribed = true;
            }
        }

        partial void CleanupDamageNumbersLayer()
        {
            if (_damageEventsSubscribed)
            {
                HealthSystem.OnAnyDamaged -= HandleAnyHealthDamaged;
                _damageEventsSubscribed = false;
            }
            _activeDamagePopups.Clear();
        }

        private void HandleAnyHealthDamaged(HealthSystem target, DamageInfo info)
        {
            if (target == null || info.Amount <= 0f || info.Attacker == null || info.Attacker == target.gameObject)
            {
                return;
            }

            // Only show floating damage popups for damage dealt by the Player to enemies/bots.
            if (info.Attacker.GetComponent<PlayerMovementController>() == null)
            {
                return;
            }

            Vector3 jitter = new Vector3(Random.Range(-0.22f, 0.22f), 0.76f + Random.Range(-0.06f, 0.08f), 0f);
            SpawnDamageNumber(target.transform.position + jitter, info.Amount);
        }

        /// <summary>Spawns a temporary floating damage popup at the specified world position.</summary>
        public void SpawnDamageNumber(Vector3 worldPos, float amount)
        {
            if (_damageNumbersRoot == null || amount <= 0f)
            {
                return;
            }

            int rounded = Mathf.Max(1, Mathf.RoundToInt(amount));
            bool heavyHit = rounded >= 25;
            SpawnPopup(worldPos, "-" + rounded, heavyHit ? HeavyDamageColor : NormalDamageColor, heavyHit ? 30 : 25);
        }

        /// <summary>Floating text over the world (damage numbers, "Stunned!").</summary>
        public void SpawnPopup(Vector3 worldPos, string text, Color color, int fontSize)
        {
            if (_damageNumbersRoot == null)
            {
                return;
            }

            Text label = CreateText("DmgPopup", _damageNumbersRoot, text, fontSize, color, TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            label.rectTransform.sizeDelta = new Vector2(140f, 44f);

            Outline outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.04f, 0.95f);
            outline.effectDistance = new Vector2(1.8f, -1.8f);

            ActiveDamagePopup popup = new ActiveDamagePopup
            {
                Rect = label.rectTransform,
                Label = label,
                WorldPosition = worldPos,
                HorizontalDrift = Random.Range(-0.35f, 0.35f),
                Elapsed = 0f,
                Duration = DamageNumberDuration,
                BaseColor = color
            };

            _activeDamagePopups.Add(popup);
            PositionDamagePopup(popup);
        }

        partial void UpdateDamageNumbersLayer()
        {
            if (_activeDamagePopups.Count == 0)
            {
                return;
            }

            float dt = Time.deltaTime;
            for (int i = _activeDamagePopups.Count - 1; i >= 0; i--)
            {
                ActiveDamagePopup popup = _activeDamagePopups[i];
                if (popup.Rect == null || popup.Label == null)
                {
                    _activeDamagePopups.RemoveAt(i);
                    continue;
                }

                popup.Elapsed += dt;
                if (popup.Elapsed >= popup.Duration)
                {
                    Destroy(popup.Rect.gameObject);
                    _activeDamagePopups.RemoveAt(i);
                    continue;
                }

                float t = popup.Elapsed / popup.Duration;
                float riseSpeed = (DamageNumberRiseUnits / popup.Duration) * (1.35f - 0.7f * t);
                popup.WorldPosition += new Vector3(popup.HorizontalDrift * dt * (1f - t), riseSpeed * dt, 0f);

                // Pop-in scale punch at the start of the hit.
                float scale = popup.Elapsed < DamageNumberPopSeconds
                    ? Mathf.Lerp(1.38f, 1f, popup.Elapsed / DamageNumberPopSeconds)
                    : 1f;
                popup.Rect.localScale = new Vector3(scale, scale, 1f);

                // Smooth fade out during the final 45% of its lifetime.
                float alpha = t > 0.55f ? Mathf.Clamp01(1f - (t - 0.55f) / 0.45f) : 1f;
                Color c = popup.BaseColor;
                c.a = alpha;
                popup.Label.color = c;

                PositionDamagePopup(popup);
            }
        }

        private void PositionDamagePopup(ActiveDamagePopup popup)
        {
            Camera cam = Camera.main;
            if (cam == null || _damageNumbersRoot == null)
            {
                return;
            }

            Vector3 screenPos = cam.WorldToScreenPoint(popup.WorldPosition);
            bool inFront = screenPos.z >= 0f;
            if (popup.Label.enabled != inFront)
            {
                popup.Label.enabled = inFront;
            }
            if (!inFront)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_damageNumbersRoot, screenPos, null, out Vector2 localPoint))
            {
                popup.Rect.anchoredPosition = localPoint;
            }
        }
    }
}
