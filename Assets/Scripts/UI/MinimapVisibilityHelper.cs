using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.UI
{
    /// <summary>
    /// Pure helper for MOBA-style minimap coordinate mapping and fog-of-war / cover visibility rules.
    /// </summary>
    public static class MinimapVisibilityHelper
    {
        public const float DefaultVisionRadius = 18f;

        /// <summary>
        /// Returns true ONLY when an enemy combatant is alive, inside the player's minimap vision range,
        /// and not hidden behind or inside tree/obstacle cover (unless inside closeRevealRadius).
        /// </summary>
        public static bool IsEnemyVisibleOnMinimap(
            Vector2 viewerPos,
            Vector2 enemyPos,
            bool enemyIsDead,
            CoverVisibilityTarget enemyCoverTarget,
            float visionRadius = DefaultVisionRadius,
            float closeRevealRadius = 3.5f)
        {
            if (enemyIsDead)
            {
                return false;
            }

            float distSq = (enemyPos - viewerPos).sqrMagnitude;
            float maxRange = Mathf.Max(0f, visionRadius);
            if (distSq > maxRange * maxRange)
            {
                return false;
            }

            float closeRange = Mathf.Max(0f, closeRevealRadius);
            if (distSq <= closeRange * closeRange)
            {
                return true;
            }

            if (enemyCoverTarget != null && enemyCoverTarget.IsHidden)
            {
                return false;
            }

            return !CoverVisibilitySystem.IsOccludedByTrees(viewerPos, enemyPos, closeRange);
        }

        /// <summary>
        /// Unopened chests appear on the minimap only while within the player's vision range.
        /// </summary>
        public static bool IsChestVisibleOnMinimap(
            Vector2 viewerPos,
            Vector2 chestPos,
            bool chestIsOpen,
            float visionRadius = DefaultVisionRadius)
        {
            if (chestIsOpen)
            {
                return false;
            }

            float maxRange = Mathf.Max(0f, visionRadius);
            return (chestPos - viewerPos).sqrMagnitude <= maxRange * maxRange;
        }

        /// <summary>
        /// Converts a world-space coordinate in [-arenaSize/2 .. +arenaSize/2] to normalized [0..1] minimap UV space.
        /// </summary>
        public static Vector2 WorldToNormalized(Vector2 worldPos, Vector2 arenaSize)
        {
            float w = Mathf.Max(1f, arenaSize.x);
            float h = Mathf.Max(1f, arenaSize.y);
            return new Vector2(
                Mathf.Clamp01((worldPos.x + w * 0.5f) / w),
                Mathf.Clamp01((worldPos.y + h * 0.5f) / h)
            );
        }
    }
}
