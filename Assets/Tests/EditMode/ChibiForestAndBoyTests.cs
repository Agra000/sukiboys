using NUnit.Framework;
using Sukiboys.Core;
using Sukiboys.Player;
using Sukiboys.World;
using UnityEngine;

namespace Sukiboys.Tests.EditMode
{
    public class ChibiForestAndBoyTests
    {
        [Test]
        public void BoyCharacterAnimator_SnapsVectorsToFourCardinals()
        {
            Assert.AreEqual(Vector2.right, BoyCharacterAnimator.SnapToCardinal(new Vector2(0.9f, 0.2f)));
            Assert.AreEqual(Vector2.left, BoyCharacterAnimator.SnapToCardinal(new Vector2(-0.8f, 0.3f)));
            Assert.AreEqual(Vector2.up, BoyCharacterAnimator.SnapToCardinal(new Vector2(0.2f, 0.9f)));
            Assert.AreEqual(Vector2.down, BoyCharacterAnimator.SnapToCardinal(new Vector2(-0.1f, -0.7f)));
            Assert.AreEqual(Vector2.down, BoyCharacterAnimator.SnapToCardinal(Vector2.zero));
        }

        [Test]
        public void YDepthSorter_SouthernObjectDrawsInFrontOfNorthernObject()
        {
            GameObject southGo = new GameObject("SouthChar");
            GameObject northGo = new GameObject("NorthTree");
            try
            {
                southGo.transform.position = new Vector3(0f, -2.5f, 0f);
                northGo.transform.position = new Vector3(0f, 3.0f, 0f);

                SpriteRenderer southSr = southGo.AddComponent<SpriteRenderer>();
                SpriteRenderer northSr = northGo.AddComponent<SpriteRenderer>();

                YDepthSorter southSorter = southGo.AddComponent<YDepthSorter>();
                YDepthSorter northSorter = northGo.AddComponent<YDepthSorter>();

                southSorter.Configure(southSr, 0f, false);
                northSorter.Configure(northSr, 0f, true);

                Assert.Greater(southSr.sortingOrder, northSr.sortingOrder);
            }
            finally
            {
                Object.DestroyImmediate(southGo);
                Object.DestroyImmediate(northGo);
            }
        }

        [Test]
        public void ChibiForestObstacle_BuildsExpectedCollidersAndShadowsByKind()
        {
            GameObject treeGo = new GameObject("Tree A");
            GameObject rockGo = new GameObject("Rock A");
            GameObject stumpGo = new GameObject("Stump");
            try
            {
                Sprite sample = SampleSpriteFactory.GetSprite(SampleShapeType.Square);

                ChibiForestObstacle tree = treeGo.AddComponent<ChibiForestObstacle>();
                tree.Configure(sample, ChibiForestObstacle.ClassifyFromName("Tree A"));

                ChibiForestObstacle rock = rockGo.AddComponent<ChibiForestObstacle>();
                rock.Configure(sample, ChibiForestObstacle.ClassifyFromName("Rock A"));

                ChibiForestObstacle stump = stumpGo.AddComponent<ChibiForestObstacle>();
                stump.Configure(sample, ChibiForestObstacle.ClassifyFromName("Stump"));

                Assert.AreEqual(ObstacleKind.TallTree, tree.Kind);
                Assert.AreEqual(GameLayers.Obstacle, treeGo.layer);
                Assert.IsNotNull(tree.SolidCollider);
                Assert.IsNotNull(tree.OccluderCollider);
                Assert.IsNotNull(tree.DynamicShadow);

                Assert.AreEqual(ObstacleKind.LargeRock, rock.Kind);
                Assert.IsNotNull(rock.SolidCollider);
                Assert.IsNotNull(rock.OccluderCollider);
                Assert.IsNotNull(rock.DynamicShadow);

                Assert.AreEqual(ObstacleKind.LowObstacle, stump.Kind);
                Assert.AreEqual(GameLayers.Obstacle, stumpGo.layer);
                Assert.IsNotNull(stump.SolidCollider);
                Assert.IsNull(stump.OccluderCollider);
                Assert.IsNull(stump.DynamicShadow);
            }
            finally
            {
                Object.DestroyImmediate(treeGo);
                Object.DestroyImmediate(rockGo);
                Object.DestroyImmediate(stumpGo);
            }
        }

        [Test]
        public void ObstacleRaycastSensor_DetectsChibiForestObstacleAndBlocksLineOfSight()
        {
            GameObject playerGo = new GameObject("TestPlayer");
            GameObject rockGo = new GameObject("Rock B");
            try
            {
                playerGo.layer = GameLayers.Combatant;
                playerGo.transform.position = Vector3.zero;
                CircleCollider2D playerCol = playerGo.AddComponent<CircleCollider2D>();
                playerCol.radius = 0.42f;

                rockGo.transform.position = new Vector3(4f, -0.32f, 0f);
                ChibiForestObstacle rock = rockGo.AddComponent<ChibiForestObstacle>();
                rock.Configure(SampleSpriteFactory.GetSprite(SampleShapeType.Circle), ObstacleKind.LargeRock);

                Physics2D.SyncTransforms();

                ObstacleRayHit hit = ObstacleRaycastSensor.CastAimRay(Vector2.zero, Vector2.right, 10f, playerGo);
                Assert.IsTrue(hit.HasHit);
                Assert.IsTrue(hit.HitIsObstacle);
                Assert.AreEqual(GameLayers.Obstacle, hit.Layer);
                Assert.Less(hit.Distance, 4f);

                bool clearThroughRock = ObstacleRaycastSensor.HasClearLineOfSight(Vector2.zero, new Vector2(8f, 0f), playerGo);
                bool clearOppositeDir = ObstacleRaycastSensor.HasClearLineOfSight(Vector2.zero, new Vector2(-8f, 0f), playerGo);

                Assert.IsFalse(clearThroughRock);
                Assert.IsTrue(clearOppositeDir);
            }
            finally
            {
                Object.DestroyImmediate(playerGo);
                Object.DestroyImmediate(rockGo);
                Physics2D.SyncTransforms();
            }
        }
    }
}
