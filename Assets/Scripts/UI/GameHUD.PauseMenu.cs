using Sukiboys.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Top-left HUD Pause button (placed directly to the right of the HP/Vitals panel)
    /// and centered Pause Menu popup offering Resume, Restart, and Back to Main Menu.
    /// </summary>
    public partial class GameHUD
    {
        private const float PauseButtonSize = 48f;
        private const float PauseButtonX = 496f; // VitalsPanel is x=24..484 -> 12px clean gap
        private const float PauseButtonY = -24f; // flush top-aligned with VitalsPanel

        private static readonly Color PauseBtnBorderColor = new Color(0.95f, 0.78f, 0.30f, 0.85f);
        private static readonly Color PauseBtnBgColor = new Color(0.05f, 0.07f, 0.06f, 0.84f);
        private static readonly Color PauseBackdropColor = new Color(0f, 0f, 0f, 0.68f);
        private static readonly Color PauseCardBgColor = new Color(0.06f, 0.08f, 0.07f, 0.96f);
        private static readonly Color PauseTitleColor = new Color(1f, 0.86f, 0.32f, 1f);
        private static readonly Color ResumeBtnColor = new Color(0.88f, 0.68f, 0.22f, 1f);
        private static readonly Color RestartBtnColor = new Color(0.18f, 0.30f, 0.23f, 1f);
        private static readonly Color MainMenuBtnColor = new Color(0.48f, 0.16f, 0.16f, 1f);

        private RectTransform _pauseButtonRect;
        private GameObject _pauseButtonGo;
        private GameObject _pauseMenuGo;
        private CanvasGroup _pauseMenuGroup;

        public RectTransform PauseButtonRect => _pauseButtonRect;
        public bool IsPauseButtonVisible => _pauseButtonGo != null && _pauseButtonGo.activeSelf;
        public bool IsPauseMenuVisible => _pauseMenuGo != null && _pauseMenuGo.activeSelf;

        partial void BuildPauseMenu()
        {
            if (Application.isPlaying)
            {
                EnsureEventSystem();
            }

            // 1. Sleek HUD Pause button directly to the right of the HP / Vitals panel.
            _pauseButtonRect = CreateRect(
                "PauseButton",
                _root,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(PauseButtonX, PauseButtonY),
                new Vector2(PauseButtonSize, PauseButtonSize)
            );
            _pauseButtonGo = _pauseButtonRect.gameObject;
            Image borderImg = AddImage(_pauseButtonGo, PauseBtnBorderColor);
            borderImg.raycastTarget = true;

            RectTransform btnInner = CreateRect(
                "Inner",
                _pauseButtonRect,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero
            );
            btnInner.offsetMin = new Vector2(2f, 2f);
            btnInner.offsetMax = new Vector2(-2f, -2f);
            Image bgImg = AddImage(btnInner.gameObject, PauseBtnBgColor);
            bgImg.raycastTarget = true;

            // Classic two-bar "||" pause icon
            RectTransform barL = CreateRect(
                "BarLeft",
                btnInner,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(-6f, 0f),
                new Vector2(6f, 20f)
            );
            AddImage(barL.gameObject, Color.white);

            RectTransform barR = CreateRect(
                "BarRight",
                btnInner,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(6f, 0f),
                new Vector2(6f, 20f)
            );
            AddImage(barR.gameObject, Color.white);

            Button hudPauseBtn = _pauseButtonGo.AddComponent<Button>();
            hudPauseBtn.targetGraphic = borderImg;
            hudPauseBtn.colors = BuildButtonColors(PauseBtnBorderColor);
            NinjaSkin.SkinButton(hudPauseBtn, borderImg);
            if (borderImg.sprite != null)
            {
                bgImg.enabled = false; // the wood button replaces the code-drawn fill
            }
            hudPauseBtn.onClick.AddListener(() =>
            {
                if (PauseController.Instance != null)
                {
                    PauseController.Instance.Pause();
                }
            });

            // 2. Centered Pause Menu Popup (dimmed full-screen backdrop + gold-bordered card).
            RectTransform backdrop = CreateRect(
                "PauseMenuPanel",
                _root,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero
            );
            Stretch(backdrop);
            Image backdropImg = AddImage(backdrop.gameObject, PauseBackdropColor);
            backdropImg.raycastTarget = true; // swallow world clicks while paused
            _pauseMenuGo = backdrop.gameObject;
            _pauseMenuGroup = _pauseMenuGo.AddComponent<CanvasGroup>();

            RectTransform cardBorder = CreateRect(
                "PauseCard",
                backdrop,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(430f, 396f)
            );
            AddImage(cardBorder.gameObject, PauseBtnBorderColor);

            RectTransform card = CreateRect(
                "Inner",
                cardBorder,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero
            );
            card.offsetMin = new Vector2(3f, 3f);
            card.offsetMax = new Vector2(-3f, -3f);
            AddImage(card.gameObject, PauseCardBgColor);
            NinjaSkin.AddFrame(cardBorder);

            Text title = CreateText("Title", card, "PAUSED", 46, PauseTitleColor, TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.anchoredPosition = new Vector2(0f, 134f);
            title.rectTransform.sizeDelta = new Vector2(360f, 58f);

            Text subtitle = CreateText("Subtitle", card, "Press Esc to resume", 17, new Color(1f, 1f, 1f, 0.65f), TextAnchor.MiddleCenter);
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, 92f);
            subtitle.rectTransform.sizeDelta = new Vector2(360f, 26f);

            CreatePauseActionButton(
                card,
                "ResumeButton",
                "RESUME",
                new Vector2(0f, 26f),
                ResumeBtnColor,
                new Color(0.10f, 0.08f, 0.04f, 1f),
                24,
                () => PauseController.Instance?.Resume()
            );

            CreatePauseActionButton(
                card,
                "RestartButton",
                "RESTART",
                new Vector2(0f, -52f),
                RestartBtnColor,
                Color.white,
                22,
                () => PauseController.Instance?.RestartMatch()
            );

            CreatePauseActionButton(
                card,
                "MainMenuButton",
                "BACK TO MAIN MENU",
                new Vector2(0f, -130f),
                MainMenuBtnColor,
                Color.white,
                20,
                () => PauseController.Instance?.ReturnToMainMenu()
            );

            SetPauseMenuVisible(false);
        }

        partial void UpdatePauseMenu()
        {
            RefreshPauseMenuVisuals();
        }

        partial void CleanupPauseMenu()
        {
            _pauseButtonRect = null;
            _pauseButtonGo = null;
            _pauseMenuGo = null;
            _pauseMenuGroup = null;
        }

        /// <summary>Updates Pause button and Pause Menu popup visibility. Public for EditMode tests.</summary>
        public void RefreshPauseMenuVisuals()
        {
            bool paused = PauseController.IsPaused;
            if (_pauseMenuGo != null && _pauseMenuGo.activeSelf != paused)
            {
                if (paused && Application.isPlaying)
                {
                    EnsureEventSystem();
                }
                SetPauseMenuVisible(paused);
            }

            if (_pauseButtonGo != null)
            {
                bool gameOver = GameOverController.Instance != null && GameOverController.Instance.IsGameOver;
                bool showButton = !paused
                    && !gameOver
                    && !TitleScreenController.IsShowing
                    && !UpgradeWindow.IsOpen
                    && GameplayState.IsActive;
                if (_pauseButtonGo.activeSelf != showButton)
                {
                    _pauseButtonGo.SetActive(showButton);
                }
            }
        }

        private void SetPauseMenuVisible(bool visible)
        {
            if (_pauseMenuGroup != null)
            {
                _pauseMenuGroup.alpha = visible ? 1f : 0f;
                _pauseMenuGroup.interactable = visible;
                _pauseMenuGroup.blocksRaycasts = visible;
            }
            if (_pauseMenuGo != null && _pauseMenuGo.activeSelf != visible)
            {
                _pauseMenuGo.SetActive(visible);
            }
        }

        private Button CreatePauseActionButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 pos,
            Color bgColor,
            Color textColor,
            int fontSize,
            UnityEngine.Events.UnityAction onClick)
        {
            RectTransform btnRect = CreateRect(
                name,
                parent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                pos,
                new Vector2(324f, 58f)
            );
            Image img = AddImage(btnRect.gameObject, bgColor);
            img.raycastTarget = true;

            Button button = btnRect.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.colors = BuildButtonColors(bgColor);
            NinjaSkin.SkinButton(button, img);
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            Text txt = CreateText("Label", btnRect, label, fontSize, textColor, TextAnchor.MiddleCenter);
            txt.fontStyle = FontStyle.Bold;
            Stretch(txt.rectTransform);
            return button;
        }

        private static ColorBlock BuildButtonColors(Color baseColor)
        {
            ColorBlock cb = ColorBlock.defaultColorBlock;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.14f, 1.14f, 1.14f, 1f);
            cb.pressedColor = new Color(0.80f, 0.80f, 0.80f, 1f);
            cb.selectedColor = cb.highlightedColor;
            cb.fadeDuration = 0.08f;
            return cb;
        }
    }
}
