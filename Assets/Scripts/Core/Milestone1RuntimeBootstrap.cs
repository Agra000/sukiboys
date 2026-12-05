using Sukiboys.CameraSystem;
using Sukiboys.Combat;
using Sukiboys.Items;
using Sukiboys.Player;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Ensures the Arena, Player (with vitals & inventory), cover system, camera and HUD run seamlessly when pressing Play,
    /// even before running the Editor menu setup.
    /// </summary>
    public static class Milestone1RuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMilestone1Objects()
        {
            BasicArenaBuilder arena = Object.FindFirstObjectByType<BasicArenaBuilder>();
            if (arena == null)
            {
                GameObject arenaGo = new GameObject("Arena");
                arena = arenaGo.AddComponent<BasicArenaBuilder>();
            }
            arena.BuildArena();

            PlayerMovementController playerController = Object.FindFirstObjectByType<PlayerMovementController>();
            GameObject playerGo;
            if (playerController == null)
            {
                playerGo = CharacterFactory.CreatePlayer(Vector2.zero);
            }
            else
            {
                playerGo = playerController.gameObject;
                CharacterFactory.EnsurePlayerComponents(playerGo);
            }

            arena.SetViewer(playerGo.transform);

            CoverVisibilitySystem coverSystem = Object.FindFirstObjectByType<CoverVisibilitySystem>();
            if (coverSystem == null)
            {
                GameObject coverGo = new GameObject("CoverVisibilitySystem");
                coverSystem = coverGo.AddComponent<CoverVisibilitySystem>();
            }
            coverSystem.SetViewer(playerGo.transform);
            coverSystem.Configure(arena.CloseRevealRadius);

            Camera mainCam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            if (mainCam != null)
            {
                mainCam.orthographic = true;
                mainCam.orthographicSize = 7.5f;
                mainCam.backgroundColor = new Color(0.08f, 0.11f, 0.09f, 1f);

                CameraFollow2D follow = mainCam.GetComponent<CameraFollow2D>();
                if (follow == null)
                {
                    follow = mainCam.gameObject.AddComponent<CameraFollow2D>();
                }
                follow.SetTarget(playerGo.transform);
                follow.ConfigureBounds(arena.ArenaSize, arena.BorderThickness);
            }

            GameHUD hud = Object.FindFirstObjectByType<GameHUD>();
            if (hud == null)
            {
                hud = GameHUD.Create();
            }
            hud.Bind(
                playerGo.GetComponent<HealthSystem>(),
                playerGo.GetComponent<HungerSystem>(),
                playerGo.GetComponent<InventorySystem>());
        }
    }
}
