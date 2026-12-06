using Sukiboys.Core;
using Sukiboys.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// High-visibility starvation warning: pulsing screen-edge red vignette, prominent top-center
    /// warning banner with actionable food instructions, and a low-hunger early warning when <= 20%.
    /// </summary>
    public partial class GameHUD
    {
        private const float LowHungerWarningThreshold = 0.20f;

        private static readonly Color StarvingVignetteColor = new Color(0.88f, 0.08f, 0.06f, 1f);
        private static readonly Color LowHungerVignetteColor = new Color(0.95f, 0.48f, 0.08f, 1f);
        private static readonly Color StarvingBorderColor = new Color(1f, 0.22f, 0.16f, 1f);
        private static readonly Color LowHungerBorderColor = new Color(1f, 0.70f, 0.18f, 1f);
        private static readonly Color StarvingBannerBg = new Color(0.24f, 0.03f, 0.03f, 0.90f);
        private static readonly Color LowHungerBannerBg = new Color(0.22f, 0.12f, 0.02f, 0.84f);

        private Image _starvingVignette;
        private RectTransform _starvingBannerRect;
        private Image _starvingBannerBorder;
        private Image _starvingBannerBg;
        private Image _starvingIconLeft;
        private Image _starvingIconRight;
        private bool _starvingIconIsEmote;
        private Text _starvingTitleText;
        private Text _starvingSubText;

        private static Sprite _cachedVignetteSprite;

        public bool IsStarvingAlertVisible => _starvingBannerRect != null && _starvingBannerRect.gameObject.activeSelf;
        public bool IsStarvingVignetteVisible => _starvingVignette != null && _starvingVignette.gameObject.activeSelf;

        partial void BuildStarvingAlert()
        {
            // 1. Full-screen procedural radial edge vignette (never blocks clicks or center vision).
            RectTransform vigRect = CreateRect("StarvingVignette", _root, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(vigRect);
            _starvingVignette = vigRect.gameObject.AddComponent<Image>();
            _starvingVignette.sprite = GetOrCreateVignetteSprite();
            _starvingVignette.type = Image.Type.Simple;
            _starvingVignette.color = new Color(StarvingVignetteColor.r, StarvingVignetteColor.g, StarvingVignetteColor.b, 0f);
            _starvingVignette.raycastTarget = false;
            _starvingVignette.gameObject.SetActive(false);

            // 2. Prominent top-center warning banner (positioned cleanly below MatchHeader & Grace banner).
            _starvingBannerRect = CreateRect("StarvingAlertBanner", _root,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -110f), new Vector2(600f, 84f));
            _starvingBannerBorder = AddImage(_starvingBannerRect.gameObject, StarvingBorderColor);

            RectTransform inner = CreateRect("Inner", _starvingBannerRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            inner.offsetMin = new Vector2(4f, 4f);
            inner.offsetMax = new Vector2(-4f, -4f);
            _starvingBannerBg = AddImage(inner.gameObject, StarvingBannerBg);

            _starvingIconLeft = CreateWarningIcon(inner, "IconLeft", new Vector2(-248f, 0f));
            _starvingIconRight = CreateWarningIcon(inner, "IconRight", new Vector2(248f, 0f));

            _starvingTitleText = CreateText("Title", inner, "STARVING! LOSING HEALTH", 28,
                new Color(1f, 0.94f, 0.85f, 1f), TextAnchor.MiddleCenter);
            _starvingTitleText.fontStyle = FontStyle.Bold;
            _starvingTitleText.rectTransform.anchoredPosition = new Vector2(0f, 14f);
            _starvingTitleText.rectTransform.sizeDelta = new Vector2(460f, 36f);

            _starvingSubText = CreateText("SubText", inner, "Select food (1-5) and press [LMB] to eat NOW!", 18,
                new Color(1f, 0.85f, 0.35f, 1f), TextAnchor.MiddleCenter);
            _starvingSubText.fontStyle = FontStyle.Bold;
            _starvingSubText.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            _starvingSubText.rectTransform.sizeDelta = new Vector2(520f, 28f);

            _starvingBannerRect.gameObject.SetActive(false);
        }

        private Image CreateWarningIcon(RectTransform parent, string name, Vector2 pos)
        {
            RectTransform iconRect = CreateRect(name, parent,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                pos, new Vector2(40f, 36f));
            Image tri = iconRect.gameObject.AddComponent<Image>();
            Sprite emote = NinjaSkin.StarvingEmote;
            if (emote != null)
            {
                // Ninja Adventure "!" speech bubble, shown at 3 canvas units per pixel.
                _starvingIconIsEmote = true;
                tri.sprite = emote;
                tri.color = Color.white;
                tri.raycastTarget = false;
                iconRect.sizeDelta = emote.rect.size * NinjaSkin.UIPixelScale;
                return tri;
            }
            tri.sprite = SampleSpriteFactory.GetSprite(SampleShapeType.Triangle);
            tri.color = new Color(1f, 0.82f, 0.16f, 1f);
            tri.raycastTarget = false;
            // Triangle sprite points right by default; rotate 90 deg so tip points up.
            iconRect.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Text bang = CreateText("Bang", iconRect, "!", 22, new Color(0.15f, 0.04f, 0.02f, 1f), TextAnchor.MiddleCenter);
            bang.fontStyle = FontStyle.Bold;
            bang.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
            bang.rectTransform.anchoredPosition = new Vector2(-4f, 0f);
            return tri;
        }

        partial void UpdateStarvingAlert()
        {
            RefreshStarvingAlertVisuals(Time.unscaledTime);
        }

        /// <summary>Updates starving & low-hunger alert state. Public for deterministic EditMode tests.</summary>
        public void RefreshStarvingAlertVisuals(float timeSeconds)
        {
            if (_starvingBannerRect == null || _starvingVignette == null)
            {
                return;
            }

            bool alive = _health == null || !_health.IsDead;
            bool starving = alive && _hunger != null && _hunger.IsStarving;
            bool lowHunger = alive && !starving && _hunger != null && _hunger.Normalized <= LowHungerWarningThreshold;

            if (!starving && !lowHunger)
            {
                if (_starvingBannerRect.gameObject.activeSelf)
                {
                    _starvingBannerRect.gameObject.SetActive(false);
                }
                if (_starvingVignette.gameObject.activeSelf)
                {
                    _starvingVignette.gameObject.SetActive(false);
                }
                if (_hungerFillImage != null)
                {
                    bool isPoisoned = _poison != null && _poison.IsPoisoned && alive;
                    if (!isPoisoned)
                    {
                        _hungerFillImage.color = HungerColor;
                    }
                }
                return;
            }

            if (!_starvingBannerRect.gameObject.activeSelf)
            {
                _starvingBannerRect.gameObject.SetActive(true);
            }
            float desiredStarvingY = IsAirDropBannerVisible ? -148f : -110f;
            if (!Mathf.Approximately(_starvingBannerRect.anchoredPosition.y, desiredStarvingY))
            {
                _starvingBannerRect.anchoredPosition = new Vector2(0f, desiredStarvingY);
            }
            if (!_starvingVignette.gameObject.activeSelf)
            {
                _starvingVignette.gameObject.SetActive(true);
            }

            bool hasFood = HasAnyFoodInInventory();

            if (starving)
            {
                // Urgent heartbeat pulse: impossible to miss while playing.
                float pulse = 0.5f + 0.5f * Mathf.Sin(timeSeconds * 6.5f);

                Color vig = StarvingVignetteColor;
                vig.a = Mathf.Lerp(0.24f, 0.58f, pulse);
                _starvingVignette.color = vig;

                _starvingBannerBorder.color = Color.Lerp(StarvingBorderColor, new Color(1f, 0.82f, 0.25f, 1f), pulse * 0.65f);
                _starvingBannerBg.color = StarvingBannerBg;

                float scale = Mathf.Lerp(1f, 1.045f, pulse);
                _starvingBannerRect.localScale = new Vector3(scale, scale, 1f);

                SetText(_starvingTitleText, "STARVING! LOSING HEALTH");
                SetText(_starvingSubText, hasFood
                    ? "Select food (1-5) and press [LMB] to eat NOW!"
                    : "Open chests and find food before you die!");

                if (_hungerFillImage != null)
                {
                    _hungerFillImage.color = Color.Lerp(HealthColor, Color.yellow, pulse * 0.5f);
                }
            }
            else
            {
                // Early low-hunger heads-up (<= 20% hunger) before health starts draining.
                float pulse = 0.5f + 0.5f * Mathf.Sin(timeSeconds * 3.8f);

                Color vig = LowHungerVignetteColor;
                vig.a = Mathf.Lerp(0.08f, 0.22f, pulse);
                _starvingVignette.color = vig;

                _starvingBannerBorder.color = LowHungerBorderColor;
                _starvingBannerBg.color = LowHungerBannerBg;
                _starvingBannerRect.localScale = Vector3.one;

                SetText(_starvingTitleText, "LOW HUNGER!");
                SetText(_starvingSubText, hasFood
                    ? "Hold food (1-5) and click [LMB] to avoid starving"
                    : "Hunger critical - search chests for food!");

                if (_hungerFillImage != null)
                {
                    _hungerFillImage.color = Color.Lerp(HungerColor, HealthColor, 0.35f + 0.45f * pulse);
                }
            }

            if (_starvingIconLeft != null && _starvingIconRight != null)
            {
                Color iconColor = _starvingIconIsEmote
                    ? new Color(1f, 1f, 1f, starving ? 1f : 0.85f)
                    : starving ? new Color(1f, 0.85f, 0.18f, 1f) : new Color(1f, 0.72f, 0.22f, 0.9f);
                _starvingIconLeft.color = iconColor;
                _starvingIconRight.color = iconColor;
            }
        }

        private bool HasAnyFoodInInventory()
        {
            if (_inventory == null)
            {
                return false;
            }

            for (int i = 0; i < _inventory.SlotCount; i++)
            {
                InventorySlot slot = _inventory.GetSlot(i);
                if (slot != null && !slot.IsEmpty && slot.Item.ItemType == ItemType.Food)
                {
                    return true;
                }
            }
            return false;
        }

        private static Sprite GetOrCreateVignetteSprite()
        {
            if (_cachedVignetteSprite != null)
            {
                return _cachedVignetteSprite;
            }

            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "StarvingVignetteTex"
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    // Rectangular edge distance mixed with radial distance for crisp screen-edge framing.
                    float edgeDist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float radialDist = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                    float d = Mathf.Max(edgeDist, radialDist);

                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1.0f, d));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            _cachedVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _cachedVignetteSprite.name = "StarvingVignetteSprite";
            return _cachedVignetteSprite;
        }
    }
}
