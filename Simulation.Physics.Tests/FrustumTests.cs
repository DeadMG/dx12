using Data.Space;
using NUnit.Framework;
using System;
using System.Linq;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    [TestFixture]
    public class FrustumTests
    {
        private static readonly Matrix4x4 inverse = Shapes.InverseViewProjection(Vector3.Zero, Vector3.UnitZ, farPlane: 100);

        private static void AssertPoints(Frustum frustum, params Vector3[] expected)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(frustum.Points, Has.Length.EqualTo(expected.Length));
                foreach (var (actual, point) in frustum.Points.Zip(expected))
                {
                    Assert.That(Vector3.Distance(actual, point), Is.LessThan(0.01f), $"Expected {point} but was {actual}");
                }
            }
        }

        [Test]
        public void FromScreen_WholeScreen_CoversTheCamerasView()
        {
            var frustum = Frustum.FromScreen(new ScreenRectangle(new ScreenPosition(0, 0), new ScreenPosition(1000, 500)), Shapes.Screen, inverse);

            AssertPoints(frustum,
                new Vector3(-2, -1, 1),
                new Vector3(-2, 1, 1),
                new Vector3(2, 1, 1),
                new Vector3(2, -1, 1),
                new Vector3(-200, -100, 100),
                new Vector3(-200, 100, 100),
                new Vector3(200, 100, 100),
                new Vector3(200, -100, 100));
        }

        [Test]
        public void FromScreen_TopLeftOfScreen_IsUpAndToTheLeft()
        {
            // Screen Y goes down, but world Y goes up.
            var frustum = Frustum.FromScreen(new ScreenRectangle(new ScreenPosition(0, 0), new ScreenPosition(500, 250)), Shapes.Screen, inverse);

            AssertPoints(frustum,
                new Vector3(-2, 0, 1),
                new Vector3(-2, 1, 1),
                new Vector3(0, 1, 1),
                new Vector3(0, 0, 1),
                new Vector3(-200, 0, 100),
                new Vector3(-200, 100, 100),
                new Vector3(0, 100, 100),
                new Vector3(0, 0, 100));
        }

        [TestCase(700, 400, 200, 100)]
        [TestCase(200, 400, 700, 100)]
        [TestCase(700, 100, 200, 400)]
        public void FromScreen_CornersInAnyOrder(int startX, int startY, int endX, int endY)
        {
            // A selection box can be dragged in any direction.
            var expected = Frustum.FromScreen(new ScreenRectangle(new ScreenPosition(200, 100), new ScreenPosition(700, 400)), Shapes.Screen, inverse);
            var actual = Frustum.FromScreen(new ScreenRectangle(new ScreenPosition(startX, startY), new ScreenPosition(endX, endY)), Shapes.Screen, inverse);

            Assert.That(actual.Points, Is.EqualTo(expected.Points));
        }

        [Test]
        public void UniqueFaceNormals_CoverEveryFace()
        {
            var frustum = Shapes.CameraFrustum(Vector3.Zero, Vector3.UnitZ, farPlane: 100);
            var expected = new[]
            {
                Vector3.UnitZ, // Close and far
                Vector3.Normalize(new Vector3(1, 0, 2)), // Left
                Vector3.Normalize(new Vector3(-1, 0, 2)), // Right
                Vector3.Normalize(new Vector3(0, 1, 1)), // Bottom
                Vector3.Normalize(new Vector3(0, -1, 1)), // Top
            };

            AssertSameLines(frustum.UniqueFaceNormals, expected);
        }

        [Test]
        public void UniqueEdgeDirections_CoverEveryEdge()
        {
            var frustum = Shapes.CameraFrustum(Vector3.Zero, Vector3.UnitZ, farPlane: 100);
            var expected = new[]
            {
                Vector3.UnitX,
                Vector3.UnitY,
                Vector3.Normalize(new Vector3(-2, -1, 1)),
                Vector3.Normalize(new Vector3(2, -1, 1)),
                Vector3.Normalize(new Vector3(-2, 1, 1)),
                Vector3.Normalize(new Vector3(2, 1, 1)),
            };

            AssertSameLines(frustum.UniqueEdgeDirections, expected);
        }

        [TestCase(1, 0, 0, -200, 200)]
        [TestCase(0, 1, 0, -100, 100)]
        [TestCase(0, 0, 1, 1, 100)]
        [TestCase(0, 0, -2, -200, -2)]
        [TestCase(0, 1, 1, 0, 200)]
        public void Project_CoversEveryCorner(float x, float y, float z, float minimum, float maximum)
        {
            var projection = Shapes.CameraFrustum(Vector3.Zero, Vector3.UnitZ, farPlane: 100).Project(new Vector3(x, y, z));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(projection.Minimum, Is.EqualTo(minimum).Within(0.01f));
                Assert.That(projection.Maximum, Is.EqualTo(maximum).Within(0.01f));
            }
        }

        /// <summary>Compares directions while ignoring length, sign and order, none of which matter for separating axes.</summary>
        private static void AssertSameLines(Vector3[] actual, Vector3[] expected)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(actual, Has.Length.EqualTo(expected.Length));
                foreach (var direction in expected)
                {
                    Assert.That(actual.Any(x => MathF.Abs(Vector3.Dot(Vector3.Normalize(x), direction)) > 0.9999f), Is.True, $"Missing {direction}");
                }
            }
        }
    }
}
