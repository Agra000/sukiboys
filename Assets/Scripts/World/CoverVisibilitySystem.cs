using System.Collections.Generic;
using Sukiboys.Audio;
using Sukiboys.Core;
using UnityEngine;

namespace Sukiboys.World
{
    /// <summary>
    /// Evaluates 2D tree cover Line-of-Sight between the viewer (Player) and targets (Bots/Dummies),
    /// and exposes reusable static LOS queries for Bot AI in later milestones.
    /// </summary>
    public class CoverVisibilitySystem : MonoBehaviour
    {
        private static readonly List<CoverVisibilityTarget> Targets = new List<CoverVisibilityTarget>();

        [Header("Cover Settings")]
        [SerializeField] private Transform viewer;
        [SerializeField] private float closeRevealRadius = 3.5f;
        [SerializeField] private float visibilityFadeSpeed = 10f;
        [SerializeField] private float playerCoverCheckRadius = 1.45f;

        public static CoverVisibilitySystem Instance { get; private set; }

        public float CloseRevealRadius => closeRevealRadius;
        public bool IsViewerInCover { get; private set; }
        private bool _hasCheckedCover;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public static void RegisterTarget(CoverVisibilityTarget target)
        {
            if (target != null && !Targets.Contains(target))
            {
                Targets.Add(target);
            }
        }

        public static void UnregisterTarget(CoverVisibilityTarget target)
        {
            Targets.Remove(target);
        }

        public void SetViewer(Transform viewerTransform)
        {
            viewer = viewerTransform;
        }

        public void Configure(float revealRadius, float fadeSpeed = 10f)
        {
            closeRevealRadius = revealRadius;
            visibilityFadeSpeed = fadeSpeed;
        }

        /// <summary>
        /// Returns true if targetPos is hidden behind a TreeOccluder relative to viewerPos
        /// AND outside closeRevealRadius.
        /// </summary>
        public static bool IsOccludedByTrees(
            Vector2 viewerPos,
            Vector2 targetPos,
            float closeRevealRadius,
            int occluderLayerMask = GameLayers.TreeOccluderMask)
        {
            float dist = Vector2.Distance(viewerPos, targetPos);
            if (dist <= closeRevealRadius)
            {
                return false;
            }

            RaycastHit2D[] hits = Physics2D.LinecastAll(viewerPos, targetPos, occluderLayerMask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null)
                {
                    continue;
                }

                // Ignore a tree occluder that the viewer is currently standing inside,
                // so hiding under a tree does not blind the viewer looking outward.
                if (col.OverlapPoint(viewerPos))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void LateUpdate()
        {
            if (viewer == null)
            {
                return;
            }

            Vector2 viewerPos = viewer.position;
            bool nextInCover = Physics2D.OverlapCircle(viewerPos, playerCoverCheckRadius, GameLayers.TreeOccluderMask) != null;
            if (_hasCheckedCover && nextInCover != IsViewerInCover)
            {
                GameAudioManager.PlayLeafRustle();
            }
            IsViewerInCover = nextInCover;
            _hasCheckedCover = true;

            for (int i = Targets.Count - 1; i >= 0; i--)
            {
                CoverVisibilityTarget target = Targets[i];
                if (target == null)
                {
                    Targets.RemoveAt(i);
                    continue;
                }

                bool hidden = IsOccludedByTrees(viewerPos, target.transform.position, closeRevealRadius);
                target.SetHiddenState(hidden, visibilityFadeSpeed, Time.deltaTime);
            }
        }
    }
}
