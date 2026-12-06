using Sukiboys.Audio;
using Sukiboys.Progression;
using Sukiboys.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Game Over overlay: dims the screen and shows the cause of death, survival time and a Play Again button.
    /// </summary>
    public partial class GameHUD
    {
        private const float GameOverFadeSeconds = 0.5f;

        private CanvasGroup _gameOverGroup;
        private Text _gameOverTitle;
        private Text _gameOverCause;
        private Text _gameOverTime;
        private Text _gameOverPoints;

        partial void BuildGameOverPanel()
        {
            RectTransform panel = CreateRect("GameOverPanel", _root, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(panel);
            AddImage(panel.gameObject, new Color(0f, 0f, 0f, 0.7f));
            _gameOverGroup = panel.gameObject.AddComponent<CanvasGroup>();

            _gameOverTitle = CreateText("Title", panel, "GAME OVER", 96, new Color(0.92f, 0.2f, 0.2f, 1f), TextAnchor.MiddleCenter);
            _gameOverTitle.fontStyle = FontStyle.Bold;
            _gameOverTitle.rectTransform.anchoredPosition = new Vector2(0f, 150f);
            _gameOverTitle.rectTransform.sizeDelta = new Vector2(1000f, 120f);

            _gameOverCause = CreateText("Cause", panel, "", 34, Color.white, TextAnchor.MiddleCenter);
            _gameOverCause.rectTransform.anchoredPosition = new Vector2(0f, 50f);
            _gameOverCause.rectTransform.sizeDelta = new Vector2(1200f, 50f);

            _gameOverTime = CreateText("SurvivalTime", panel, "", 26, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleCenter);
            _gameOverTime.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            _gameOverTime.rectTransform.sizeDelta = new Vector2(800f, 40f);

            _gameOverPoints = CreateText("SkillPoints", panel, "", 26, new Color(1f, 0.84f, 0.22f, 1f), TextAnchor.MiddleCenter);
            _gameOverPoints.rectTransform.anchoredPosition = new Vector2(0f, -40f);
            _gameOverPoints.rectTransform.sizeDelta = new Vector2(900f, 36f);

            RectTransform buttonRect = CreateRect("PlayAgainButton", panel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -110f), new Vector2(320f, 72f));
            Image buttonImage = AddImage(buttonRect.gameObject, new Color(0.85f, 0.65f, 0.2f, 1f));
            buttonImage.raycastTarget = true;
            Button button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            NinjaSkin.SkinButton(button, buttonImage);
            button.onClick.AddListener(() =>
            {
                if (GameOverController.Instance != null)
                {
                    GameOverController.Instance.Restart();
                }
            });

            Text buttonLabel = CreateText("Label", buttonRect, "PLAY AGAIN", 30, new Color(0.1f, 0.08f, 0.05f, 1f), TextAnchor.MiddleCenter);
            buttonLabel.fontStyle = FontStyle.Bold;
            Stretch(buttonLabel.rectTransform);

            Text hint = CreateText("RestartHint", panel, "Press R or Enter to restart  -  U for upgrades", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
            hint.rectTransform.anchoredPosition = new Vector2(0f, -180f);
            hint.rectTransform.sizeDelta = new Vector2(800f, 30f);

            SetGameOverVisible(0f);
        }

        partial void UpdateGameOverPanel()
        {
            GameOverController controller = GameOverController.Instance;
            if (_gameOverGroup == null || controller == null || !controller.IsOverlayVisible)
            {
                if (_gameOverGroup != null && _gameOverGroup.alpha > 0f)
                {
                    SetGameOverVisible(0f);
                }
                return;
            }

            if (_gameOverGroup.alpha <= 0f)
            {
                EnsureEventSystem();
                if (_gameOverTitle != null)
                {
                    SetText(_gameOverTitle, controller.IsVictory ? "VICTORY!" : "GAME OVER");
                    _gameOverTitle.color = controller.IsVictory
                        ? new Color(1f, 0.84f, 0.22f, 1f)
                        : new Color(0.92f, 0.2f, 0.2f, 1f);
                }
                SetText(_gameOverCause, controller.DeathSummary);
                SetText(_gameOverTime, (controller.IsVictory ? "Match Time " : "Survived ") + GameOverController.FormatTime(controller.SurvivalTime));
                int earned = PlayerProgression.LastMatchPoints;
                SetText(_gameOverPoints, $"+{earned} skill point{(earned == 1 ? "" : "s")}  -  {PlayerProgression.Points} to spend");
                SetInteractionPrompt(null);
                if (!controller.IsVictory)
                {
                    GameAudioManager.PlayGameOverSting();
                }
            }

            float alpha = Mathf.MoveTowards(_gameOverGroup.alpha, 1f, Time.unscaledDeltaTime / GameOverFadeSeconds);
            SetGameOverVisible(Mathf.Max(alpha, 0.01f));
        }

        private void SetGameOverVisible(float alpha)
        {
            _gameOverGroup.alpha = alpha;
            bool visible = alpha > 0f;
            _gameOverGroup.interactable = visible;
            _gameOverGroup.blocksRaycasts = visible;
            if (_gameOverGroup.gameObject.activeSelf != visible)
            {
                _gameOverGroup.gameObject.SetActive(visible);
            }
        }

        /// <summary>The Play Again button needs an EventSystem driven by the New Input System.</summary>
        internal static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }
            GameObject go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
