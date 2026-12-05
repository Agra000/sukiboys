using NUnit.Framework;
using Sukiboys.CameraSystem;
using Sukiboys.Core;
using Sukiboys.Movement;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class Milestone1MovementTests
    {
        [Test]
        public void TopDownMover_NormalizesDiagonalVelocity()
        {
            GameObject go = new GameObject("TestMover");
            try
            {
                TopDownMover mover = go.AddComponent<TopDownMover>();
                mover.Configure(6f, 1.5f);

                Vector2 velocity = mover.ComputeTargetVelocity(new Vector2(1f, 1f), false);

                Assert.AreEqual(6f, velocity.magnitude, 0.001f);
                Assert.AreEqual(velocity.x, velocity.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TopDownMover_AppliesSprintMultiplierOnlyWhenMoving()
        {
            GameObject go = new GameObject("TestMoverSprint");
            try
            {
                TopDownMover mover = go.AddComponent<TopDownMover>();
                mover.Configure(5f, 1.5f);

                Vector2 sprintVel = mover.ComputeTargetVelocity(Vector2.right, true);
                Vector2 idleSprintVel = mover.ComputeTargetVelocity(Vector2.zero, true);

                Assert.AreEqual(7.5f, sprintVel.magnitude, 0.001f);
                Assert.AreEqual(0f, idleSprintVel.magnitude, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SampleSpriteFactory_CreatesAllSampleShapes()
        {
            Assert.IsNotNull(SampleSpriteFactory.GetSprite(SampleShapeType.Circle));
            Assert.IsNotNull(SampleSpriteFactory.GetSprite(SampleShapeType.Square));
            Assert.IsNotNull(SampleSpriteFactory.GetSprite(SampleShapeType.Triangle));
            Assert.IsNotNull(SampleSpriteFactory.GetSprite(SampleShapeType.Ring));
        }

        [Test]
        public void CameraFollow2D_ClampsDesiredPositionInsideArenaBounds()
        {
            GameObject go = new GameObject("TestCamera");
            try
            {
                CameraFollow2D follow = go.AddComponent<CameraFollow2D>();
                follow.ConfigureBounds(new Vector2(60f, 60f), 2.5f);

                // Arena half extent + margin = 32.5; with halfView (10, 7.5), max allowed center is (22.5, 25).
                Vector3 clamped = follow.ComputeClampedPosition(new Vector3(50f, -45f, -10f), 10f, 7.5f);

                Assert.AreEqual(22.5f, clamped.x, 0.001f);
                Assert.AreEqual(-25f, clamped.y, 0.001f);
                Assert.AreEqual(-10f, clamped.z, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
