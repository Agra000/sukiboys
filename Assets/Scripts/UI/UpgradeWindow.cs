using Sukiboys.Audio;
using Sukiboys.Progression;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Skill upgrade window, drawn over the title shaft's machinery wall. Opened with U from the title
    /// screen or the Game Over screen; U or Esc closes it. Click "+" or press 1-6 to buy a level.
    /// </summary>
    public class UpgradeWindow : MonoBehaviour
    {
        private const float Tile = 64f;
        private static readonly Color Gold = new Color(1f, 0.84f, 0.22f, 1f);
        private static readonly Color PipEmpty = new Color(1f, 1f, 1f, 0.15f);
        private static readonly Color PlusOff = new Color(0.35f, 0.35f, 0.38f, 1f);

        private static int _lastToggleFrame = -10;

        public static UpgradeWindow Current { get; private set; }
        public static bool IsOpen => Current != null;

        /// <summary>True on the frame the window opened or closed and the next, so that input isn't reused.</summary>
        public static bool ToggledRecently => Time.frameCount - _lastToggleFrame <= 1;

        private RawImage _wall;
        private Text _points;
        private Row[] _rows;

        private class Row
        {
            public Image[] Pips;
            public Image PlusImage;
        }

        public static UpgradeWindow Open()
        {
            if (Current != null)
            {
                return Current;
            }
            _lastToggleFrame = Time.frameCount;
            Current = new GameObject("UpgradeWindow").AddComponent<UpgradeWindow>();
            Current.Build();
            if (Application.isPlaying)
            {
                GameHUD.EnsureEventSystem(); // the + buttons need one; the title screen has none yet
            }
            return Current;
        }

        public static void Close()
        {
            if (Current == null)
            {
                return;
            }
            _lastToggleFrame = Time.frameCount;
            GameObject go = Current.gameObject;
            Current = null;
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
        }

        /// <summary>U toggles the window, Esc closes it. Safe to call from several scripts in one frame.</summary>
        public static void PollToggleKey()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || Time.frameCount == _lastToggleFrame)
            {
                return;
            }
            if (keyboard.uKey.wasPressedThisFrame)
            {
                if (IsOpen) Close(); else Open();
            }
            else if (IsOpen && keyboard.escapeKey.wasPressedThisFrame)
            {
                Close();
            }
        }

        public void Buy(UpgradeSkill skill)
        {
            if (PlayerProgression.TryUpgrade(skill))
            {
                GameAudioManager.PlayButtonClick();
            }
            Refresh();
        }

        private void Update()
        {
            PollToggleKey();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && Current == this)
            {
                for (int i = 0; i < _rows.Length; i++)
                {
                    if (keyboard[Key.Digit1 + i].wasPressedThisFrame || keyboard[Key.Numpad1 + i].wasPressedThisFrame)
                    {
                        Buy((UpgradeSkill)i);
                    }
                }
            }
            if (_wall != null)
            {
                Vector2 tiles = TitleShaftView.ScreenTileCounts(_wall.rectTransform.rect.size);
                _wall.uvRect = new Rect(0f, 0f, tiles.x, tiles.y);
            }
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Build()
        {
            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120; // above the HUD (and Game Over) and the title (100)
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            gameObject.AddComponent<GraphicRaycaster>();
            Transform root = transform;
            Font font = TitleScreenController.ResolveTitleFont();

            _wall = New<RawImage>(root, "MachineryWall");
            Stretch(_wall.rectTransform);
            _wall.texture = TitleShaftView.WallPanelTexture();
            _wall.color = new Color(0.6f, 0.6f, 0.65f, 1f);
            _wall.uvRect = new Rect(0f, 0f, 1920f / Tile, 1080f / Tile);
            _wall.raycastTarget = true; // swallow clicks so nothing underneath reacts

            Image panel = New<Image>(root, "Panel");
            panel.rectTransform.sizeDelta = new Vector2(1000f, 860f);
            panel.color = new Color(0.06f, 0.06f, 0.08f, 0.9f);
            Outline border = panel.gameObject.AddComponent<Outline>();
            border.effectColor = new Color(0.55f, 0.58f, 0.62f, 1f);
            border.effectDistance = new Vector2(4f, -4f);

            Label(panel.transform, "Header", "UPGRADES", font, 64, Color.white, new Vector2(0f, 370f), new Vector2(900f, 80f), TextAnchor.MiddleCenter);
            _points = Label(panel.transform, "Points", "", font, 32, Gold, new Vector2(0f, 305f), new Vector2(900f, 44f), TextAnchor.MiddleCenter);

            _rows = new Row[PlayerProgression.SkillCount];
            for (int i = 0; i < _rows.Length; i++)
            {
                _rows[i] = BuildRow(panel.transform, (UpgradeSkill)i, i, font);
            }

            Label(panel.transform, "Footer", "Click + or press 1-6 to upgrade  ·  U or Esc to close", font, 22,
                new Color(1f, 1f, 1f, 0.6f), new Vector2(0f, -385f), new Vector2(900f, 36f), TextAnchor.MiddleCenter);

            Button close = MakeButton(panel.transform, "Close", "X", font, new Vector2(455f, 385f), new Vector2(56f, 56f), new Color(0.6f, 0.2f, 0.2f, 1f));
            close.onClick.AddListener(Close);

            Refresh();
        }

        private Row BuildRow(Transform panel, UpgradeSkill skill, int index, Font font)
        {
            float y = 220f - index * 96f;
            Image back = New<Image>(panel, "Row_" + skill);
            back.rectTransform.anchoredPosition = new Vector2(0f, y);
            back.rectTransform.sizeDelta = new Vector2(920f, 84f);
            back.color = new Color(1f, 1f, 1f, 0.06f);
            Transform row = back.transform;

            Image icon = New<Image>(row, "Icon");
            icon.sprite = Resources.Load<Sprite>("Progression/" + skill);
            icon.preserveAspect = true;
            icon.rectTransform.anchoredPosition = new Vector2(-410f, 0f);
            icon.rectTransform.sizeDelta = new Vector2(64f, 64f);

            Label(row, "Key", (index + 1).ToString(), font, 18, new Color(1f, 1f, 1f, 0.5f), new Vector2(-450f, 28f), new Vector2(24f, 24f), TextAnchor.MiddleCenter);
            Label(row, "Name", PlayerProgression.DisplayName(skill), font, 30, Color.white, new Vector2(-165f, 14f), new Vector2(420f, 40f), TextAnchor.MiddleLeft);
            Label(row, "Description", PlayerProgression.Describe(skill), font, 18, new Color(1f, 1f, 1f, 0.65f), new Vector2(-165f, -20f), new Vector2(420f, 30f), TextAnchor.MiddleLeft);

            Row r = new Row { Pips = new Image[PlayerProgression.MaxLevel] };
            for (int p = 0; p < r.Pips.Length; p++)
            {
                Image pip = New<Image>(row, "Pip");
                pip.rectTransform.anchoredPosition = new Vector2(150f + p * 40f, 0f);
                pip.rectTransform.sizeDelta = new Vector2(28f, 28f);
                r.Pips[p] = pip;
            }

            Button plus = MakeButton(row, "Plus", "+", font, new Vector2(410f, 0f), new Vector2(64f, 64f), Gold);
            plus.onClick.AddListener(() => Buy(skill));
            r.PlusImage = plus.GetComponent<Image>();
            return r;
        }

        private void Refresh()
        {
            if (_points == null)
            {
                return;
            }
            int points = PlayerProgression.Points;
            _points.text = $"Skill points: {points}";
            for (int i = 0; i < _rows.Length; i++)
            {
                UpgradeSkill skill = (UpgradeSkill)i;
                int level = PlayerProgression.GetLevel(skill);
                for (int p = 0; p < _rows[i].Pips.Length; p++)
                {
                    _rows[i].Pips[p].color = p < level ? Gold : PipEmpty;
                }
                _rows[i].PlusImage.color = PlayerProgression.CanUpgrade(skill) ? Gold : PlusOff;
            }
        }

        private static Button MakeButton(Transform parent, string name, string text, Font font, Vector2 pos, Vector2 size, Color color)
        {
            Image image = New<Image>(parent, name);
            image.rectTransform.anchoredPosition = pos;
            image.rectTransform.sizeDelta = size;
            image.color = color;
            image.raycastTarget = true;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text label = Label(image.transform, "Label", text, font, 40, new Color(0.1f, 0.08f, 0.05f, 1f), Vector2.zero, size, TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            return button;
        }

        private static Text Label(Transform parent, string name, string text, Font font, int size, Color color, Vector2 pos, Vector2 box, TextAnchor anchor)
        {
            Text label = New<Text>(parent, name);
            label.text = text;
            label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.raycastTarget = false;
            label.rectTransform.anchoredPosition = pos;
            label.rectTransform.sizeDelta = box;
            return label;
        }

        private static T New<T>(Transform parent, string name) where T : Graphic
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            T graphic = go.AddComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
