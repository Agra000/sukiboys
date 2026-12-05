using NUnit.Framework;
using Sukiboys.Core;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class Milestone2CoverTests
    {
        private GameObject _treeGo;

        [SetUp]
        public void SetUp()
        {
            _treeGo = new GameObject("TestTree");
            _treeGo.transform.position = new Vector3(5f, 0f, 0f);
            TreeCover tree = _treeGo.AddComponent<TreeCover>();
            tree.Configure(1f, 7f, 3.5f);
            Physics2D.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (_treeGo != null)
            {
                Object.DestroyImmediate(_treeGo);
            }
            Physics2D.SyncTransforms();
        }

        [Test]
        public void TargetBehindTree_OutsideCloseRevealRange_IsHidden()
        {
            Vector2 viewerPos = new Vector2(0f, 0f);
            Vector2 targetBehindTree = new Vector2(7.5f, 0f); // Distance = 7.5 > 3.5, tree at (5,0)

            bool hidden = CoverVisibilitySystem.IsOccludedByTrees(viewerPos, targetBehindTree, 3.5f);

            Assert.IsTrue(hidden);
        }

        [Test]
        public void TargetBehindTree_InsideCloseRevealRange_IsVisible()
        {
            Vector2 viewerPos = new Vector2(3.5f, 0f);
            Vector2 targetBehindTree = new Vector2(6.5f, 0f); // Distance = 3.0 <= 3.5

            bool hidden = CoverVisibilitySystem.IsOccludedByTrees(viewerPos, targetBehindTree, 3.5f);

            Assert.IsFalse(hidden);
        }

        [Test]
        public void TargetInFrontOfTree_HasClearLineOfSight_IsVisible()
        {
            Vector2 viewerPos = new Vector2(0f, 0f);
            Vector2 targetInFront = new Vector2(3.8f, 0f); // Before tree at (5,0)

            bool hidden = CoverVisibilitySystem.IsOccludedByTrees(viewerPos, targetInFront, 2.0f);

            Assert.IsFalse(hidden);
        }

        [Test]
        public void ViewerStandingUnderCoverTree_LookingOutward_CanSeeOpenTarget()
        {
            Vector2 viewerInsideOwnTree = new Vector2(5f, 0.2f);
            Vector2 openTarget = new Vector2(12f, 0f);

            bool hidden = CoverVisibilitySystem.IsOccludedByTrees(viewerInsideOwnTree, openTarget, 3.5f);

            Assert.IsFalse(hidden);
        }

        [Test]
        public void DynamicTreeShadow_ProjectsVerticesAwayFromViewer()
        {
            TreeCover tree = _treeGo.GetComponent<TreeCover>();
            DynamicTreeShadow shadow = tree.DynamicShadow;
            Assert.IsNotNull(shadow);

            // Viewer at (0,0), tree at (5,0) -> shadow should extend toward +X (behind tree)
            shadow.UpdateShadowGeometry(new Vector2(0f, 0f));

            Mesh mesh = shadow.ShadowMesh;
            Assert.IsNotNull(mesh);
            Assert.AreEqual(4, mesh.vertexCount);

            Vector3[] verts = mesh.vertices;
            // Far vertices (indices 2 and 3) should have positive X > 3 units behind the tree.
            Assert.Greater(verts[2].x, 3f);
            Assert.Greater(verts[3].x, 3f);
        }
    }
}
