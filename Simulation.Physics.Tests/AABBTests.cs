using NUnit.Framework;
using System;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    [TestFixture]
    public class AABBTests
    {
        private static readonly AABB box = AABB.FromPoints(new Vector3(1, 2, 3), new Vector3(5, 10, 15));

        private static void AssertBox(AABB actual, Vector3 start, Vector3 end, Vector3 center)
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(actual.Start, Is.EqualTo(start));
                Assert.That(actual.End, Is.EqualTo(end));
                Assert.That(actual.Center, Is.EqualTo(center));
            }
        }

        [Test]
        public void FromPoints_HasCenterBetweenThem()
        {
            AssertBox(box, new Vector3(1, 2, 3), new Vector3(5, 10, 15), new Vector3(3, 6, 9));
        }

        [Test]
        public void FromPoints_AcceptsAnyOppositeCorners()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(AABB.FromPoints(new Vector3(5, 10, 15), new Vector3(1, 2, 3)), Is.EqualTo(box));
                Assert.That(AABB.FromPoints(new Vector3(1, 10, 3), new Vector3(5, 2, 15)), Is.EqualTo(box));
            }
        }

        [Test]
        public void FromVertices_TakesTheExtremesOfEachAxis()
        {
            var result = AABB.FromVertices(new[] { new Vector3(5, 2, 7), new Vector3(1, 10, 3), new Vector3(3, 5, 15) });

            Assert.That(result, Is.EqualTo(box));
        }

        [Test]
        public void FromVertices_AllNegative_DoesNotIncludeTheOrigin()
        {
            var result = AABB.FromVertices(new[] { new Vector3(-5, -2, -7), new Vector3(-1, -10, -3) });

            Assert.That(result, Is.EqualTo(AABB.FromPoints(new Vector3(-5, -10, -7), new Vector3(-1, -2, -3))));
        }

        [Test]
        public void FromVertices_SingleVertex_HasNoSize()
        {
            var vertex = new Vector3(1, 2, 3);

            AssertBox(AABB.FromVertices(new[] { vertex }), vertex, vertex, vertex);
        }

        [Test]
        public void FromVertices_NoVertices_Throws()
        {
            Assert.That(() => AABB.FromVertices(Array.Empty<Vector3>()), Throws.InvalidOperationException);
        }

        [TestCase(1, 0, 0, 1, 5)]
        [TestCase(0, 1, 0, 2, 10)]
        [TestCase(0, 0, 1, 3, 15)]
        [TestCase(-1, 0, 0, -5, -1)]
        [TestCase(2, 0, 0, 2, 10)]
        [TestCase(1, 1, 1, 6, 30)]
        [TestCase(1, -1, 0, -9, 3)]
        [TestCase(0, 0, 0, 0, 0)]
        public void Project_CoversTheWholeBox(float x, float y, float z, float minimum, float maximum)
        {
            Assert.That(box.Project(new Vector3(x, y, z)), Is.EqualTo(new Projection(minimum, maximum)));
        }
    }
}
