using System;
using Sukiboys.Audio;
using Sukiboys.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Sukiboys.Core
{
    /// <summary>
    /// Manages in-game Pause state: freezes GameplayState, Time.timeScale, and world audio
    /// while leaving UI interaction and UI click SFX responsive. Supports Resume, Restart,
    /// and Back to Main Menu (Title Screen), plus Escape key toggle.
    /// </summary>
    public class PauseController : MonoBehaviour
    {
        private static int _lastToggleFrame = -10;
        private bool _gameplayWasActive = true;

        public static PauseController Instance { get; private set; }
        public static bool IsPaused { get; private set; }
        /// <summary>True on the frame pause toggled and the next, so UI clicks don't leak into attacks or eating.</summary>
        public static bool ToggledRecently => Time.frameCount - _lastToggleFrame <= 1;

        public static event Action<bool> OnPauseChanged;

        /// <summary>True when gameplay can currently be paused (not on Title Screen, Upgrade Window, or Game Over).</summary>
        public bool CanPause =>
            !TitleScreenController.IsShowing
            && !UpgradeWindow.IsOpen
            && (GameOverController.Instance == null || !GameOverController.Instance.IsGameOver);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            IsPaused = false;
            _lastToggleFrame = -10;
            OnPauseChanged = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (IsPaused)
            {
                ForceUnpauseSilent();
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public bool Pause()
        {
            if (IsPaused || !CanPause)
            {
                return false;
            }

            _gameplayWasActive = GameplayState.IsActive;
            IsPaused = true;
            _lastToggleFrame = Time.frameCount;

            GameplayState.SetActive(false);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            GameAudioManager.PlayButtonClick();

            OnPauseChanged?.Invoke(true);
            return true;
        }

        public bool Resume()
        {
            if (!IsPaused)
            {
                return false;
            }

            IsPaused = false;
            _lastToggleFrame = Time.frameCount;

            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameplayState.SetActive(_gameplayWasActive);
            GameAudioManager.PlayButtonClick();

            OnPauseChanged?.Invoke(false);
            return true;
        }

        public bool TogglePause()
        {
            return IsPaused ? Resume() : Pause();
        }

        /// <summary>Unpauses and immediately reloads the active scene to start a fresh match (skipping Title Screen).</summary>
        public void RestartMatch()
        {
            ForceUnpauseSilent();
            if (GameOverController.Instance != null)
            {
                GameOverController.Instance.Restart();
                return;
            }

            GameAudioManager.PlayButtonClick(true);
            GameplayState.SetActive(true);
            ReloadActiveScene();
        }

        /// <summary>Unpauses and reloads the active scene with the Title / Main Menu screen restored.</summary>
        public void ReturnToMainMenu()
        {
            ForceUnpauseSilent();
            UpgradeWindow.Close();
            TitleScreenController.PrepareForMainMenu();
            GameAudioManager.PlayButtonClick(true);
            GameplayState.SetActive(true);
            ReloadActiveScene();
        }

        /// <summary>Resets Time.timeScale, AudioListener.pause, and IsPaused without playing SFX.</summary>
        public static void ForceUnpauseSilent()
        {
            bool wasPaused = IsPaused;
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (wasPaused)
            {
                OnPauseChanged?.Invoke(false);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }
            if (UpgradeWindow.IsOpen || UpgradeWindow.ToggledRecently)
            {
                return;
            }

            if (IsPaused)
            {
                Resume();
            }
            else if (CanPause)
            {
                Pause();
            }
        }

        private static void ReloadActiveScene()
        {
            int index = SceneManager.GetActiveScene().buildIndex;
            SceneManager.LoadScene(index >= 0 ? index : 0);
        }
    }
}
