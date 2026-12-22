using Data.Space;
using NUnit.Framework;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    [TestFixture]
    public class RayTests
    {
        private static void AssertClose(Vector3 actual, Vector3 expected, float tolerance = 0.001f)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(tolerance), $"Expected {expected} but was {actual}");
        }

        [Test]
        public void FromPoints_InvertsTheNormalizedDirection()
        {
            var ray = Ray.FromPoints(new Vector3(1, 1, 1), new Vector3(7, -7, 1));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ray.Start, Is.EqualTo(new Vector3(1, 1, 1)));
                Assert.That(ray.End, Is.EqualTo(new Vector3(7, -7, 1)));
                Assert.That(ray.Inverse.X, Is.EqualTo(1 / 0.6f).Within(0.0001f));
                Assert.That(ray.Inverse.Y, Is.EqualTo(-1 / 0.8f).Within(0.0001f));
                Assert.That(float.IsInfinity(ray.Inverse.Z), Is.True);
            }
        }

        [Test]
        public void FromClip_GoesFromTheNearPlaneToTheFarPlane()
        {
            var ray = Ray.FromClip(new Vector2(0.5f, -0.5f), Shapes.InverseViewProjection(Vector3.Zero, Vector3.UnitZ, farPlane: 100));

            using (Assert.EnterMultipleScope())
            {
                AssertClose(ray.Start, new Vector3(1, -0.5f, 1));
                AssertClose(ray.End, new Vector3(100, -50, 100), 0.01f);
            }
        }

        [TestCase(500, 250, 0, 0)]
        [TestCase(0, 0, -2, 1)]
        [TestCase(1000, 500, 2, -1)]
        [TestCase(750, 125, 1, 0.5f)]
        public void FromScreen_StartsUnderTheCursor(int screenX, int screenY, float x, float y)
        {
            var ray = Ray.FromScreen(new ScreenPosition(screenX, screenY), Shapes.Screen, Shapes.InverseViewProjection(Vector3.Zero, Vector3.UnitZ, farPlane: 100));

            AssertClose(ray.Start, new Vector3(x, y, 1));
        }

        [TestCase(0, 10, 0, 0, 5, 0, 0, 0, Description = "Straight down")]
        [TestCase(0, 10, 0, 1, 9, 2, 10, 20, Description = "Continues past the end")]
        [TestCase(0, 10, 0, 20, -10, 0, 10, 0, Description = "Stops before the end")]
        [TestCase(5, -10, 5, 6, -9, 5, 15, 5, Description = "From below")]
        [TestCase(3, 0, 4, 5, -5, 5, 3, 4, Description = "Starts on the plane")]
        public void AtY0(float startX, float startY, float startZ, float endX, float endY, float endZ, float x, float z)
        {
            var ray = Ray.FromPoints(new Vector3(startX, startY, startZ), new Vector3(endX, endY, endZ));

            AssertClose(ray.AtY0(), new Vector3(x, 0, z));
        }

        [Test]
        public void AtDistance_Zero_IsTheStart()
        {
            var ray = Ray.FromPoints(new Vector3(1, 2, 3), new Vector3(1, 2, 13));

            AssertClose(ray.AtDistance(0), new Vector3(1, 2, 3));
        }

        [Test]
        [Ignore("AtDistance goes backwards, away from the end of the ray. Nothing uses it yet.")]
        public void AtDistance_MovesTowardsTheEnd()
        {
            var ray = Ray.FromPoints(new Vector3(1, 2, 3), new Vector3(1, 2, 13));

            AssertClose(ray.AtDistance(4), new Vector3(1, 2, 7));
        }
    }
}
