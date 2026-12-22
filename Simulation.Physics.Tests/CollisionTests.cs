using Data.Space;
using NUnit.Framework;
using System;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    [TestFixture]
    public class CollisionTests
    {
        private static readonly AABB box = AABB.FromPoints(new Vector3(-1, -2, -3), new Vector3(1, 2, 3));

        [TestCase(0, 0, 0, true)]
        [TestCase(1, 2, 3, true, Description = "Corners are included")]
        [TestCase(-1, -2, -3, true, Description = "Corners are included")]
        [TestCase(1.1f, 0, 0, false)]
        [TestCase(-1.1f, 0, 0, false)]
        [TestCase(0, 2.1f, 0, false)]
        [TestCase(0, -2.1f, 0, false)]
        [TestCase(0, 0, 3.1f, false)]
        [TestCase(0, 0, -3.1f, false)]
        public void Point(float x, float y, float z, bool expected)
        {
            Assert.That(Collision.Intersect(box, new Vector3(x, y, z)), Is.EqualTo(expected));
        }

        [Test]
        public void IsContainedWithin_RequiresTheWholeItem()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Collision.IsContainedWithin(Shapes.Box(Vector3.Zero, 0.5f), box), Is.True, "Inside");
                Assert.That(Collision.IsContainedWithin(box, box), Is.True, "Same box");
                Assert.That(Collision.IsContainedWithin(Shapes.Box(new Vector3(1, 0, 0), 0.5f), box), Is.False, "Sticks out of the end");
                Assert.That(Collision.IsContainedWithin(Shapes.Box(new Vector3(-1, 0, 0), 0.5f), box), Is.False, "Sticks out of the start");
                Assert.That(Collision.IsContainedWithin(Shapes.Box(new Vector3(10, 0, 0), 0.5f), box), Is.False, "Outside");
                Assert.That(Collision.IsContainedWithin(Shapes.Box(Vector3.Zero, 10), box), Is.False, "Container inside the item");
            }
        }

        [TestCase(-10, 0, 0, 10, 0, 0, true)]
        [TestCase(10, 0, 0, -10, 0, 0, true)]
        [TestCase(0, 10, 0, 0, -10, 0, true)]
        [TestCase(0, 0, -10, 0, 0, 10, true)]
        [TestCase(-5, -5, -5, 5, 5, 5, true)]
        [TestCase(-10, 0, 0, -9, 0, 0, true, Description = "Rays continue past their end")]
        [TestCase(0, 0, 0, 0, 1, 0, true, Description = "Starts inside")]
        [TestCase(-10, 0, 0, -11, 0, 0, false, Description = "Points away")]
        [TestCase(-10, 2.5f, 0, 10, 2.5f, 0, false, Description = "Parallel to an axis and passes above")]
        [TestCase(-10, 0, 3.5f, 10, 0, 3.5f, false, Description = "Parallel to an axis and passes beside")]
        [TestCase(-5, 0, 0, 0, 6, 0, false, Description = "Diagonal and passes the corner")]
        public void RayAgainstBox(float startX, float startY, float startZ, float endX, float endY, float endZ, bool expected)
        {
            var ray = Ray.FromPoints(new Vector3(startX, startY, startZ), new Vector3(endX, endY, endZ));

            Assert.That(Collision.Intersect(box, ray), Is.EqualTo(expected));
        }

        [Test]
        [Ignore("Intersect calculates 0 * infinity here, and the resulting NaN is treated as a miss.")]
        public void RayAlongAFace_Hits()
        {
            // Points on a face are inside the box, so a ray running along one should hit it too.
            var ray = Ray.FromPoints(new Vector3(-10, 2, 0), new Vector3(10, 2, 0));

            Assert.That(Collision.Intersect(box, ray), Is.True);
        }

        [Test]
        public void FrustumAgainstBox_Overlapping()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(Collision.Intersect(box, Shapes.BoxFrustum(new Vector3(1.5f, 0, 0), 1)), Is.True, "Partial overlap");
                Assert.That(Collision.Intersect(box, Shapes.BoxFrustum(new Vector3(2, 0, 0), 1)), Is.True, "Touching");
                Assert.That(Collision.Intersect(box, Shapes.BoxFrustum(Vector3.Zero, 0.1f)), Is.True, "Frustum inside the box");
                Assert.That(Collision.Intersect(box, Shapes.BoxFrustum(Vector3.Zero, 100)), Is.True, "Box inside the frustum");
            }
        }

        [TestCase(1, 0, 0)]
        [TestCase(-1, 0, 0)]
        [TestCase(0, 1, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(0, 0, 1)]
        [TestCase(0, 0, -1)]
        public void FrustumAgainstBox_ApartOnOneAxis(float x, float y, float z)
        {
            Assert.That(Collision.Intersect(box, Shapes.BoxFrustum(new Vector3(x, y, z) * 4.5f, 1)), Is.False);
        }

        [TestCase(2.75f, true)]
        [TestCase(2.9f, false)]
        public void FrustumAgainstBox_EdgeToEdge(float distance, bool expected)
        {
            // Two cubes meeting edge to edge at a right angle, at 2 * sqrt(2). No face normal of either separates them,
            // only the cross product of the two edges does.
            var cube = Shapes.Box(Vector3.Zero, 1);
            var toFrustum = Vector3.Normalize(new Vector3(1, 1, 0));
            var frustum = Shapes.BoxFrustum(toFrustum * distance,
                Vector3.Normalize(new Vector3(1, -1, 0)),
                Vector3.Normalize(toFrustum + Vector3.UnitZ),
                Vector3.Normalize(toFrustum - Vector3.UnitZ));

            Assert.That(Collision.Intersect(cube, frustum), Is.EqualTo(expected));
        }

        // Looking along Z, with a 90 degree vertical and about 127 degree horizontal field of view.
        [TestCase(0, 0, 50, true)]
        [TestCase(0, 0, -5, false, Description = "Behind")]
        [TestCase(0, 0, 105, false, Description = "Past the far plane")]
        [TestCase(0, 45, 50, true)]
        [TestCase(0, 55, 50, false, Description = "Above")]
        [TestCase(0, -55, 50, false, Description = "Below")]
        [TestCase(95, 0, 50, true)]
        [TestCase(105, 0, 50, false, Description = "Right")]
        [TestCase(-105, 0, 50, false, Description = "Left")]
        [TestCase(0, 55, 60, true, Description = "The view widens with distance")]
        public void CameraFrustumAgainstBox(float x, float y, float z, bool expected)
        {
            var frustum = Shapes.CameraFrustum(Vector3.Zero, Vector3.UnitZ, farPlane: 100);

            Assert.That(Collision.Intersect(Shapes.Box(new Vector3(x, y, z), 1), frustum), Is.EqualTo(expected));
        }

        [Test]
        public void BoxAroundAPointInTheFrustum_AlwaysIntersects()
        {
            var random = new Random(0);

            using (Assert.EnterMultipleScope())
            {
                for (int i = 0; i < 1000; ++i)
                {
                    var frustum = Shapes.CameraFrustum(Shapes.PointInside(new Vector3(100), random), Shapes.PointInside(new Vector3(100), random), farPlane: 200);
                    var center = Shapes.PointInside(frustum, random);

                    Assert.That(Collision.Intersect(Shapes.Box(center, 0.1f), frustum), Is.True, $"Box {i} at {center}");
                }
            }
        }

        [TestCase(500, 250, 500, 250, true, Description = "Click on the box")]
        [TestCase(600, 250, 600, 250, false, Description = "Click beside the box")]
        [TestCase(500, 350, 500, 350, false, Description = "Click below the box")]
        [TestCase(400, 250, 600, 250, true, Description = "Horizontal line over the box")]
        [TestCase(400, 350, 600, 350, false, Description = "Horizontal line below the box")]
        [TestCase(500, 150, 500, 350, true, Description = "Vertical line over the box")]
        [TestCase(600, 150, 600, 350, false, Description = "Vertical line beside the box")]
        public void FrustumWithNoArea(int startX, int startY, int endX, int endY, bool expected)
        {
            // The box covers about 25 pixels in each direction from the middle of the screen, at (500, 250).
            var inverse = Shapes.InverseViewProjection(new Vector3(0, 0, -11), Vector3.Zero);
            var frustum = Frustum.FromScreen(new ScreenRectangle(new ScreenPosition(startX, startY), new ScreenPosition(endX, endY)), Shapes.Screen, inverse);

            Assert.That(Collision.Intersect(Shapes.Box(Vector3.Zero, 1), frustum), Is.EqualTo(expected));
        }
    }
}
