using Data.Space;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    /// <summary>
    /// Queries against trees small enough to never subdivide.
    /// </summary>
    [TestFixture]
    public class OctreeTests
    {
        private static readonly Vector3 volume = new Vector3(100);

        private static readonly Item left = new Item("Left", Shapes.Box(new Vector3(-20, 0, 0), 1));
        private static readonly Item middle = new Item("Middle", Shapes.Box(Vector3.Zero, 1));
        private static readonly Item right = new Item("Right", Shapes.Box(new Vector3(20, 0, 0), 1));

        private static Octree<Item> Tree(params Item[] items) => new Octree<Item>(items, volume);

        [Test]
        public void EmptyTree_FindsNothing()
        {
            var octree = Tree();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(octree.Intersect(Ray.FromPoints(new Vector3(-10, -10, -10), Vector3.Zero)), Is.Empty);
                Assert.That(OctreeAssert.Query(octree, Shapes.BoxFrustum(Vector3.Zero, 100)), Is.Empty);
            }
        }

        [Test]
        public void Ray_FindsOnlyTheItemItHits()
        {
            var results = Tree(left, middle, right).Intersect(Ray.FromPoints(new Vector3(20.5f, 10, 0.5f), new Vector3(20.5f, 0, 0.5f)));

            Assert.That(results, Is.EquivalentTo(new[] { right }));
        }

        [Test]
        public void Ray_FindsEveryItemAlongIt()
        {
            var results = Tree(left, middle, right).Intersect(Ray.FromPoints(new Vector3(-40, 0.5f, 0.5f), new Vector3(-30, 0.5f, 0.5f)));

            Assert.That(results, Is.EquivalentTo(new[] { left, middle, right }));
        }

        [Test]
        public void Ray_IgnoresItemsBehindIt()
        {
            var results = Tree(left, middle, right).Intersect(Ray.FromPoints(new Vector3(10, 0.5f, 0.5f), new Vector3(11, 0.5f, 0.5f)));

            Assert.That(results, Is.EquivalentTo(new[] { right }));
        }

        [Test]
        public void Ray_BetweenItems_FindsNothing()
        {
            var results = Tree(left, middle, right).Intersect(Ray.FromPoints(new Vector3(10, 10, 0), new Vector3(10, 0, 0)));

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void Ray_StartingOutsideTheVolume_FindsItemsInside()
        {
            // The camera is free to leave the map.
            var results = Tree(left, middle, right).Intersect(Ray.FromPoints(new Vector3(0.5f, 500, 0.5f), new Vector3(0.5f, 400, 0.5f)));

            Assert.That(results, Is.EquivalentTo(new[] { middle }));
        }

        [Test]
        public void Frustum_FindsOnlyTheItemsItTouches()
        {
            var results = OctreeAssert.Query(Tree(left, middle, right), Shapes.BoxFrustum(new Vector3(10, 0, 0), 12));

            Assert.That(results, Is.EquivalentTo(new[] { middle, right }));
        }

        [Test]
        public void Frustum_InsideAnItem_FindsIt()
        {
            var results = OctreeAssert.Query(Tree(left, middle, right), Shapes.BoxFrustum(new Vector3(-20, 0, 0), 0.1f));

            Assert.That(results, Is.EquivalentTo(new[] { left }));
        }

        [Test]
        public void Frustum_ContainingTheWholeVolume_FindsEverything()
        {
            var results = OctreeAssert.Query(Tree(left, middle, right), Shapes.BoxFrustum(Vector3.Zero, 1000));

            Assert.That(results, Is.EquivalentTo(new[] { left, middle, right }));
        }

        [Test]
        public void Frustum_OutsideTheVolume_FindsNothing()
        {
            var results = OctreeAssert.Query(Tree(left, middle, right), Shapes.BoxFrustum(new Vector3(500, 0, 0), 10));

            Assert.That(results, Is.Empty);
        }

        [Test]
        public void Frustum_AddsToExistingResults()
        {
            // The caller owns the set, and may have put something in it already.
            var results = new HashSet<Item> { left };
            Tree(left, middle, right).Intersect(results, Shapes.BoxFrustum(right.BoundingBox.Center, 1));

            Assert.That(results, Is.EquivalentTo(new[] { left, right }));
        }

        [Test]
        public void Click_FindsTheItemUnderTheCursor()
        {
            // Clicking selects with an empty screen rectangle, i.e. a frustum with no width or height.
            var inverse = Shapes.InverseViewProjection(new Vector3(0, 0, -30), Vector3.Zero);
            var middleOfScreen = new ScreenPosition(500, 250);
            var frustum = Frustum.FromScreen(new ScreenRectangle(middleOfScreen, middleOfScreen), Shapes.Screen, inverse);

            Assert.That(OctreeAssert.Query(Tree(left, middle, right), frustum), Is.EquivalentTo(new[] { middle }));
        }

        [Test]
        public void SameItemTwice_IsFoundOnce()
        {
            var results = Tree(middle, middle).Intersect(Ray.FromPoints(new Vector3(0.5f, 10, 0.5f), new Vector3(0.5f, 0, 0.5f)));

            Assert.That(results, Is.EquivalentTo(new[] { middle }));
        }

        [Test]
        public void ItemsWithTheSameBounds_AreAllFound()
        {
            var twin = new Item("Twin", middle.BoundingBox);
            var results = Tree(middle, twin).Intersect(Ray.FromPoints(new Vector3(0.5f, 10, 0.5f), new Vector3(0.5f, 0, 0.5f)));

            Assert.That(results, Is.EquivalentTo(new[] { middle, twin }));
        }

        [Test]
        public void ItemStraddlingTheEdgeOfTheVolume_IsFound()
        {
            var edge = new Item("Edge", Shapes.Box(new Vector3(50, 0, 0), 5));

            Assert.That(OctreeAssert.Query(Tree(left, edge), Shapes.BoxFrustum(new Vector3(48, 0, 0), 1)), Is.EquivalentTo(new[] { edge }));
        }

        [Test]
        public void QueryingDoesNotChangeTheTree()
        {
            var octree = Tree(left, middle, right);
            var ray = Ray.FromPoints(new Vector3(-40, 0.5f, 0.5f), new Vector3(-30, 0.5f, 0.5f));
            var first = octree.Intersect(ray);
            first.Clear();

            Assert.That(octree.Intersect(ray), Is.EquivalentTo(new[] { left, middle, right }));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(7)]
        [TestCase(8)]
        public void RandomItems_MatchBruteForce(int count)
        {
            var random = new Random(count);
            var items = Enumerable.Range(0, count).Select(i => new Item($"Item {i}", Shapes.Box(Shapes.PointInside(volume * 0.9f, random), 1 + (random.NextSingle() * 4)))).ToArray();

            OctreeAssert.MatchesBruteForce(Tree(items), items, volume);
        }
    }
}
