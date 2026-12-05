using Sukiboys.CameraSystem;
using Sukiboys.Movement;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Core
{
    /// <summary>
    /// Ensures Milestone 1 (Arena, Player, CameraFollow2D) runs seamlessly when pressing Play,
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
                playerGo = new GameObject("Player");
                playerGo.layer = GameLayers.Combatant;
                playerGo.transform.position = Vector3.zero;

                Rigidbody2D rb = playerGo.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                CircleCollider2D col = playerGo.AddComponent<CircleCollider2D>();
                col.radius = 0.42f;
                col.isTrigger = false;

                playerGo.AddComponent<TopDownMover>();
                playerGo.AddComponent<PlayerMovementController>();
                SampleCharacterVisual visual = playerGo.AddComponent<SampleCharacterVisual>();
                visual.EnsureVisuals();
            }
            else
            {
                playerGo = playerController.gameObject;
                SampleCharacterVisual visual = playerGo.GetComponent<SampleCharacterVisual>();
                if (visual != null)
                {
                    visual.EnsureVisuals();
                }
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
        }
    }
}
