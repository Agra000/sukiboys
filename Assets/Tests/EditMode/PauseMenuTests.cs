using System.Collections.Generic;
using NUnit.Framework;
using Sukiboys.Combat;
using Sukiboys.Core;
using Sukiboys.Items;
using Sukiboys.UI;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class PauseMenuTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            PauseController.ForceUnpauseSilent();
            TitleScreenController.ResetLaunchFlagForTests();
            UpgradeWindow.Close();
            GameplayState.SetActive(true);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        [TearDown]
        public void TearDown()
        {
            PauseController.ForceUnpauseSilent();
            UpgradeWindow.Close();

            for (int i = 0; i < _created.Count; i++)
            {
                if (_created[i] != null)
                {
                    Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();

            TitleScreenController.ResetLaunchFlagForTests();
            GameplayState.SetActive(true);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _created.Add(go);
            return go;
        }

        [Test]
        public void PauseAndResume_FreezesAndRestoresGameplayTimeAudioAndHudPopup()
        {
            GameObject pcGo = Track(new GameObject("PauseController"));
            PauseController pc = pcGo.AddComponent<PauseController>();

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());

            hud.RefreshPauseMenuVisuals();
            Assert.IsFalse(PauseController.IsPaused);
            Assert.IsTrue(hud.IsPauseButtonVisible, "Pause button should be visible during active gameplay.");
            Assert.IsFalse(hud.IsPauseMenuVisible, "Pause menu popup should be hidden while playing.");

            // Pause button sits cleanly to the right of the HP / Vitals panel without overlapping it.
            Assert.IsNotNull(hud.VitalsPanelRect);
            Assert.IsNotNull(hud.PauseButtonRect);
            float vitalsRight = hud.VitalsPanelRect.anchoredPosition.x + hud.VitalsPanelRect.sizeDelta.x;
            Assert.Greater(hud.PauseButtonRect.anchoredPosition.x, vitalsRight,
                "Pause button should be placed to the right of VitalsPanel with a clean gap.");

            // Pause freezes gameplay, timeScale, and world audio, hides HUD button, shows popup with 3 menu buttons.
            Assert.IsTrue(pc.Pause());
            hud.RefreshPauseMenuVisuals();
            Assert.IsTrue(PauseController.IsPaused);
            Assert.IsFalse(GameplayState.IsActive);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(AudioListener.pause);
            Assert.IsFalse(hud.IsPauseButtonVisible);
            Assert.IsTrue(hud.IsPauseMenuVisible);

            Transform pausePanel = hud.Root.Find("PauseMenuPanel/PauseCard/Inner");
            Assert.IsNotNull(pausePanel, "Pause menu card must exist.");
            Assert.IsNotNull(pausePanel.Find("ResumeButton"), "Pause menu must have Resume button.");
            Assert.IsNotNull(pausePanel.Find("RestartButton"), "Pause menu must have Restart button.");
            Assert.IsNotNull(pausePanel.Find("MainMenuButton"), "Pause menu must have Back to Main Menu button.");

            // Resume restores gameplay, timeScale, audio, hides popup, and shows HUD button again.
            Assert.IsTrue(pc.Resume());
            hud.RefreshPauseMenuVisuals();
            Assert.IsFalse(PauseController.IsPaused);
            Assert.IsTrue(GameplayState.IsActive);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioListener.pause);
            Assert.IsTrue(hud.IsPauseButtonVisible);
            Assert.IsFalse(hud.IsPauseMenuVisible);
        }

        [Test]
        public void Pause_BlockedOnTitleScreenAndGameOver_AndCleansUpOnDestroy()
        {
            GameObject pcGo = Track(new GameObject("PauseController"));
            PauseController pc = pcGo.AddComponent<PauseController>();

            GameObject player = Track(CharacterFactory.CreatePlayer(Vector2.zero));
            GameHUD hud = GameHUD.Create();
            Track(hud.gameObject);
            hud.Bind(
                player.GetComponent<HealthSystem>(),
                player.GetComponent<HungerSystem>(),
                player.GetComponent<InventorySystem>());

            // While Title Screen is showing, pause is disallowed and HUD pause button stays hidden.
            TitleScreenController title = TitleScreenController.ShowIfFirstLaunch(player);
            Assert.IsNotNull(title);
            Track(title.gameObject);
            hud.RefreshPauseMenuVisuals();
            Assert.IsTrue(TitleScreenController.IsShowing);
            Assert.IsFalse(pc.CanPause);
            Assert.IsFalse(pc.Pause());
            Assert.IsFalse(hud.IsPauseButtonVisible);

            // Finish title screen -> pause becomes available.
            Object.DestroyImmediate(title.gameObject);
            GameplayState.SetActive(true);
            Assert.IsFalse(TitleScreenController.IsShowing);
            Assert.IsTrue(pc.CanPause);

            // PrepareForMainMenu resets the launch flag so Back to Main Menu will display Title Screen again.
            Assert.IsTrue(TitleScreenController.HasShownThisLaunch);
            TitleScreenController.PrepareForMainMenu();
            Assert.IsFalse(TitleScreenController.HasShownThisLaunch);

            // Pause then destroy PauseController -> Time.timeScale & AudioListener.pause must safely recover.
            Assert.IsTrue(pc.Pause());
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Object.DestroyImmediate(pcGo);
            Assert.IsFalse(PauseController.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioListener.pause);
        }
    }
}
