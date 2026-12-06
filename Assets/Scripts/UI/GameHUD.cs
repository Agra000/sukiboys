using Sukiboys.Combat;
using Sukiboys.Items;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Code-built uGUI HUD: Health & Hunger bars, status badges, 5-slot hotbar and control hints.
    /// Uses the Ninja Adventure pixel font and wood frames (see NinjaSkin), so no TextMeshPro resources are required.
    /// </summary>
    public partial class GameHUD : MonoBehaviour
    {
        private const float SlotSize = 100f;
        private const float SlotSpacing = 12f;

        private static readonly Color PanelColor = new Color(0.04f, 0.06f, 0.05f, 0.62f);
        private static readonly Color BarBackColor = new Color(0.12f, 0.12f, 0.12f, 0.9f);
        private static readonly Color HealthColor = new Color(0.86f, 0.22f, 0.24f, 1f);
        private static readonly Color PoisonHealthColorA = new Color(0.34f, 0.78f, 0.16f, 1f);
        private static readonly Color PoisonHealthColorB = new Color(0.56f, 0.94f, 0.24f, 1f);
        private static readonly Color HungerColor = new Color(0.95f, 0.62f, 0.18f, 1f);
        private static readonly Color PoisonHungerColorA = new Color(0.52f, 0.74f, 0.16f, 1f);
        private static readonly Color PoisonHungerColorB = new Color(0.68f, 0.86f, 0.22f, 1f);
        private static readonly Color SlotFrameColor = new Color(0.25f, 0.27f, 0.25f, 0.9f);
        private static readonly Color SlotSelectedColor = new Color(1f, 0.86f, 0.32f, 1f);
        private static readonly Color SlotInnerColor = new Color(0.07f, 0.09f, 0.08f, 0.85f);

        public static GameHUD Instance { get; private set; }

        private Font _font;
        private RectTransform _root;

        private RectTransform _vitalsPanelRect;
        private RectTransform _healthFill;
        private Image _healthFillImage;
        private Text _healthValue;
        private RectTransform _hungerFill;
        private Image _hungerFillImage;
        private Text _hungerValue;
        private GameObject _starvingBadge;
        private Image _starvingBadgeImage;
        private GameObject _coverBadge;
        private Text _promptText;

        private HotbarSlotView[] _slotViews;
        private RectTransform _hotbarBar;

        private HealthSystem _health;
        private PoisonEffect _poison;
        private HungerSystem _hunger;
        private InventorySystem _inventory;
        private bool _inventoryDirty = true;

        public RectTransform Root => _root;
        public RectTransform VitalsPanelRect => _vitalsPanelRect;
        public Font UIFont => _font;
        public Color CurrentHealthBarColor => _healthFillImage != null ? _healthFillImage.color : HealthColor;
        public Color CurrentHungerBarColor => _hungerFillImage != null ? _hungerFillImage.color : HungerColor;

        private class HotbarSlotView
        {
            public Image Frame;
            public Image Overlay;
            public Image Icon;
            public Text Name;
            public Text Count;
        }

        public static GameHUD Create()
        {
            GameObject go = new GameObject("GameHUD");
            GameHUD hud = go.AddComponent<GameHUD>();
            hud.Build();
            return hud;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            CleanupDamageNumbersLayer();
            CleanupMinimap();
            CleanupStatusEffects();
            CleanupKillFeed();
            CleanupPauseMenu();
            Unbind();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Bind(HealthSystem health, HungerSystem hunger, InventorySystem inventory)
        {
            Unbind();
            _health = health;
            _poison = health != null ? health.GetComponent<PoisonEffect>() : null;
            _hunger = hunger;
            _inventory = inventory;
            if (_inventory != null)
            {
                _inventory.OnInventoryChanged += MarkInventoryDirty;
                _inventory.OnSelectedSlotChanged += HandleSelectedChanged;
            }
            _inventoryDirty = true;
        }

        private void Unbind()
        {
            if (_inventory != null)
            {
                _inventory.OnInventoryChanged -= MarkInventoryDirty;
                _inventory.OnSelectedSlotChanged -= HandleSelectedChanged;
            }
            _inventory = null;
            _poison = null;
        }

        private void MarkInventoryDirty()
        {
            _inventoryDirty = true;
        }

        private void HandleSelectedChanged(int _)
        {
            _inventoryDirty = true;
        }

        public void SetInteractionPrompt(string prompt)
        {
            if (_promptText == null)
            {
                return;
            }
            bool show = !string.IsNullOrEmpty(prompt);
            _promptText.gameObject.SetActive(show);
            if (show && _promptText.text != prompt)
            {
                _promptText.text = prompt;
            }
        }

        // ---------------------------------------------------------------- Build

        public void Build()
        {
            if (_root != null)
            {
                return;
            }

            _font = NinjaSkin.Font;

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            gameObject.AddComponent<GraphicRaycaster>();
            _root = (RectTransform)transform;

            BuildDamageNumbersLayer();
            BuildStarvingAlert();
            BuildMatchHeader();
            BuildVitalsPanel();
            BuildMinimap();
            BuildStatusEffects();
            BuildKillFeed();
            BuildHotbar();
            BuildHintBar();
            BuildPauseMenu();
            BuildGameOverPanel();
        }

        partial void BuildDamageNumbersLayer();
        partial void UpdateDamageNumbersLayer();
        partial void CleanupDamageNumbersLayer();

        partial void BuildMinimap();
        partial void UpdateMinimap();
        partial void CleanupMinimap();

        partial void BuildStatusEffects();
        partial void UpdateStatusEffects();
        partial void CleanupStatusEffects();

        partial void BuildKillFeed();
        partial void UpdateKillFeed();
        partial void CleanupKillFeed();

        partial void BuildStarvingAlert();
        partial void UpdateStarvingAlert();

        partial void BuildMatchHeader();
        partial void UpdateMatchHeader();

        partial void BuildPauseMenu();
        partial void UpdatePauseMenu();
        partial void CleanupPauseMenu();

        partial void BuildGameOverPanel();
        partial void UpdateGameOverPanel();

        private void BuildVitalsPanel()
        {
            RectTransform panel = _vitalsPanelRect = CreateRect("VitalsPanel", _root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -24f), new Vector2(460f, 152f));
            AddImage(panel.gameObject, PanelColor);

            BuildBarRow(panel, "HP", -18f, HealthColor, out _healthFill, out _healthFillImage, out _healthValue);
            BuildBarRow(panel, "HUNGER", -60f, HungerColor, out _hungerFill, out _hungerFillImage, out _hungerValue);

            _starvingBadge = CreateBadge(panel, "StarvingBadge", "STARVING!", new Vector2(16f, -104f), new Color(0.75f, 0.08f, 0.08f, 0.95f), out _starvingBadgeImage);
            _starvingBadge.SetActive(false);

            _coverBadge = CreateBadge(panel, "CoverBadge", "IN COVER", new Vector2(176f, -104f), new Color(0.12f, 0.45f, 0.2f, 0.95f), out _);
            _coverBadge.SetActive(false);
            NinjaSkin.AddFrame(panel);
        }

        private void BuildBarRow(RectTransform panel, string label, float y, Color fillColor, out RectTransform fill, out Image fillImage, out Text value)
        {
            Text labelText = CreateText(label + "Label", panel, label, 20, Color.white, TextAnchor.MiddleLeft);
            SetTopLeft(labelText.rectTransform, new Vector2(16f, y), new Vector2(96f, 32f));
            labelText.fontStyle = FontStyle.Bold;

            RectTransform back = CreateRect(label + "Bar", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(112f, y - 3f), new Vector2(256f, 26f));
            AddImage(back.gameObject, BarBackColor);

            fill = CreateRect("Fill", back, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);
            fillImage = AddImage(fill.gameObject, fillColor);

            value = CreateText(label + "Value", panel, "100", 20, Color.white, TextAnchor.MiddleRight);
            SetTopLeft(value.rectTransform, new Vector2(370f, y), new Vector2(76f, 32f));
        }

        private GameObject CreateBadge(RectTransform parent, string name, string label, Vector2 pos, Color color, out Image image)
        {
            RectTransform badge = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), pos, new Vector2(148f, 34f));
            image = AddImage(badge.gameObject, color);
            Text text = CreateText("Label", badge, label, 18, Color.white, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.fontStyle = FontStyle.Bold;
            return badge.gameObject;
        }

        private void BuildHotbar()
        {
            BuildHotbarSlots(InventorySystem.DefaultSlotCount);
            BuildInteractionPrompt();
        }

        private void BuildHotbarSlots(int count)
        {
            float width = count * SlotSize + (count - 1) * SlotSpacing;
            RectTransform bar = _hotbarBar = CreateRect("Hotbar", _root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 62f), new Vector2(width, SlotSize));

            _slotViews = new HotbarSlotView[count];
            for (int i = 0; i < count; i++)
            {
                RectTransform frame = CreateRect($"Slot_{i + 1}", bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(i * (SlotSize + SlotSpacing), 0f), new Vector2(SlotSize, SlotSize));
                HotbarSlotView view = new HotbarSlotView { Frame = AddImage(frame.gameObject, SlotFrameColor) };

                RectTransform inner = CreateRect("Inner", frame, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                inner.offsetMin = new Vector2(4f, 4f);
                inner.offsetMax = new Vector2(-4f, -4f);
                AddImage(inner.gameObject, SlotInnerColor);
                view.Overlay = NinjaSkin.AddFrame(frame, NinjaSkin.Cell);

                Text key = CreateText("Key", frame, ((i + 1) % 10).ToString(), 16, new Color(1f, 1f, 1f, 0.75f), TextAnchor.UpperLeft);
                SetTopLeft(key.rectTransform, new Vector2(9f, -5f), new Vector2(30f, 24f));

                RectTransform icon = CreateRect("Icon", frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 8f), new Vector2(54f, 54f));
                view.Icon = AddImage(icon.gameObject, Color.white);
                view.Icon.preserveAspect = true;
                view.Icon.enabled = false;

                view.Name = CreateText("Name", frame, "", 14, Color.white, TextAnchor.LowerCenter);
                RectTransform nameRect = view.Name.rectTransform;
                nameRect.anchorMin = new Vector2(0f, 0f);
                nameRect.anchorMax = new Vector2(1f, 0f);
                nameRect.pivot = new Vector2(0.5f, 0f);
                nameRect.anchoredPosition = new Vector2(0f, 6f);
                nameRect.sizeDelta = new Vector2(-8f, 20f);

                view.Count = CreateText("Count", frame, "", 18, Color.white, TextAnchor.UpperRight);
                view.Count.fontStyle = FontStyle.Bold;
                RectTransform countRect = view.Count.rectTransform;
                countRect.anchorMin = new Vector2(1f, 1f);
                countRect.anchorMax = new Vector2(1f, 1f);
                countRect.pivot = new Vector2(1f, 1f);
                countRect.anchoredPosition = new Vector2(-9f, -5f);
                countRect.sizeDelta = new Vector2(44f, 24f);

                _slotViews[i] = view;
            }
        }

        private void BuildInteractionPrompt()
        {
            _promptText = CreateText("InteractionPrompt", _root, "", 22, new Color(1f, 0.93f, 0.6f, 1f), TextAnchor.MiddleCenter);
            RectTransform promptRect = _promptText.rectTransform;
            promptRect.anchorMin = new Vector2(0.5f, 0f);
            promptRect.anchorMax = new Vector2(0.5f, 0f);
            promptRect.pivot = new Vector2(0.5f, 0f);
            promptRect.anchoredPosition = new Vector2(0f, 172f);
            promptRect.sizeDelta = new Vector2(1000f, 36f);
            _promptText.fontStyle = FontStyle.Bold;
            _promptText.gameObject.SetActive(false);
        }

        private void BuildHintBar()
        {
            Text hint = CreateText("ControlHints", _root,
                "WASD Move   Shift Sprint   Mouse Aim   LMB Attack / Eat Held Food   1-5 / Scroll Select Slot   E Open Chest / Swap   G Drop   Esc Pause",
                16, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter);
            RectTransform rect = hint.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 18f);
            rect.sizeDelta = new Vector2(1500f, 30f);
        }

        // ---------------------------------------------------------------- Update

        private void Update()
        {
            UpdateVitals();
            if (_inventoryDirty)
            {
                RefreshHotbar();
                _inventoryDirty = false;
            }
            UpdateMatchHeader();
            UpdateMinimap();
            UpdateStatusEffects();
            UpdateKillFeed();
            UpdateStarvingAlert();
            UpdateDamageNumbersLayer();
            UpdatePauseMenu();
            UpdateGameOverPanel();
        }

        private void UpdateVitals()
        {
            RefreshVitals(Time.unscaledTime);
        }

        /// <summary>Updates HP/Hunger bars, poison HP tint, and status badges. Public for deterministic EditMode tests.</summary>
        public void RefreshVitals(float unscaledTime = 0f)
        {
            if (_health != null)
            {
                if (_poison == null)
                {
                    _poison = _health.GetComponent<PoisonEffect>();
                }
                SetFill(_healthFill, _health.Normalized);
                SetText(_healthValue, Mathf.CeilToInt(_health.CurrentHealth).ToString());
            }

            bool isPoisoned = _poison != null && _poison.IsPoisoned && (_health == null || !_health.IsDead);
            if (_healthFillImage != null)
            {
                if (isPoisoned)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 6f);
                    _healthFillImage.color = Color.Lerp(PoisonHealthColorA, PoisonHealthColorB, pulse);
                }
                else
                {
                    _healthFillImage.color = HealthColor;
                }
            }

            if (_hungerFillImage != null && (_hunger == null || (!_hunger.IsStarving && _hunger.Normalized > LowHungerWarningThreshold)))
            {
                if (isPoisoned)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(unscaledTime * 6f);
                    _hungerFillImage.color = Color.Lerp(PoisonHungerColorA, PoisonHungerColorB, pulse);
                }
                else
                {
                    _hungerFillImage.color = HungerColor;
                }
            }

            bool starving = false;
            if (_hunger != null)
            {
                SetFill(_hungerFill, _hunger.Normalized);
                SetText(_hungerValue, Mathf.CeilToInt(_hunger.CurrentHunger).ToString());
                starving = _hunger.IsStarving && (_health == null || !_health.IsDead);
            }

            if (_starvingBadge.activeSelf != starving)
            {
                _starvingBadge.SetActive(starving);
            }
            if (starving)
            {
                Color c = _starvingBadgeImage.color;
                c.a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                _starvingBadgeImage.color = c;
            }

            bool inCover = CoverVisibilitySystem.Instance != null && CoverVisibilitySystem.Instance.IsViewerInCover
                && (_health == null || !_health.IsDead);
            if (_coverBadge.activeSelf != inCover)
            {
                _coverBadge.SetActive(inCover);
            }
        }

        private void RefreshHotbar()
        {
            // Utility Belt upgrades change the slot count after the HUD was built.
            int wanted = _inventory != null ? _inventory.SlotCount : InventorySystem.DefaultSlotCount;
            if (_slotViews.Length != wanted)
            {
                if (Application.isPlaying) Destroy(_hotbarBar.gameObject); else DestroyImmediate(_hotbarBar.gameObject);
                BuildHotbarSlots(wanted);
            }
            for (int i = 0; i < _slotViews.Length; i++)
            {
                HotbarSlotView view = _slotViews[i];
                InventorySlot slot = _inventory != null ? _inventory.GetSlot(i) : null;
                bool selected = _inventory != null && _inventory.SelectedIndex == i;
                view.Frame.color = selected ? SlotSelectedColor : SlotFrameColor;
                if (view.Overlay != null)
                {
                    view.Overlay.sprite = selected ? NinjaSkin.Panel : NinjaSkin.Cell;
                }

                if (slot == null || slot.IsEmpty)
                {
                    view.Icon.enabled = false;
                    view.Name.text = "";
                    view.Count.text = "";
                    continue;
                }

                ItemData item = slot.Item;
                view.Icon.enabled = true;
                view.Icon.sprite = item.GetIcon();
                view.Icon.color = item.GetIconColor();
                float maxScale = Mathf.Max(item.iconScale.x, item.iconScale.y, 0.01f);
                view.Icon.rectTransform.sizeDelta = new Vector2(item.iconScale.x, item.iconScale.y) / maxScale * 54f;
                view.Icon.rectTransform.localRotation = item.ItemType == ItemType.Weapon && !item.HasCustomIcon
                    ? Quaternion.Euler(0f, 0f, 45f)
                    : Quaternion.identity;
                view.Name.text = item.shortName;
                view.Count.text = slot.Count > 1 ? "x" + slot.Count : "";
            }
        }

        // ---------------------------------------------------------------- Helpers

        private static void SetFill(RectTransform fill, float normalized)
        {
            if (fill == null)
            {
                return;
            }
            Vector2 max = fill.anchorMax;
            float n = Mathf.Clamp01(normalized);
            if (!Mathf.Approximately(max.x, n))
            {
                fill.anchorMax = new Vector2(n, max.y);
            }
        }

        private static void SetText(Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image AddImage(GameObject go, Color color)
        {
            Image image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public Text CreateText(string name, Transform parent, string content, int size, Color color, TextAnchor anchor)
        {
            RectTransform rect = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 30f));
            Text text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = true;
            Shadow shadow = rect.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }

        public static void SetTopLeft(RectTransform rect, Vector2 pos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
