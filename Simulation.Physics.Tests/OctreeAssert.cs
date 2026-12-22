using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    /// <summary>
    /// A named box, compared by reference like the game's units are.
    /// </summary>
    internal class Item : IBoundable
    {
        public Item(string name, AABB boundingBox)
        {
            Name = name;
            BoundingBox = boundingBox;
        }

        public string Name { get; }
        public AABB BoundingBox { get; }

        public override string ToString() => Name;
    }

    /// <summary>
    /// Checks an octree only through its queries, so these hold however the tree is built or updated.
    /// </summary>
    internal static class OctreeAssert
    {
        /// <summary>
        /// The octree is purely an optimisation, so every query must match testing each item in turn.
        /// </summary>
        public static void MatchesBruteForce(Octree<Item> octree, IReadOnlyCollection<Item> items, Vector3 volume, int seed = 0)
        {
            var random = new Random(seed);

            using (Assert.EnterMultipleScope())
            {
                FindsEachItem(octree, items);

                for (int i = 0; i < 100; ++i)
                {
                    var ray = Ray.FromPoints(Shapes.PointInside(volume * 2, random), Shapes.PointInside(volume, random));
                    Assert.That(octree.Intersect(ray), Is.EquivalentTo(items.Where(x => Collision.Intersect(x.BoundingBox, ray))), $"Ray {i}: {ray}");
                }

                for (int i = 0; i < 100; ++i)
                {
                    var position = Shapes.PointInside(volume * 2, random);
                    var target = Shapes.PointInside(volume, random);
                    var frustum = Shapes.CameraFrustum(position, target, volume.Length() / 2);
                    Assert.That(Query(octree, frustum), Is.EquivalentTo(items.Where(x => Collision.Intersect(x.BoundingBox, frustum))), $"Camera {i}: {position} to {target}");
                }

                for (int i = 0; i < 100; ++i)
                {
                    var center = Shapes.PointInside(volume, random);
                    var frustum = Shapes.BoxFrustum(center, volume.X / 20);
                    Assert.That(Query(octree, frustum), Is.EquivalentTo(items.Where(x => Collision.Intersect(x.BoundingBox, frustum))), $"Box {i}: {center}");
                }
            }
        }

        /// <summary>
        /// Aims a ray and a small frustum at every item, so that a lost or misplaced one can't go unnoticed.
        /// </summary>
        public static void FindsEachItem(Octree<Item> octree, IReadOnlyCollection<Item> items)
        {
            foreach (var item in items)
            {
                var center = item.BoundingBox.Center;
                var ray = Ray.FromPoints(center - new Vector3(3, 2, 1), center);

                Assert.That(octree.Intersect(ray), Does.Contain(item), $"Ray at {item}");
                Assert.That(Query(octree, Shapes.BoxFrustum(center, 0.01f)), Does.Contain(item), $"Frustum at {item}");
            }
        }

        public static HashSet<Item> Query(Octree<Item> octree, Frustum frustum)
        {
            var results = new HashSet<Item>();
            octree.Intersect(results, frustum);
            return results;
        }
    }
}
