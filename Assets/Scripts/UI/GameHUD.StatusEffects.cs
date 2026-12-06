using Sukiboys.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Minecraft-style active status effect card positioned directly to the left of the top-right Minimap.
    /// Displays a crisp pixel-art Poison icon, "Poison" title, live 0:05 countdown timer,
    /// shrinking progress strip, and gentle blink warning during the final 1.5 seconds.
    /// </summary>
    public partial class GameHUD
    {
        private const float StatusEffectCardWidth = 176f;
        private const float StatusEffectCardHeight = 62f;
        private const float StatusEffectMinimapGap = 12f;
        private const float StatusEffectBlinkThreshold = 1.5f;

        private static readonly Color PoisonCardBorderColor = new Color(0.45f, 0.88f, 0.22f, 0.94f);
        private static readonly Color PoisonCardBgColor = new Color(0.06f, 0.10f, 0.05f, 0.90f);
        private static readonly Color PoisonIconBoxColor = new Color(0.09f, 0.17f, 0.07f, 0.95f);
        private static readonly Color PoisonTitleColor = new Color(0.58f, 0.96f, 0.28f, 1f);
        private static readonly Color PoisonProgressColor = new Color(0.46f, 0.90f, 0.20f, 0.95f);

        private static Texture2D _cachedPoisonIconTexture;
        private static Sprite _cachedPoisonIconSprite;

        private RectTransform _poisonEffectCard;
        private CanvasGroup _poisonCardGroup;
        private Image _poisonIconImage;
        private Text _poisonTimerText;
        private RectTransform _poisonProgressFill;

        public RectTransform PoisonEffectRect => _poisonEffectCard;
        public bool IsPoisonEffectVisible => _poisonEffectCard != null && _poisonEffectCard.gameObject.activeSelf;
        public string PoisonTimerDisplay => _poisonTimerText != null ? _poisonTimerText.text : "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatusEffectStatics()
        {
            _cachedPoisonIconSprite = null;
            _cachedPoisonIconTexture = null;
        }

        partial void BuildStatusEffects()
        {
            // Directly to the left of MinimapPanel (Minimap top-right is at x=-24, width=MinimapOuterSize).
            float cardRightX = -(24f + MinimapOuterSize + StatusEffectMinimapGap);

            _poisonEffectCard = CreateRect(
                "PoisonEffectCard",
                _root,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(cardRightX, -24f),
                new Vector2(StatusEffectCardWidth, StatusEffectCardHeight)
            );
            AddImage(_poisonEffectCard.gameObject, PoisonCardBorderColor);
            _poisonCardGroup = _poisonEffectCard.gameObject.AddComponent<CanvasGroup>();
            _poisonCardGroup.interactable = false;
            _poisonCardGroup.blocksRaycasts = false;

            RectTransform inner = CreateRect(
                "Inner",
                _poisonEffectCard,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero
            );
            inner.offsetMin = new Vector2(2f, 2f);
            inner.offsetMax = new Vector2(-2f, -2f);
            AddImage(inner.gameObject, PoisonCardBgColor);

            // Pixel-art Minecraft-style Poison emblem on the left.
            RectTransform iconBox = CreateRect(
                "IconBox",
                inner,
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(8f, 1f),
                new Vector2(44f, 44f)
            );
            AddImage(iconBox.gameObject, PoisonIconBoxColor);

            RectTransform iconRect = CreateRect(
                "PoisonIcon",
                iconBox,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(36f, 36f)
            );
            _poisonIconImage = AddImage(iconRect.gameObject, Color.white);
            _poisonIconImage.sprite = GetOrCreatePoisonIconSprite();
            _poisonIconImage.preserveAspect = true;

            // Right side: "Poison" title + live countdown "0:05".
            Text title = CreateText("PoisonTitle", inner, "Poison", 18, PoisonTitleColor, TextAnchor.UpperLeft);
            title.fontStyle = FontStyle.Bold;
            SetTopLeft(title.rectTransform, new Vector2(60f, -8f), new Vector2(106f, 24f));

            _poisonTimerText = CreateText("PoisonTimer", inner, "0:05", 17, Color.white, TextAnchor.LowerLeft);
            _poisonTimerText.fontStyle = FontStyle.Bold;
            SetTopLeft(_poisonTimerText.rectTransform, new Vector2(60f, -29f), new Vector2(106f, 22f));

            // Thin bottom duration strip.
            RectTransform progressBack = CreateRect(
                "DurationBarBack",
                inner,
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                new Vector2(0f, 4f)
            );
            AddImage(progressBack.gameObject, new Color(0.08f, 0.14f, 0.07f, 0.95f));

            _poisonProgressFill = CreateRect(
                "DurationFill",
                progressBack,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 0.5f),
                Vector2.zero,
                Vector2.zero
            );
            AddImage(_poisonProgressFill.gameObject, PoisonProgressColor);

            _poisonEffectCard.gameObject.SetActive(false);
        }

        partial void UpdateStatusEffects()
        {
            RefreshStatusEffects(Time.unscaledTime);
        }

        partial void CleanupStatusEffects()
        {
            _poisonEffectCard = null;
            _poisonCardGroup = null;
            _poisonIconImage = null;
            _poisonTimerText = null;
            _poisonProgressFill = null;
        }

        /// <summary>Updates the Minecraft-style Poison effect card next to the minimap. Public for EditMode tests.</summary>
        public void RefreshStatusEffects(float unscaledTime = 0f)
        {
            if (_poisonEffectCard == null)
            {
                return;
            }

            if (_poison == null && _health != null)
            {
                _poison = _health.GetComponent<PoisonEffect>();
            }

            bool alive = _health == null || !_health.IsDead;
            bool showPoison = alive && _poison != null && _poison.IsPoisoned;

            if (_poisonEffectCard.gameObject.activeSelf != showPoison)
            {
                _poisonEffectCard.gameObject.SetActive(showPoison);
            }

            if (!showPoison)
            {
                if (_poisonCardGroup != null)
                {
                    _poisonCardGroup.alpha = 1f;
                }
                SetFill(_poisonProgressFill, 0f);
                return;
            }

            float remaining = _poison.RemainingTime;
            int seconds = Mathf.Max(0, Mathf.CeilToInt(remaining));
            int mins = seconds / 60;
            int secs = seconds % 60;
            SetText(_poisonTimerText, $"{mins}:{secs:00}");
            SetFill(_poisonProgressFill, _poison.NormalizedRemaining);

            if (_poisonCardGroup != null)
            {
                // Blink softly during the final 1.5 seconds, matching Minecraft's expiring status icons.
                if (remaining <= StatusEffectBlinkThreshold)
                {
                    float blink = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(unscaledTime * 8.5f));
                    _poisonCardGroup.alpha = blink;
                }
                else
                {
                    _poisonCardGroup.alpha = 1f;
                }
            }
        }

        /// <summary>
        /// Loads the CC0 pixel-art Poison icon from Resources/Status/Poison, falling back to a
        /// procedural 16x16 pixel-art Minecraft-inspired Poison emblem if the sprite is absent.
        /// </summary>
        private static Sprite GetOrCreatePoisonIconSprite()
        {
            if (_cachedPoisonIconSprite != null)
            {
                return _cachedPoisonIconSprite;
            }

            Sprite loaded = Resources.Load<Sprite>("Status/Poison");
            if (loaded != null)
            {
                _cachedPoisonIconSprite = loaded;
                return _cachedPoisonIconSprite;
            }

            // 16 rows top-to-bottom:
            // '.' transparent, 'o' dark outline, 'd' dark toxic green, 'g' mid green, 'l' bright lime, 'e' dark eye/nose
            string[] art =
            {
                "....oooooooo....",
                "..oolllllllloo..",
                ".ollggggggggllo.",
                ".olgggggggggglo.",
                "olggddddddddgglo",
                "olggeeeddeeegglo",
                "olggeeeddeeegglo",
                "olggdddeedddgglo",
                ".olggggddgggglo.",
                ".ooolgggggglooo.",
                "...olgdggdglo...",
                "...olgdggdglo...",
                "....oooooooo....",
                "..ol..o..o..lo..",
                ".oll........llo.",
                "..oo........oo.."
            };

            const int size = 16;
            _cachedPoisonIconTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "MinecraftPoisonIconTex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color outline = new Color(0.06f, 0.14f, 0.04f, 1f);
            Color darkGreen = new Color(0.20f, 0.52f, 0.10f, 1f);
            Color midGreen = new Color(0.38f, 0.80f, 0.16f, 1f);
            Color brightLime = new Color(0.68f, 0.98f, 0.30f, 1f);
            Color eyeSocket = new Color(0.04f, 0.09f, 0.03f, 1f);

            Color[] pixels = new Color[size * size];
            for (int row = 0; row < size; row++)
            {
                string line = art[row];
                int y = (size - 1) - row; // Unity texture Y=0 is bottom row
                for (int x = 0; x < size; x++)
                {
                    char ch = x < line.Length ? line[x] : '.';
                    pixels[y * size + x] = ch switch
                    {
                        'o' => outline,
                        'd' => darkGreen,
                        'g' => midGreen,
                        'l' => brightLime,
                        'e' => eyeSocket,
                        _ => Color.clear
                    };
                }
            }

            _cachedPoisonIconTexture.SetPixels(pixels);
            _cachedPoisonIconTexture.Apply(false, true);
            _cachedPoisonIconSprite = Sprite.Create(
                _cachedPoisonIconTexture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                size
            );
            _cachedPoisonIconSprite.name = "MinecraftPoisonIcon";
            return _cachedPoisonIconSprite;
        }
    }
}
