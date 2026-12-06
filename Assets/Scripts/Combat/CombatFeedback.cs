using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Combat
{
    /// <summary>
    /// Hit knockback shared by melee and arrows. A killing blow launches the body further than a normal hit,
    /// shortened so it stops before walls (corpse colliders are off, so physics would not stop it).
    /// </summary>
    public static class CombatFeedback
    {
        public const float KillLaunchMultiplier = 2.5f;
        /// <summary>Roughly a body radius: the launch must stop this far before an obstacle.</summary>
        private const float BodyMargin = 0.3f;
        private const int MaxShortenSteps = 4;

        public static void ApplyHitKnockback(HealthSystem target, Vector2 dir, float force, float duration)
        {
            if (target == null || force <= 0f || dir.sqrMagnitude < 0.0001f)
            {
                return;
            }
            TopDownMover mover = target.GetComponent<TopDownMover>();
            if (mover == null)
            {
                return;
            }
            dir = dir.normalized;
            if (!target.IsDead)
            {
                mover.ApplyKnockback(dir * force, duration);
                return;
            }

            float decel = mover.KnockbackDeceleration;
            if (decel <= 0f)
            {
                mover.Launch(dir * force * KillLaunchMultiplier, duration);
                return;
            }
            float normal = KnockbackDistance(force, duration, decel);
            float distance = KillLaunchDistance(normal, target.transform.position, dir);
            if (distance <= 0f)
            {
                return;
            }
            // Same deceleration as a normal push, so it covers exactly `distance`: v = sqrt(2aD), t = v/a.
            float speed = Mathf.Sqrt(2f * decel * distance);
            mover.Launch(dir * speed, speed / decel);
        }

        /// <summary>Distance a push of <paramref name="speed"/> covers in <paramref name="duration"/> while slowing at <paramref name="decel"/>.</summary>
        public static float KnockbackDistance(float speed, float duration, float decel)
        {
            if (decel <= 0f)
            {
                return speed * duration;
            }
            float t = Mathf.Min(duration, speed / decel);
            return speed * t - 0.5f * decel * t * t;
        }

        /// <summary>Kill launch length: 2.5x a normal hit, halved until the path (plus a body margin) is clear. 0 if pinned to a wall.</summary>
        public static float KillLaunchDistance(float normalDistance, Vector2 from, Vector2 dir)
        {
            dir = dir.normalized;
            float distance = normalDistance * KillLaunchMultiplier;
            for (int i = 0; i <= MaxShortenSteps; i++)
            {
                if (!IsPathBlocked(from, from + dir * (distance + BodyMargin)))
                {
                    return distance;
                }
                distance *= 0.5f;
            }
            return 0f;
        }

        // Any solid obstacle (walls, trees, water edges): unlike arrows, a flying body must not cross water either.
        private static bool IsPathBlocked(Vector2 from, Vector2 to)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to, GameLayers.ObstacleMask);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider != null && !hits[i].collider.isTrigger)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
