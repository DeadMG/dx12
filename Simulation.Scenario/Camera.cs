using System;
using Data.Space;
using System.Numerics;

namespace Simulation
{
    public record struct CameraData(ScreenSize ScreenSize, Vector3 Position, Quaternion Orientation, float Fov)
    {
    }

    public class Camera
    {
        public Camera(CameraData Data)
        {
            this.Data = Data;

            TargetDirection = Vector3.Transform(new Vector3(0, 0, 1), Orientation);

            View = Matrix4x4.CreateLookAtLeftHanded(Position, Position + TargetDirection, Vector3.Transform(new Vector3(0, 1, 0), Orientation));
            InverseView = AssertInvert(View);

            Projection = Matrix4x4.CreatePerspectiveFieldOfViewLeftHanded(Fov.ToRadians(), (float)Data.ScreenSize.Width / Data.ScreenSize.Height, NearPlane, FarPlane);
            InverseProjection = AssertInvert(Projection);
            
            ViewProjection = View * Projection;
            InverseViewProjection = AssertInvert(ViewProjection);
        }

        public CameraData Data { get; init; }

        public Vector3 Position => Data.Position;
        public Quaternion Orientation => Data.Orientation;
        public ScreenSize ScreenSize => Data.ScreenSize;
        public float Fov => Data.Fov;

        public Matrix4x4 View { get; private init; }
        public Matrix4x4 InverseView { get; private init; }

        public Matrix4x4 Projection { get; private init; }
        public Matrix4x4 InverseProjection { get; private init; }

        public Matrix4x4 ViewProjection { get; private init; }
        public Matrix4x4 InverseViewProjection { get; private init; }

        public Vector3 TargetDirection { get; private init; }

        public float FarPlane => 65504;
        public float NearPlane => 1;

        private Matrix4x4 AssertInvert(Matrix4x4 main)
        {
            if (Matrix4x4.Invert(main, out var unprojection))
            {
                return unprojection;
            }
            else
            {
                throw new InvalidOperationException();
            }
        }
    }
}
