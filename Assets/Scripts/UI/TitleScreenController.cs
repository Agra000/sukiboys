using System;
using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sukiboys.UI
{
    public enum TitlePhase
    {
        Showing,
        FadingTitle,
        Black,
        FadingIn,
        Done
    }

    /// <summary>
    /// Title screen shown over the arena on the first match of each launch. Freezes the match
    /// (GameplayState) until Start, then fades: title out, black, fade in on the arena, unfreeze.
    /// </summary>
    public class TitleScreenController : MonoBehaviour
    {
        public const float TitleFadeSeconds = 0.5f;
        public const float BlackHoldSeconds = 0.3f;
        public const float FadeInSeconds = 0.8f;
        public const string TitleText = "UNTITLED STARVING GAME";
        public const string PromptText = "Press Start";
        private const string ComicSansName = "Comic Sans MS";
        /// <summary>Longest frame the fade/animation will advance by, so a load hitch can't skip it.</summary>
        public const float MaxFrameStep = 0.1f;

        private static Font _titleFont;

        public static bool HasShownThisLaunch { get; private set; }
        public static TitleScreenController Active { get; private set; }
        public static bool IsShowing => Active != null && Active.Phase != TitlePhase.Done;

        public TitlePhase Phase { get; private set; } = TitlePhase.Showing;

        private float _phaseTime;
        private TitleShaftView _view;
        private TopDownMover _mover;
        private Vector2 _arenaAim;

        public float TitleAlpha
        {
            get
            {
                switch (Phase)
                {
                    case TitlePhase.Showing: return 1f;
                    case TitlePhase.FadingTitle: return 1f - Mathf.Clamp01(_phaseTime / TitleFadeSeconds);
                    default: return 0f;
                }
            }
        }

        public float BlackAlpha
        {
            get
            {
                switch (Phase)
                {
                    case TitlePhase.FadingTitle: return Mathf.Clamp01(_phaseTime / TitleFadeSeconds);
                    case TitlePhase.Black: return 1f;
                    case TitlePhase.FadingIn: return 1f - Mathf.Clamp01(_phaseTime / FadeInSeconds);
                    default: return 0f;
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            HasShownThisLaunch = false;
            Active = null;
        }

        public static void ResetLaunchFlagForTests()
        {
            HasShownThisLaunch = false;
            Active = null;
        }

        /// <summary>Clears the first-launch flag so the next scene load displays the Title / Main Menu screen.</summary>
        public static void PrepareForMainMenu()
        {
            HasShownThisLaunch = false;
        }

        /// <summary>Shows the title (and freezes the match) unless it was already shown this launch.</summary>
        public static TitleScreenController ShowIfFirstLaunch(GameObject player)
        {
            if (HasShownThisLaunch)
            {
                return null;
            }
            HasShownThisLaunch = true;
            GameplayState.SetActive(false);

            TitleScreenController controller = new GameObject("TitleScreen").AddComponent<TitleScreenController>();
            Active = controller;
            // The ring spawn aims the player inward (often away from the camera); face the camera on the title.
            controller._mover = player != null ? player.GetComponent<TopDownMover>() : null;
            if (controller._mover != null)
            {
                controller._arenaAim = controller._mover.AimDirection;
                controller._mover.SetAimDirection(Vector2.down);
            }
            controller._view = TitleShaftView.Build(controller.transform, player);
            return controller;
        }

        /// <summary>Comic Sans from the player's installed fonts (never shipped), else the HUD's built-in font.</summary>
        public static Font ResolveTitleFont()
        {
            if (_titleFont != null)
            {
                return _titleFont;
            }
            if (Array.IndexOf(Font.GetOSInstalledFontNames(), ComicSansName) >= 0)
            {
                _titleFont = Font.CreateDynamicFontFromOSFont(ComicSansName, 64);
            }
            if (_titleFont == null)
            {
                _titleFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return _titleFont;
        }

        /// <summary>Starts the fade into the arena. Ignored once the fade has begun.</summary>
        public void RequestStart()
        {
            if (Phase == TitlePhase.Showing)
            {
                Phase = TitlePhase.FadingTitle;
                _phaseTime = 0f;
            }
        }

        /// <summary>Advances the fade. Public for deterministic EditMode tests.</summary>
        public void Tick(float deltaTime)
        {
            if (Phase == TitlePhase.Showing || Phase == TitlePhase.Done)
            {
                return;
            }

            _phaseTime += Mathf.Max(0f, deltaTime);

            if (Phase == TitlePhase.FadingTitle && _phaseTime >= TitleFadeSeconds)
            {
                _phaseTime -= TitleFadeSeconds;
                Phase = TitlePhase.Black;
            }
            if (Phase == TitlePhase.Black && _phaseTime >= BlackHoldSeconds)
            {
                _phaseTime -= BlackHoldSeconds;
                Phase = TitlePhase.FadingIn;
                if (_view != null)
                {
                    _view.HideShaft(); // arena now sits under the black
                }
                if (_mover != null)
                {
                    _mover.SetAimDirection(_arenaAim);
                }
            }
            if (Phase == TitlePhase.FadingIn && _phaseTime >= FadeInSeconds)
            {
                Finish();
                return;
            }

            PushAlphas();
        }

        private void PushAlphas()
        {
            if (_view != null)
            {
                _view.SetTitleAlpha(TitleAlpha);
                _view.SetBlackAlpha(BlackAlpha);
            }
        }

        private void Finish()
        {
            Phase = TitlePhase.Done;
            if (Active == this)
            {
                Active = null;
            }
            GameplayState.SetActive(true);
            if (Application.isPlaying)
            {
                Destroy(gameObject);
            }
            else
            {
                DestroyImmediate(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }
        }

        private void Update()
        {
            if (Phase == TitlePhase.Showing)
            {
                UpgradeWindow.PollToggleKey();
                // Clicks and keys meant for the upgrade window must not start the match.
                if (!UpgradeWindow.IsOpen && !UpgradeWindow.ToggledRecently && StartPressedThisFrame())
                {
                    RequestStart();
                }
            }
            Tick(Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep));
        }

        private static bool StartPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                return true;
            }
            Mouse mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }
    }
}
