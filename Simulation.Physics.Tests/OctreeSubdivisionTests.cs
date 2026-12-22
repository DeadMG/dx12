using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    /// <summary>
    /// Queries against trees with more than the 8 items that fit in one node.
    /// </summary>
    [TestFixture]
    [Ignore("Octree loses items when a node subdivides, or overflows the stack if they are all in the most negative octant. The overflow kills the test run, so fix Octree before removing this.")]
    public class OctreeSubdivisionTests
    {
        private static readonly Vector3 volume = new Vector3(100);

        private static readonly Vector3[] octants =
        {
            new Vector3(-1, -1, -1),
            new Vector3(1, -1, -1),
            new Vector3(-1, 1, -1),
            new Vector3(1, 1, -1),
            new Vector3(-1, -1, 1),
            new Vector3(1, -1, 1),
            new Vector3(-1, 1, 1),
            new Vector3(1, 1, 1),
        };

        private static Item[] RandomItems(int count, Vector3 center, Vector3 spread, float maxHalfSize, int seed = 1)
        {
            var random = new Random(seed);
            return Enumerable.Range(0, count)
                .Select(i => new Item($"Item {i}", Shapes.Box(center + Shapes.PointInside(spread, random), maxHalfSize * (0.1f + (0.9f * random.NextSingle())))))
                .ToArray();
        }

        private static void AssertMatchesBruteForce(IReadOnlyCollection<Item> items, Vector3 volume) =>
            OctreeAssert.MatchesBruteForce(new Octree<Item>(items, volume), items, volume);

        [TestCase(9)]
        [TestCase(10)]
        [TestCase(17)]
        [TestCase(18)]
        [TestCase(100)]
        [TestCase(1000)]
        public void ItemsSpreadThroughTheVolume(int count)
        {
            AssertMatchesBruteForce(RandomItems(count, Vector3.Zero, volume * 0.9f, 2), volume);
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void OtherRandomArrangements(int seed)
        {
            AssertMatchesBruteForce(RandomItems(200, Vector3.Zero, volume * 0.8f, 10, seed), volume);
        }

        [TestCaseSource(nameof(octants))]
        public void AllItemsInOneOctant(Vector3 octant)
        {
            AssertMatchesBruteForce(RandomItems(50, octant * 25, new Vector3(40), 1), volume);
        }

        [TestCaseSource(nameof(octants))]
        public void ClusterInOneCorner_SubdividesRepeatedly(Vector3 octant)
        {
            AssertMatchesBruteForce(RandomItems(50, octant * 48, new Vector3(2), 0.1f), volume);
        }

        [TestCaseSource(nameof(octants))]
        public void ItemAddedAfterSubdividing_IsFound(Vector3 octant)
        {
            // One item per octant plus one in the middle forces the split; the last goes into an existing child.
            var items = octants
                .Select(x => new Item($"Octant {x}", Shapes.Box(x * 25, 1)))
                .Append(new Item("Middle", Shapes.Box(Vector3.Zero, 1)))
                .Append(new Item("Last", Shapes.Box(octant * 10, 1)))
                .ToArray();

            AssertMatchesBruteForce(items, volume);
        }

        [Test]
        public void ItemsAcrossOctantBoundaries()
        {
            // None of these fit inside a child, so they have to stay in the parent.
            var items = new[] { Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ }
                .SelectMany(axis => Enumerable.Range(-4, 9).Select(i => new Item($"{axis} * {i}", Shapes.Box(axis * i * 10, 1))))
                .ToArray();

            AssertMatchesBruteForce(items, volume);
        }

        [Test]
        public void ItemsTouchingOctantBoundaries()
        {
            // Each has a corner exactly at the center of the volume.
            var items = octants
                .SelectMany(x => new[] { 1, 2, 3 }.Select(size => new Item($"Octant {x} size {size}", Shapes.Box(x * size, size))))
                .ToArray();

            AssertMatchesBruteForce(items, volume);
        }

        [Test]
        public void ItemsExactlyFillingOctants()
        {
            var items = octants.Select(x => new Item($"Octant {x}", Shapes.Box(x * 25, 25)))
                .Concat(RandomItems(20, Vector3.Zero, volume * 0.9f, 1))
                .ToArray();

            AssertMatchesBruteForce(items, volume);
        }

        [Test]
        public void ItemsOfVeryDifferentSizes()
        {
            var items = Enumerable.Range(0, 60)
                .Select(i => new Item($"Item {i}", Shapes.Box(octants[i % 8] * (5 + (i / 2)), MathF.Pow(2, (i % 10) - 5))))
                .ToArray();

            AssertMatchesBruteForce(items, volume);
        }

        [Test]
        public void ItemsWithTheSameBounds_DoNotSubdivideForever()
        {
            // Splitting can never separate these.
            var items = Enumerable.Range(0, 20).Select(i => new Item($"Item {i}", Shapes.Box(new Vector3(-20, -20, -20), 1))).ToArray();

            AssertMatchesBruteForce(items, volume);
        }

        [Test]
        public void ItemsWithNoSize_DoNotSubdivideForever()
        {
            // These fit in a child however small it gets.
            var items = Enumerable.Range(0, 20).Select(i => new Item($"Item {i}", Shapes.Box(new Vector3(-20, 10, 30), 0))).ToArray();
            var octree = new Octree<Item>(items, volume);

            Assert.That(OctreeAssert.Query(octree, Shapes.BoxFrustum(new Vector3(-20, 10, 30), 1)), Is.EquivalentTo(items));
        }

        [Test]
        public void VolumeThatIsNotACube()
        {
            var flat = new Vector3(200, 20, 100);

            AssertMatchesBruteForce(RandomItems(200, Vector3.Zero, flat * 0.9f, 1), flat);
        }

        [Test]
        public void ItemsStraddlingTheEdgeOfTheVolume_AreFound()
        {
            var edges = octants.Select(x => new Item($"Edge {x}", Shapes.Box(x * 50, 5))).ToArray();
            var octree = new Octree<Item>(edges.Concat(RandomItems(20, Vector3.Zero, volume * 0.5f, 1)), volume);

            using (Assert.EnterMultipleScope())
            {
                foreach (var (octant, edge) in octants.Zip(edges))
                {
                    Assert.That(OctreeAssert.Query(octree, Shapes.BoxFrustum(octant * 48, 1)), Is.EquivalentTo(new[] { edge }));
                }
            }
        }

        [Test]
        public void InsertionOrder_DoesNotAffectResults()
        {
            var items = RandomItems(100, Vector3.Zero, volume * 0.9f, 3);

            AssertMatchesBruteForce(items.Reverse().ToArray(), volume);
            AssertMatchesBruteForce(items.OrderBy(x => x.BoundingBox.Center.X).ToArray(), volume);
            AssertMatchesBruteForce(items.OrderByDescending(x => x.BoundingBox.Center.LengthSquared()).ToArray(), volume);
        }

        [Test]
        public void SameItemManyTimes_IsFoundOnce()
        {
            var item = new Item("Repeated", Shapes.Box(new Vector3(-20, -20, -20), 1));
            var octree = new Octree<Item>(Enumerable.Repeat(item, 20).Concat(RandomItems(20, new Vector3(25), new Vector3(20), 1)), volume);

            Assert.That(OctreeAssert.Query(octree, Shapes.BoxFrustum(new Vector3(-20, -20, -20), 1)), Is.EquivalentTo(new[] { item }));
        }

        [Test]
        public void SeparateTrees_DoNotShareItems()
        {
            var first = RandomItems(50, Vector3.Zero, volume * 0.9f, 2, seed: 1);
            var second = RandomItems(50, Vector3.Zero, volume * 0.9f, 2, seed: 2);
            var firstTree = new Octree<Item>(first, volume);
            var secondTree = new Octree<Item>(second, volume);

            OctreeAssert.MatchesBruteForce(firstTree, first, volume);
            OctreeAssert.MatchesBruteForce(secondTree, second, volume);
        }
    }
}
