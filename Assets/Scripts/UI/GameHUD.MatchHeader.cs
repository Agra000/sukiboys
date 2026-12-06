using Sukiboys.Core;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.UI;

namespace Sukiboys.UI
{
    /// <summary>
    /// Top-center Hunger Games header: live MM:SS match timer starting at 00:00,
    /// remaining ALIVE counter, and a 5-second Grace/Scatter countdown pill that flashes FIGHT! when combat begins.
    /// </summary>
    public partial class GameHUD
    {
        private static readonly Color TimerPanelBg = new Color(0.05f, 0.07f, 0.06f, 0.78f);
        private static readonly Color TimerBorderColor = new Color(0.95f, 0.78f, 0.30f, 0.9f);
        private static readonly Color GraceBannerBg = new Color(0.24f, 0.16f, 0.03f, 0.88f);
        private static readonly Color FightBannerBg = new Color(0.68f, 0.10f, 0.10f, 0.94f);
        private static readonly Color StormBannerBg = new Color(0.30f, 0.14f, 0.48f, 0.85f);

        private Text _matchTimerText;
        private Text _aliveCountText;
        private GameObject _graceBannerGo;
        private Image _graceBannerBg;
        private Text _graceBannerText;

        public string MatchTimerDisplay => _matchTimerText != null ? _matchTimerText.text : "";
        public bool IsGraceBannerVisible => _graceBannerGo != null && _graceBannerGo.activeSelf;

        partial void BuildMatchHeader()
        {
            // Main top-center pill: [ 00:00  |  ALIVE 11 ]
            RectTransform border = CreateRect("MatchHeader", _root,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -14f), new Vector2(276f, 48f));
            AddImage(border.gameObject, TimerBorderColor);

            RectTransform inner = CreateRect("Inner", border, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            inner.offsetMin = new Vector2(2f, 2f);
            inner.offsetMax = new Vector2(-2f, -2f);
            AddImage(inner.gameObject, TimerPanelBg);

            _matchTimerText = CreateText("MatchTimer", inner, "00:00", 28, Color.white, TextAnchor.MiddleCenter);
            _matchTimerText.fontStyle = FontStyle.Bold;
            _matchTimerText.rectTransform.anchoredPosition = new Vector2(-56f, 0f);
            _matchTimerText.rectTransform.sizeDelta = new Vector2(124f, 40f);

            RectTransform divider = CreateRect("Divider", inner,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(12f, 0f), new Vector2(2f, 26f));
            AddImage(divider.gameObject, new Color(1f, 1f, 1f, 0.25f));

            _aliveCountText = CreateText("AliveCount", inner, "ALIVE 11", 18, new Color(0.95f, 0.86f, 0.45f, 1f), TextAnchor.MiddleCenter);
            _aliveCountText.fontStyle = FontStyle.Bold;
            _aliveCountText.rectTransform.anchoredPosition = new Vector2(72f, 0f);
            _aliveCountText.rectTransform.sizeDelta = new Vector2(114f, 34f);

            // Grace / Scatter countdown pill directly under timer
            RectTransform graceRect = CreateRect("GracePeriodBanner", _root,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), new Vector2(390f, 34f));
            _graceBannerBg = AddImage(graceRect.gameObject, GraceBannerBg);
            _graceBannerGo = graceRect.gameObject;

            _graceBannerText = CreateText("GraceLabel", graceRect, "LOOT & SCATTER!  5s", 19,
                new Color(1f, 0.90f, 0.40f, 1f), TextAnchor.MiddleCenter);
            _graceBannerText.fontStyle = FontStyle.Bold;
            Stretch(_graceBannerText.rectTransform);
            _graceBannerGo.SetActive(false);
        }

        partial void UpdateMatchHeader()
        {
            RefreshMatchHeaderVisuals();
        }

        /// <summary>Refreshes the top-center match clock, alive counter, and grace banner. Public for tests.</summary>
        public void RefreshMatchHeaderVisuals()
        {
            if (_matchTimerText == null)
            {
                return;
            }

            MatchController match = MatchController.Instance;
            float elapsed = match != null ? match.MatchElapsedTime : 0f;
            SetText(_matchTimerText, GameOverController.FormatTime(elapsed));

            if (_aliveCountText != null)
            {
                if (match != null && match.TotalCombatants > 0)
                {
                    SetText(_aliveCountText, $"ALIVE {match.AliveCount}");
                }
                else
                {
                    SetText(_aliveCountText, "ALIVE --");
                }
            }

            if (_graceBannerGo == null || match == null)
            {
                return;
            }

            bool alive = _health == null || !_health.IsDead;
            if (alive && match.IsInGracePeriod)
            {
                if (!_graceBannerGo.activeSelf) _graceBannerGo.SetActive(true);
                int sec = Mathf.CeilToInt(match.GraceTimeRemaining);
                SetText(_graceBannerText, $"LOOT & SCATTER!  {sec}s");
                _graceBannerText.color = new Color(1f, 0.90f, 0.40f, 1f);
                float pulse = 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                Color bg = GraceBannerBg;
                bg.a = GraceBannerBg.a * pulse;
                _graceBannerBg.color = bg;
            }
            else if (alive && match.FightBannerRemaining > 0f)
            {
                if (!_graceBannerGo.activeSelf) _graceBannerGo.SetActive(true);
                SetText(_graceBannerText, "FIGHT!");
                _graceBannerText.color = Color.white;
                _graceBannerBg.color = FightBannerBg;
            }
            else if (alive && TryGetStormBanner(out string stormLabel, out Color stormBg))
            {
                if (!_graceBannerGo.activeSelf) _graceBannerGo.SetActive(true);
                SetText(_graceBannerText, stormLabel);
                _graceBannerText.color = Color.white;
                _graceBannerBg.color = stormBg;
            }
            else if (_graceBannerGo.activeSelf)
            {
                _graceBannerGo.SetActive(false);
            }
        }

        /// <summary>Storm status for the banner under the match clock, reusing the grace banner slot.</summary>
        private bool TryGetStormBanner(out string label, out Color bg)
        {
            StormZone storm = StormZone.Instance;
            label = null;
            bg = StormBannerBg;
            if (storm == null || !storm.IsRunning)
            {
                return false;
            }

            bool outside = _health != null && !storm.IsInside(_health.transform.position);
            string time = GameOverController.FormatTime(Mathf.Ceil(storm.StepTimeRemaining));
            if (outside)
            {
                label = "OUTSIDE THE ZONE! GET IN!";
                float pulse = 0.70f + 0.30f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
                bg = FightBannerBg;
                bg.a *= pulse;
            }
            else if (storm.IsFinished)
            {
                label = "FINAL ZONE CLOSED";
            }
            else if (storm.IsShrinking)
            {
                label = $"ZONE CLOSING!  {time}";
            }
            else
            {
                label = $"ZONE SHRINKS IN  {time}";
            }
            return true;
        }
    }
}
