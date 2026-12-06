using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.CameraSystem;
using Sukiboys.Combat;
using Sukiboys.Items;
using Sukiboys.Player;
using Sukiboys.Progression;
using Sukiboys.UI;
using Sukiboys.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sukiboys.Core
{
    /// <summary>
    /// Ensures the Arena (Chibi Forest Tilemap if present, otherwise BasicArenaBuilder fallback),
    /// Player (Boy + vitals & inventory), cover system, camera and HUD run seamlessly when pressing Play.
    /// </summary>
    public static class Milestone1RuntimeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureMilestone1Objects()
        {
            EnsureSceneObjects();

            // RuntimeInitializeOnLoadMethod only fires for the first scene; re-run on reloads (Game Over restart).
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                EnsureSceneObjects();
            }
        }

        private static void EnsureSceneObjects()
        {
            PauseController.ForceUnpauseSilent();
            GameplayState.SetActive(true);

            TilemapObstacleConverter chibiArena = Object.FindFirstObjectByType<TilemapObstacleConverter>();
            BasicArenaBuilder basicArena = null;

            Vector2 arenaSize;
            float borderThickness;
            float closeRevealRadius;

            if (chibiArena != null)
            {
                chibiArena.InitializeMap();
                arenaSize = chibiArena.ArenaSize;
                borderThickness = chibiArena.BorderThickness;
                closeRevealRadius = chibiArena.CloseRevealRadius;
            }
            else
            {
                basicArena = Object.FindFirstObjectByType<BasicArenaBuilder>();
                if (basicArena == null)
                {
                    GameObject arenaGo = new GameObject("Arena");
                    basicArena = arenaGo.AddComponent<BasicArenaBuilder>();
                }
                basicArena.BuildArena();
                arenaSize = basicArena.ArenaSize;
                borderThickness = basicArena.BorderThickness;
                closeRevealRadius = basicArena.CloseRevealRadius;
            }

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

            if (chibiArena != null)
            {
                chibiArena.SetViewer(playerGo.transform);
            }
            else if (basicArena != null)
            {
                basicArena.SetViewer(playerGo.transform);
            }

            IReadOnlyList<GameObject> spawnedBots = chibiArena != null
                ? chibiArena.SpawnedBots
                : (basicArena != null ? basicArena.SpawnedBots : null);

            MatchController matchController = Object.FindFirstObjectByType<MatchController>();
            if (matchController == null)
            {
                matchController = new GameObject("MatchController").AddComponent<MatchController>();
            }
            matchController.StartMatch(playerGo, spawnedBots, true);

            StormZone storm = Object.FindFirstObjectByType<StormZone>();
            if (storm == null)
            {
                storm = new GameObject("StormZone").AddComponent<StormZone>();
            }
            storm.Configure(arenaSize);
            storm.Bind(matchController);

            AirDropManager airDropManager = Object.FindFirstObjectByType<AirDropManager>();
            if (airDropManager == null)
            {
                airDropManager = new GameObject("AirDropManager").AddComponent<AirDropManager>();
            }
            airDropManager.Configure(arenaSize, borderThickness);

            // Configure each bot's outward scatter direction and arena extent from its Cornucopia ring slot.
            if (spawnedBots != null)
            {
                float arenaHalf = Mathf.Min(arenaSize.x, arenaSize.y) * 0.5f - borderThickness - 2f;
                for (int i = 0; i < spawnedBots.Count; i++)
                {
                    GameObject bot = spawnedBots[i];
                    if (bot == null) continue;
                    BotBrain brain = bot.GetComponent<BotBrain>();
                    if (brain != null)
                    {
                        Vector2 outward = ((Vector2)bot.transform.position).sqrMagnitude > 0.01f
                            ? ((Vector2)bot.transform.position).normalized
                            : Vector2.right;
                        brain.Configure(outward, arenaHalf, closeRevealRadius, i);
                    }
                }
            }

            CoverVisibilitySystem coverSystem = Object.FindFirstObjectByType<CoverVisibilitySystem>();
            if (coverSystem == null)
            {
                GameObject coverGo = new GameObject("CoverVisibilitySystem");
                coverSystem = coverGo.AddComponent<CoverVisibilitySystem>();
            }
            coverSystem.SetViewer(playerGo.transform);
            coverSystem.Configure(closeRevealRadius);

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
                follow.ConfigureBounds(arenaSize, borderThickness);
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
            hud.ConfigureMinimap(playerGo.transform, arenaSize, closeRevealRadius, chibiArena, basicArena);

            HealVisualEffect.EnsureListener();

            GameOverController gameOver = Object.FindFirstObjectByType<GameOverController>();
            if (gameOver == null)
            {
                gameOver = new GameObject("GameOverController").AddComponent<GameOverController>();
            }
            gameOver.Bind(playerGo);

            PauseController pauseController = Object.FindFirstObjectByType<PauseController>();
            if (pauseController == null)
            {
                new GameObject("PauseController").AddComponent<PauseController>();
            }

            GameAudioManager audioManager = GameAudioManager.EnsureInstance();
            audioManager.BindPlayer(playerGo, chibiArena != null ? chibiArena.WaterTilemap : null);

            // Saved skill upgrades (player only); re-applied if more are bought on the title screen.
            PlayerUpgrades.Attach(playerGo);

            // First match of each launch opens on the launch-shaft title; it freezes the match until Start.
            TitleScreenController.ShowIfFirstLaunch(playerGo);
        }
    }
}
