using System.Collections.Generic;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Top-right Kill Counter badge and live auto-fading Kill Feed positioned directly below the Minimap.
    /// Shows the Player's elimination count and up to 5 recent kills/deaths across the arena.
    /// </summary>
    public partial class GameHUD
    {
        private const int MaxKillFeedEntries = 5;
        private const float KillFeedEntryLifetime = 6.5f;
        private const float KillFeedFadeDuration = 1.2f;
        private const float KillFeedRowHeight = 28f;
        private const float KillFeedRowSpacing = 4f;

        private static readonly Color KillPanelBorder = new Color(0.95f, 0.78f, 0.30f, 0.75f);
        private static readonly Color KillPanelBg = new Color(0.05f, 0.07f, 0.06f, 0.84f);
        private static readonly Color KillFeedRowBg = new Color(0.05f, 0.07f, 0.06f, 0.78f);
        private static readonly Color KillFeedPlayerRowBg = new Color(0.24f, 0.14f, 0.04f, 0.86f);

        private RectTransform _killCounterPanel;
        private Text _killCountValueText;
        private RectTransform _killFeedRoot;
        private readonly List<KillFeedEntryView> _killFeedEntries = new List<KillFeedEntryView>();

        private int _playerKillCount;
        private float _killPopTimer;
        private bool _killFeedSubscribed;

        public RectTransform KillCounterRect => _killCounterPanel;
        public int PlayerKillCount => _playerKillCount;
        public int ActiveKillFeedCount => _killFeedEntries.Count;
        public string LatestKillFeedText => _killFeedEntries.Count > 0 ? _killFeedEntries[0].PlainText : "";

        private class KillFeedEntryView
        {
            public RectTransform Rect;
            public Image Background;
            public Text Label;
            public Color BaseBgColor;
            public string PlainText;
            public float Elapsed;
        }

        partial void BuildKillFeed()
        {
            // Directly below MinimapPanel (Minimap top=-24, size=244 -> bottom=-268)
            float counterTopY = -(24f + MinimapOuterSize + 8f);

            _killCounterPanel = CreateRect(
                "KillCounterPanel",
                _root,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, counterTopY),
                new Vector2(MinimapOuterSize, 36f)
            );
            AddImage(_killCounterPanel.gameObject, KillPanelBorder);

            RectTransform inner = CreateRect("Inner", _killCounterPanel, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            inner.offsetMin = new Vector2(2f, 2f);
            inner.offsetMax = new Vector2(-2f, -2f);
            AddImage(inner.gameObject, KillPanelBg);
            NinjaSkin.AddFrame(_killCounterPanel);

            Text title = CreateText("KillsLabel", inner, "KILLS", 17, new Color(0.95f, 0.86f, 0.45f, 1f), TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            SetTopLeft(title.rectTransform, new Vector2(12f, -2f), new Vector2(120f, 28f));

            _killCountValueText = CreateText("KillsValue", inner, "0", 22, Color.white, TextAnchor.MiddleRight);
            _killCountValueText.fontStyle = FontStyle.Bold;
            RectTransform valRect = _killCountValueText.rectTransform;
            valRect.anchorMin = new Vector2(1f, 0.5f);
            valRect.anchorMax = new Vector2(1f, 0.5f);
            valRect.pivot = new Vector2(1f, 0.5f);
            valRect.anchoredPosition = new Vector2(-12f, 0f);
            valRect.sizeDelta = new Vector2(80f, 30f);

            // Live Kill Feed container directly beneath KillCounterPanel
            float feedTopY = counterTopY - 42f;
            _killFeedRoot = CreateRect(
                "KillFeedPanel",
                _root,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-24f, feedTopY),
                new Vector2(MinimapOuterSize, MaxKillFeedEntries * (KillFeedRowHeight + KillFeedRowSpacing))
            );

            _playerKillCount = MatchController.Instance != null ? MatchController.Instance.PlayerKills : 0;
            SetText(_killCountValueText, _playerKillCount.ToString());

            if (!_killFeedSubscribed)
            {
                HealthSystem.OnAnyDied += HandleCombatantEliminated;
                _killFeedSubscribed = true;
            }
        }

        partial void CleanupKillFeed()
        {
            if (_killFeedSubscribed)
            {
                HealthSystem.OnAnyDied -= HandleCombatantEliminated;
                _killFeedSubscribed = false;
            }
            _killFeedEntries.Clear();
        }

        partial void UpdateKillFeed()
        {
            RefreshKillFeed(Time.deltaTime);
        }

        private void HandleCombatantEliminated(HealthSystem victim, DamageInfo info)
        {
            if (victim == null)
            {
                return;
            }

            bool victimIsPlayer = victim.GetComponent<PlayerMovementController>() != null;
            bool attackerIsPlayer = info.Attacker != null && info.Attacker.GetComponent<PlayerMovementController>() != null;

            if (attackerIsPlayer && !victimIsPlayer)
            {
                _playerKillCount++;
                _killPopTimer = 0.24f;
                SetText(_killCountValueText, _playerKillCount.ToString());
            }

            string victimName = FormatCombatantName(victim.gameObject, victimIsPlayer);
            string richText;
            string plainText;

            if (info.Attacker != null && info.Attacker != victim.gameObject)
            {
                string killerName = FormatCombatantName(info.Attacker, attackerIsPlayer);
                string weaponLabel = FormatCauseTag(info.Cause);
                string killerColor = attackerIsPlayer ? "#58D8FF" : "#FFE074";
                string victimColor = victimIsPlayer ? "#FF5C5C" : "#F2F2F2";

                richText = string.IsNullOrEmpty(weaponLabel)
                    ? $"<color={killerColor}><b>{killerName}</b></color> <color=#BBBBBB>eliminated</color> <color={victimColor}>{victimName}</color>"
                    : $"<color={killerColor}><b>{killerName}</b></color> <color=#B8C2BA>[{weaponLabel}]</color> <color={victimColor}>{victimName}</color>";
                plainText = string.IsNullOrEmpty(weaponLabel)
                    ? $"{killerName} eliminated {victimName}"
                    : $"{killerName} [{weaponLabel}] {victimName}";
            }
            else if (info.Cause == HungerSystem.StarvationCause)
            {
                string victimColor = victimIsPlayer ? "#FF5C5C" : "#F2F2F2";
                richText = $"<color={victimColor}><b>{victimName}</b></color> <color=#FF9E44>starved</color>";
                plainText = $"{victimName} starved";
            }
            else if (info.Cause == StormZone.DamageCause)
            {
                string victimColor = victimIsPlayer ? "#FF5C5C" : "#F2F2F2";
                richText = $"<color={victimColor}><b>{victimName}</b></color> <color=#C58CFF>was lost in the storm</color>";
                plainText = $"{victimName} was lost in the storm";
            }
            else if (info.Cause == ChestTrapFog.DamageCause)
            {
                string victimColor = victimIsPlayer ? "#FF5C5C" : "#F2F2F2";
                richText = $"<color={victimColor}><b>{victimName}</b></color> <color=#C58CFF>was caught in a trap chest</color>";
                plainText = $"{victimName} was caught in a trap chest";
            }
            else if (info.Cause == PoisonEffect.DamageCause)
            {
                string victimColor = victimIsPlayer ? "#FF5C5C" : "#F2F2F2";
                richText = $"<color={victimColor}><b>{victimName}</b></color> <color=#82E63C>died from poison</color>";
                plainText = $"{victimName} died from poison";
            }
            else
            {
                string victimColor = victimIsPlayer ? "#FF5C5C" : "#F2F2F2";
                richText = $"<color={victimColor}><b>{victimName}</b></color> <color=#BBBBBB>eliminated</color>";
                plainText = $"{victimName} eliminated";
            }

            AddKillFeedRow(richText, plainText, attackerIsPlayer && !victimIsPlayer);
        }

        private void AddKillFeedRow(string richText, string plainText, bool highlightPlayerKill)
        {
            if (_killFeedRoot == null)
            {
                return;
            }

            // Trim oldest entry when at capacity
            while (_killFeedEntries.Count >= MaxKillFeedEntries)
            {
                int last = _killFeedEntries.Count - 1;
                if (_killFeedEntries[last].Rect != null)
                {
                    if (Application.isPlaying) Destroy(_killFeedEntries[last].Rect.gameObject);
                    else DestroyImmediate(_killFeedEntries[last].Rect.gameObject);
                }
                _killFeedEntries.RemoveAt(last);
            }

            Color bgColor = highlightPlayerKill ? KillFeedPlayerRowBg : KillFeedRowBg;
            RectTransform rowRect = CreateRect(
                "KillEntry",
                _killFeedRoot,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, KillFeedRowHeight)
            );
            Image bg = AddImage(rowRect.gameObject, bgColor);

            Text label = CreateText("Text", rowRect, richText, 14, Color.white, TextAnchor.MiddleRight);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            RectTransform textRect = label.rectTransform;
            Stretch(textRect);
            textRect.offsetMin = new Vector2(8f, 0f);
            textRect.offsetMax = new Vector2(-8f, 0f);

            KillFeedEntryView entry = new KillFeedEntryView
            {
                Rect = rowRect,
                Background = bg,
                Label = label,
                BaseBgColor = bgColor,
                PlainText = plainText,
                Elapsed = 0f
            };

            _killFeedEntries.Insert(0, entry);
            LayoutKillFeedRows();
        }

        /// <summary>Advances kill counter pop animation and kill feed fade-out. Public for deterministic EditMode tests.</summary>
        public void RefreshKillFeed(float deltaTime = 0f)
        {
            if (_killCountValueText != null)
            {
                if (_killPopTimer > 0f && deltaTime > 0f)
                {
                    _killPopTimer = Mathf.Max(0f, _killPopTimer - deltaTime);
                    float t = _killPopTimer / 0.24f;
                    float scale = 1f + 0.35f * t;
                    _killCountValueText.rectTransform.localScale = new Vector3(scale, scale, 1f);
                    _killCountValueText.color = Color.Lerp(Color.white, new Color(1f, 0.88f, 0.32f, 1f), t);
                }
                else if (_killPopTimer <= 0f)
                {
                    _killCountValueText.rectTransform.localScale = Vector3.one;
                    _killCountValueText.color = Color.white;
                }
            }

            if (_killFeedEntries.Count == 0 || deltaTime <= 0f)
            {
                return;
            }

            bool removedAny = false;
            for (int i = _killFeedEntries.Count - 1; i >= 0; i--)
            {
                KillFeedEntryView entry = _killFeedEntries[i];
                if (entry.Rect == null)
                {
                    _killFeedEntries.RemoveAt(i);
                    removedAny = true;
                    continue;
                }

                entry.Elapsed += deltaTime;
                if (entry.Elapsed >= KillFeedEntryLifetime)
                {
                    if (Application.isPlaying) Destroy(entry.Rect.gameObject);
                    else DestroyImmediate(entry.Rect.gameObject);
                    _killFeedEntries.RemoveAt(i);
                    removedAny = true;
                    continue;
                }

                float fadeStart = KillFeedEntryLifetime - KillFeedFadeDuration;
                float alpha = entry.Elapsed > fadeStart
                    ? Mathf.Clamp01(1f - (entry.Elapsed - fadeStart) / KillFeedFadeDuration)
                    : 1f;

                if (entry.Background != null)
                {
                    Color c = entry.BaseBgColor;
                    c.a = entry.BaseBgColor.a * alpha;
                    entry.Background.color = c;
                }
                if (entry.Label != null)
                {
                    Color lc = entry.Label.color;
                    lc.a = alpha;
                    entry.Label.color = lc;
                }
            }

            if (removedAny)
            {
                LayoutKillFeedRows();
            }
        }

        private void LayoutKillFeedRows()
        {
            for (int i = 0; i < _killFeedEntries.Count; i++)
            {
                if (_killFeedEntries[i].Rect != null)
                {
                    _killFeedEntries[i].Rect.anchoredPosition = new Vector2(0f, -i * (KillFeedRowHeight + KillFeedRowSpacing));
                }
            }
        }

        private static string FormatCombatantName(GameObject go, bool isPlayer)
        {
            if (isPlayer)
            {
                return "You";
            }
            if (go == null)
            {
                return "Unknown";
            }
            string raw = go.name;
            if (raw.StartsWith("Bot_"))
            {
                raw = raw.Substring(4);
            }
            return string.IsNullOrEmpty(raw) ? "Bot" : raw;
        }

        private static string FormatCauseTag(string cause)
        {
            if (string.IsNullOrEmpty(cause) || cause == "Damage")
            {
                return "";
            }
            if (cause == "Arrow")
            {
                return "Bow";
            }
            return cause;
        }
    }
}
