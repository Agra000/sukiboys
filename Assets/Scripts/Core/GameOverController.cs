using System;
using Sukiboys.Audio;
using Sukiboys.Combat;
using Sukiboys.Movement;
using Sukiboys.Progression;
using Sukiboys.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Sukiboys.Core
{
    /// <summary>
    /// Watches the Player's HealthSystem. On death it freezes gameplay, records how the player died and
    /// how long they survived, and lets the HUD show the Game Over screen. R / Enter (or the button) restarts.
    /// </summary>
    public class GameOverController : MonoBehaviour
    {
        [Tooltip("Seconds between the player dying and the Game Over screen appearing (lets the death animation play).")]
        [SerializeField] private float overlayDelay = 1.2f;

        private HealthSystem _playerHealth;
        private TopDownMover _playerMover;
        private float _startTime;
        private float _gameOverTime;

        public static GameOverController Instance { get; private set; }

        public bool IsGameOver { get; private set; }
        public bool IsVictory { get; private set; }
        public float SurvivalTime { get; private set; }
        public string DeathSummary { get; private set; } = "";
        public float OverlayDelay => overlayDelay;

        /// <summary>True once the post-death delay has passed and the Game Over screen should be visible.</summary>
        public bool IsOverlayVisible => IsGameOver && Time.unscaledTime - _gameOverTime >= overlayDelay;

        public event Action OnGameOver;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            Unbind();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Bind(GameObject player)
        {
            Unbind();
            Instance = this;
            if (player == null)
            {
                return;
            }

            _playerHealth = player.GetComponent<HealthSystem>();
            _playerMover = player.GetComponent<TopDownMover>();
            if (_playerHealth != null)
            {
                _playerHealth.OnDied += HandlePlayerDied;
            }

            IsGameOver = false;
            IsVictory = false;
            DeathSummary = "";
            SurvivalTime = 0f;
            _startTime = Time.time;
        }

        private void Unbind()
        {
            if (_playerHealth != null)
            {
                _playerHealth.OnDied -= HandlePlayerDied;
            }
            _playerHealth = null;
            _playerMover = null;
        }

        private void HandlePlayerDied(DamageInfo info)
        {
            if (IsGameOver)
            {
                return;
            }

            IsGameOver = true;
            IsVictory = false;
            SurvivalTime = MatchController.Instance != null
                ? MatchController.Instance.MatchElapsedTime
                : Mathf.Max(0f, Time.time - _startTime);
            DeathSummary = DescribeDeath(info);
            _gameOverTime = Time.unscaledTime;
            MatchController match = MatchController.Instance;
            if (match != null)
            {
                // The player is already dead, so everyone still alive placed above them.
                PlayerProgression.AwardMatch(match.PlayerKills, match.AliveCount + 1, match.TotalCombatants);
            }

            GameplayState.SetActive(false);
            if (_playerMover != null)
            {
                _playerMover.StopImmediately();
            }

            OnGameOver?.Invoke();
        }

        /// <summary>Ends the match in Victory when the Player is the last survivor.</summary>
        public void TriggerVictory(float elapsedTime)
        {
            if (IsGameOver)
            {
                return;
            }

            IsGameOver = true;
            IsVictory = true;
            SurvivalTime = Mathf.Max(0f, elapsedTime);
            DeathSummary = "You won the Hunger Games!";
            MatchController match = MatchController.Instance;
            PlayerProgression.AwardMatch(match != null ? match.PlayerKills : 0, 1, match != null ? match.TotalCombatants : 1);
            _gameOverTime = Time.unscaledTime - overlayDelay; // show victory screen immediately

            GameplayState.SetActive(false);
            if (_playerMover != null)
            {
                _playerMover.StopImmediately();
            }

            OnGameOver?.Invoke();
        }

        /// <summary>Human-readable cause of death for the Game Over screen.</summary>
        public static string DescribeDeath(DamageInfo info)
        {
            string cause = string.IsNullOrEmpty(info.Cause) ? "Unknown" : info.Cause;
            if (cause == HungerSystem.StarvationCause)
            {
                return "You starved to death";
            }
            if (cause == World.StormZone.DamageCause)
            {
                return "You were lost in the storm";
            }
            if (cause == World.ChestTrapFog.DamageCause)
            {
                return "Caught in a trap chest";
            }
            if (cause == PoisonEffect.DamageCause)
            {
                return "Died from poison";
            }
            if (info.Attacker != null)
            {
                return $"Killed by {info.Attacker.name} ({cause})";
            }
            return $"Killed by {cause}";
        }

        public static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{total / 60:00}:{total % 60:00}";
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (IsOverlayVisible)
            {
                UpgradeWindow.PollToggleKey();
                if (!UpgradeWindow.IsOpen && !UpgradeWindow.ToggledRecently
                    && (keyboard.rKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                {
                    Restart();
                }
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Dev shortcut so the Game Over screen can be tested without waiting to starve.
            if (!IsGameOver && keyboard.f9Key.wasPressedThisFrame && _playerHealth != null)
            {
                _playerHealth.TakeDamage(_playerHealth.MaxHealth * 10f, null, "Debug (F9)");
            }
#endif
        }

        /// <summary>Reloads the current scene (or the first scene in Build Settings if it isn't listed).</summary>
        public void Restart()
        {
            GameAudioManager.PlayButtonClick(true);
            GameplayState.SetActive(true);
            int index = SceneManager.GetActiveScene().buildIndex;
            SceneManager.LoadScene(index >= 0 ? index : 0);
        }
    }
}
