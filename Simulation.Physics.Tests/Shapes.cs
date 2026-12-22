using Data.Space;
using System;
using System.Linq;
using System.Numerics;

namespace Simulation.Physics.Tests
{
    /// <summary>
    /// Shorthand for the volumes, rays and frusta the tests query with.
    /// </summary>
    internal static class Shapes
    {
        public static readonly ScreenSize Screen = new ScreenSize(1000, 500);

        public static AABB Box(Vector3 center, float halfSize) => Box(center, new Vector3(halfSize));

        public static AABB Box(Vector3 center, Vector3 halfSize) => AABB.FromPoints(center - halfSize, center + halfSize);

        /// <summary>A frustum with parallel sides, covering the same space as an AABB.</summary>
        public static Frustum BoxFrustum(Vector3 center, float halfSize) =>
            BoxFrustum(center, Vector3.UnitX * halfSize, Vector3.UnitY * halfSize, Vector3.UnitZ * halfSize);

        /// <summary>A frustum with parallel sides, whose half extents are the given vectors.</summary>
        public static Frustum BoxFrustum(Vector3 center, Vector3 right, Vector3 up, Vector3 forward) => new Frustum(
            center - right - up - forward,
            center - right + up - forward,
            center + right + up - forward,
            center + right - up - forward,
            center - right - up + forward,
            center - right + up + forward,
            center + right + up + forward,
            center + right - up + forward);

        /// <summary>Everything visible from a camera, which must not be looking straight up or down.</summary>
        public static Frustum CameraFrustum(Vector3 position, Vector3 target, float farPlane = 1000) =>
            Frustum.FromScreen(new ScreenRectangle(new ScreenPosition(0, 0), new ScreenPosition(Screen.Width, Screen.Height)), Screen, InverseViewProjection(position, target, farPlane));

        /// <summary>The same projection as the game's camera, with a 90 degree vertical field of view.</summary>
        public static Matrix4x4 InverseViewProjection(Vector3 position, Vector3 target, float farPlane = 1000)
        {
            var view = Matrix4x4.CreateLookAtLeftHanded(position, target, Vector3.UnitY);
            var projection = Matrix4x4.CreatePerspectiveFieldOfViewLeftHanded(MathF.PI / 2, (float)Screen.Width / Screen.Height, 1, farPlane);

            if (!Matrix4x4.Invert(view * projection, out var inverse)) throw new InvalidOperationException();
            return inverse;
        }

        /// <summary>A uniformly weighted random blend of the corners, which is always inside the frustum.</summary>
        public static Vector3 PointInside(Frustum frustum, Random random)
        {
            var weights = frustum.Points.Select(_ => random.NextSingle()).ToArray();
            var total = weights.Sum();

            return frustum.Points.Zip(weights, (point, weight) => point * (weight / total)).Aggregate(Vector3.Add);
        }

        public static Vector3 PointInside(Vector3 volume, Random random) =>
            new Vector3(random.NextSingle() - 0.5f, random.NextSingle() - 0.5f, random.NextSingle() - 0.5f) * volume;
    }
}
