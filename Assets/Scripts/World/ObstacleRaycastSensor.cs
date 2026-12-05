using System;
using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.World
{
    public struct ObstacleRayHit
    {
        public bool HasHit;
        public bool HitIsObstacle;
        public Vector2 Origin;
        public Vector2 EndPoint;
        public float Distance;
        public Collider2D Collider;
        public int Layer;
    }

    /// <summary>
    /// Performs real-time 2D raycasting along a character's aim direction against Chibi Forest obstacles
    /// (trees, rocks, stumps, fallen logs, water Tilemap colliders, and arena borders) and other combatants.
    /// </summary>
    public class ObstacleRaycastSensor : MonoBehaviour
    {
        [SerializeField] private float maxRayDistance = 12f;
        [SerializeField] private bool drawSceneGizmos = true;
        [SerializeField] private bool showDebugRayInPlayMode = false;

        private TopDownMover _mover;
        private ObstacleRayHit _lastAimHit;

        public float MaxRayDistance => maxRayDistance;
        public ObstacleRayHit LastAimHit => _lastAimHit;

        private void Awake()
        {
            _mover = GetComponent<TopDownMover>();
        }

        private void Update()
        {
            Vector2 dir = _mover != null && _mover.AimDirection.sqrMagnitude > 0.001f
                ? _mover.AimDirection
                : Vector2.right;

            _lastAimHit = CastAimRay(transform.position, dir, maxRayDistance, gameObject);

            if (showDebugRayInPlayMode)
            {
                Color lineColor = _lastAimHit.HitIsObstacle ? Color.red : Color.green;
                Debug.DrawLine(_lastAimHit.Origin, _lastAimHit.EndPoint, lineColor);
            }
        }

        /// <summary>
        /// Casts a 2D ray from origin along direction, ignoring any collider belonging to ignoreRoot.
        /// Returns the closest hit on Obstacle or Combatant layers.
        /// </summary>
        public static ObstacleRayHit CastAimRay(
            Vector2 origin,
            Vector2 direction,
            float maxDistance,
            GameObject ignoreRoot = null,
            int layerMask = GameLayers.ObstacleMask | GameLayers.CombatantMask)
        {
            Vector2 normalizedDir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.right;
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, normalizedDir, maxDistance, layerMask);

            ObstacleRayHit result = new ObstacleRayHit
            {
                HasHit = false,
                HitIsObstacle = false,
                Origin = origin,
                EndPoint = origin + normalizedDir * maxDistance,
                Distance = maxDistance,
                Collider = null,
                Layer = -1
            };

            if (hits == null || hits.Length == 0)
            {
                return result;
            }

            float closestDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null)
                {
                    continue;
                }
                if (ignoreRoot != null && (col.gameObject == ignoreRoot || col.transform.IsChildOf(ignoreRoot.transform)))
                {
                    continue;
                }

                if (hits[i].distance < closestDist)
                {
                    closestDist = hits[i].distance;
                    result.HasHit = true;
                    result.Collider = col;
                    result.Layer = col.gameObject.layer;
                    result.HitIsObstacle = col.gameObject.layer == GameLayers.Obstacle;
                    result.Distance = hits[i].distance;
                    result.EndPoint = hits[i].point;
                }
            }

            return result;
        }

        /// <summary>
        /// Returns true when no blocking obstacle (solid prop, water, border, or tree cover) lies between from and to.
        /// </summary>
        public static bool HasClearLineOfSight(
            Vector2 from,
            Vector2 to,
            GameObject ignoreFromRoot = null,
            int blockingMask = GameLayers.ObstacleMask | GameLayers.TreeOccluderMask)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to, blockingMask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null)
                {
                    continue;
                }
                if (ignoreFromRoot != null && (col.gameObject == ignoreFromRoot || col.transform.IsChildOf(ignoreFromRoot.transform)))
                {
                    continue;
                }
                if (col.gameObject.layer == GameLayers.TreeOccluder && col.OverlapPoint(from))
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            if (!drawSceneGizmos)
            {
                return;
            }

            Vector2 origin = transform.position;
            Vector2 end = _lastAimHit.Origin == Vector2.zero && _lastAimHit.EndPoint == Vector2.zero
                ? origin + Vector2.right * maxRayDistance
                : _lastAimHit.EndPoint;

            Gizmos.color = _lastAimHit.HitIsObstacle ? Color.red : Color.green;
            Gizmos.DrawLine(origin, end);
            if (_lastAimHit.HasHit)
            {
                Gizmos.DrawWireSphere(end, 0.18f);
            }
        }
    }
}
