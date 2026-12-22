using System;
using System.Collections.Generic;
using System.Numerics;

namespace Simulation.Physics
{
    public readonly record struct AABB
    {
        // Start must be the minimum corner, so only allow creation through the methods that guarantee it.
        private AABB(Vector3 start, Vector3 end)
        {
            Start = start;
            End = end;
        }

        public Vector3 Start { get; }
        public Vector3 End { get; }
        public Vector3 Center => (Start + End) / 2;

        public Projection Project(Vector3 axis)
        {
            float r = Math.Abs(Vector3.Dot(End - Center, axis.Abs()));
            float s = Vector3.Dot(axis, Center);

            return new Projection
            {
                Minimum = s - r,
                Maximum = s + r,
            };
        }

        /// <summary>
        /// Creates the box between any two opposite corners, in either order.
        /// </summary>
        public static AABB FromPoints(Vector3 first, Vector3 second)
        {
            return new AABB(first.Min(second), first.Max(second));
        }

        public static AABB FromVertices(IEnumerable<Vector3> vertices)
        {
            Vector3? start = null;
            Vector3? end = null;

            foreach (var vert in vertices)
            {
                if (start == null)
                {
                    start = vert;
                    end = vert;
                    continue;
                }

                start = start.Value.Min(vert);
                end = end.Value.Max(vert);
            }

            return AABB.FromPoints(start.Value, end.Value);
        }
    }
}
