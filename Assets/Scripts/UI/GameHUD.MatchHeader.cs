using Sukiboys.Core;
using Sukiboys.Items;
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
        private static readonly Color AirDropBorderColor = new Color(1.00f, 0.84f, 0.24f, 0.95f);
        private static readonly Color AirDropIncomingBg = new Color(0.56f, 0.18f, 0.05f, 0.92f);
        private static readonly Color AirDropLandedBg = new Color(0.38f, 0.12f, 0.06f, 0.90f);
        private static readonly Color AirDropClaimedBg = new Color(0.14f, 0.24f, 0.14f, 0.88f);

        private Text _matchTimerText;
        private Text _aliveCountText;
        private RectTransform _graceBannerRect;
        private GameObject _graceBannerGo;
        private Image _graceBannerBg;
        private Text _graceBannerText;

        private RectTransform _airDropBannerRect;
        private GameObject _airDropBannerGo;
        private Image _airDropBannerBg;
        private Text _airDropBannerText;

        private GameObject _countdownOverlayGo;
        private Text _countdownNumberText;
        private Text _countdownSubText;

        public string MatchTimerDisplay => _matchTimerText != null ? _matchTimerText.text : "";
        public bool IsGraceBannerVisible => _graceBannerGo != null && _graceBannerGo.activeSelf;
        public RectTransform ZoneBannerRect => _graceBannerRect;
        public RectTransform AirDropBannerRect => _airDropBannerRect;
        public bool IsAirDropBannerVisible => _airDropBannerGo != null && _airDropBannerGo.activeSelf;
        public string AirDropBannerDisplay => _airDropBannerText != null ? _airDropBannerText.text : "";
        public bool IsCountdownOverlayVisible => _countdownOverlayGo != null && _countdownOverlayGo.activeSelf;
        public string CountdownOverlayDisplay => _countdownNumberText != null ? _countdownNumberText.text : "";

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
            NinjaSkin.AddFrame(border);

            // Grace / Scatter / Storm Zone countdown pill directly under timer
            _graceBannerRect = CreateRect("GracePeriodBanner", _root,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -68f), new Vector2(390f, 34f));
            _graceBannerBg = AddImage(_graceBannerRect.gameObject, GraceBannerBg);
            _graceBannerGo = _graceBannerRect.gameObject;

            _graceBannerText = CreateText("GraceLabel", _graceBannerRect, "LOOT & SCATTER!  5s", 19,
                new Color(1f, 0.90f, 0.40f, 1f), TextAnchor.MiddleCenter);
            _graceBannerText.fontStyle = FontStyle.Bold;
            Stretch(_graceBannerText.rectTransform);
            _graceBannerGo.SetActive(false);

            // Air Drop alert banner positioned directly beneath the Zone alert banner
            _airDropBannerRect = CreateRect("AirDropAlertBanner", _root,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -108f), new Vector2(460f, 32f));
            AddImage(_airDropBannerRect.gameObject, AirDropBorderColor);
            _airDropBannerGo = _airDropBannerRect.gameObject;

            RectTransform dropInner = CreateRect("Inner", _airDropBannerRect, Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            dropInner.offsetMin = new Vector2(2f, 2f);
            dropInner.offsetMax = new Vector2(-2f, -2f);
            _airDropBannerBg = AddImage(dropInner.gameObject, AirDropIncomingBg);

            _airDropBannerText = CreateText("AirDropLabel", dropInner, "AIR DROP INCOMING!", 16,
                new Color(1f, 0.94f, 0.56f, 1f), TextAnchor.MiddleCenter);
            _airDropBannerText.fontStyle = FontStyle.Bold;
            Stretch(_airDropBannerText.rectTransform);
            _airDropBannerGo.SetActive(false);

            // Center-screen 3-2-1-GO! pre-match countdown overlay
            RectTransform cdRoot = CreateRect("PreMatchCountdownOverlay", _root,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 36f), new Vector2(420f, 200f));
            _countdownOverlayGo = cdRoot.gameObject;

            _countdownNumberText = CreateText("CountdownNumber", cdRoot, "3", 118,
                new Color(1f, 0.90f, 0.34f, 1f), TextAnchor.MiddleCenter);
            _countdownNumberText.fontStyle = FontStyle.Bold;
            _countdownNumberText.rectTransform.anchoredPosition = new Vector2(0f, 16f);
            _countdownNumberText.rectTransform.sizeDelta = new Vector2(360f, 140f);
            Outline cdOutline = _countdownNumberText.gameObject.AddComponent<Outline>();
            cdOutline.effectColor = new Color(0.05f, 0.04f, 0.02f, 0.96f);
            cdOutline.effectDistance = new Vector2(3.5f, -3.5f);

            _countdownSubText = CreateText("CountdownSub", cdRoot, "GET READY!", 26,
                Color.white, TextAnchor.MiddleCenter);
            _countdownSubText.fontStyle = FontStyle.Bold;
            _countdownSubText.rectTransform.anchoredPosition = new Vector2(0f, -68f);
            _countdownSubText.rectTransform.sizeDelta = new Vector2(360f, 40f);
            Outline subOutline = _countdownSubText.gameObject.AddComponent<Outline>();
            subOutline.effectColor = new Color(0.05f, 0.04f, 0.02f, 0.95f);
            subOutline.effectDistance = new Vector2(2f, -2f);

            _countdownOverlayGo.SetActive(false);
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

            if (_graceBannerGo != null && match != null)
            {
                bool alive = _health == null || !_health.IsDead;
                if (GameplayState.IsActive && alive && match.IsInPreMatchCountdown)
                {
                    if (!_graceBannerGo.activeSelf) _graceBannerGo.SetActive(true);
                    int cdNum = match.CountdownDisplayNumber;
                    SetText(_graceBannerText, $"STARTING IN  {cdNum}...");
                    _graceBannerText.color = new Color(1f, 0.92f, 0.42f, 1f);
                    _graceBannerBg.color = GraceBannerBg;
                }
                else if (GameplayState.IsActive && alive && match.IsInGracePeriod)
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

            RefreshCountdownOverlay(match);
            RefreshAirDropBanner();
        }

        private void RefreshCountdownOverlay(MatchController match)
        {
            if (_countdownOverlayGo == null)
            {
                return;
            }

            bool alive = GameplayState.IsActive && (_health == null || !_health.IsDead);
            if (alive && match != null && match.IsInPreMatchCountdown)
            {
                if (!_countdownOverlayGo.activeSelf) _countdownOverlayGo.SetActive(true);
                int num = match.CountdownDisplayNumber;
                SetText(_countdownNumberText, num.ToString());
                _countdownNumberText.color = new Color(1f, 0.90f, 0.34f, 1f);
                SetText(_countdownSubText, "GET READY!");
                _countdownSubText.color = Color.white;

                float frac = match.CountdownRemaining - Mathf.Floor(match.CountdownRemaining);
                float pop = 1f + 0.28f * Mathf.Pow(frac, 2f);
                _countdownNumberText.rectTransform.localScale = new Vector3(pop, pop, 1f);
            }
            else if (alive && match != null && match.GoBannerRemaining > 0f)
            {
                if (!_countdownOverlayGo.activeSelf) _countdownOverlayGo.SetActive(true);
                SetText(_countdownNumberText, "GO!");
                _countdownNumberText.color = new Color(0.42f, 1f, 0.44f, 1f);
                SetText(_countdownSubText, "RUN FOR THE CHESTS!");
                _countdownSubText.color = new Color(1f, 0.92f, 0.45f, 1f);

                float t = Mathf.Clamp01(match.GoBannerRemaining / MatchController.DefaultGoBannerSeconds);
                float pop = 1f + 0.25f * t;
                _countdownNumberText.rectTransform.localScale = new Vector3(pop, pop, 1f);
            }
            else if (_countdownOverlayGo.activeSelf)
            {
                _countdownOverlayGo.SetActive(false);
            }
        }

        private void RefreshAirDropBanner()
        {
            if (_airDropBannerGo == null)
            {
                return;
            }

            bool alive = _health == null || !_health.IsDead;
            AirDropManager mgr = AirDropManager.Instance;
            AirDropCrate activeDrop = mgr != null ? mgr.ActiveDrop : null;
            if (activeDrop == null)
            {
                var allDrops = Sukiboys.Items.AirDropCrate.All;
                for (int i = 0; i < allDrops.Count; i++)
                {
                    if (allDrops[i] != null && !allDrops[i].IsOpen)
                    {
                        activeDrop = allDrops[i];
                        break;
                    }
                }
            }

            if (alive && activeDrop != null && !activeDrop.IsOpen)
            {
                if (!_airDropBannerGo.activeSelf) _airDropBannerGo.SetActive(true);
                string locInfo = FormatDropDirectionAndDistance(activeDrop.transform.position);
                float pulse = 0.78f + 0.22f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5.5f));

                if (activeDrop.IsDescending)
                {
                    SetText(_airDropBannerText, $"AIR DROP INCOMING!  (Legendary) {locInfo}");
                    _airDropBannerText.color = new Color(1f, 0.94f, 0.56f, 1f);
                    Color bg = AirDropIncomingBg;
                    bg.a *= pulse;
                    _airDropBannerBg.color = bg;
                }
                else
                {
                    SetText(_airDropBannerText, $"AIR DROP LANDED!  {locInfo} - Check Map!");
                    _airDropBannerText.color = Color.white;
                    Color bg = AirDropLandedBg;
                    bg.a *= pulse;
                    _airDropBannerBg.color = bg;
                }
            }
            else if (alive && mgr != null && mgr.ClaimBannerRemaining > 0f)
            {
                if (!_airDropBannerGo.activeSelf) _airDropBannerGo.SetActive(true);
                string claimer = mgr.LastClaimedByName;
                SetText(_airDropBannerText, string.IsNullOrEmpty(claimer)
                    ? "AIR DROP OPENED!"
                    : $"AIR DROP CLAIMED BY {claimer.ToUpperInvariant()}!");
                _airDropBannerText.color = new Color(0.86f, 1f, 0.72f, 1f);
                _airDropBannerBg.color = AirDropClaimedBg;
            }
            else if (_airDropBannerGo.activeSelf)
            {
                _airDropBannerGo.SetActive(false);
            }
        }

        private string FormatDropDirectionAndDistance(Vector3 dropPos)
        {
            if (_health == null)
            {
                return "";
            }
            Vector2 delta = (Vector2)dropPos - (Vector2)_health.transform.position;
            int dist = Mathf.RoundToInt(delta.magnitude);
            if (dist < 3)
            {
                return "(Nearby)";
            }

            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            string[] dirs = { "E", "NE", "N", "NW", "W", "SW", "S", "SE" };
            int idx = Mathf.RoundToInt(angle / 45f) % 8;
            return $"{dist}m {dirs[idx]}";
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
