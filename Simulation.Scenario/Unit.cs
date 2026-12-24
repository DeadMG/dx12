using System;
using System.Collections.Immutable;
using System.Linq;
using Simulation.Physics;
using System.Numerics;

namespace Simulation
{
    /// <summary>
    /// The state of a unit at one moment. Changing a unit makes a new instance with the same Id,
    /// so hold on to the Id, not the instance, to follow a unit over time.
    /// </summary>
    public class Unit : IBoundable
    {
        private readonly Lazy<AABB> boundingBox;

        public Unit(Player player, Blueprint blueprint, Vector3 position, Quaternion orientation)
            : this(Guid.NewGuid(), player, blueprint, position, orientation, 0, ImmutableQueue<IOrder>.Empty)
        {
        }

        private Unit(Guid id, Player player, Blueprint blueprint, Vector3 position, Quaternion orientation, float velocity, ImmutableQueue<IOrder> orders)
        {
            Id = id;
            Player = player;
            Blueprint = blueprint;
            Position = position;
            Orientation = orientation;
            Velocity = velocity;
            Orders = orders;

            WorldMatrix = Matrix4x4.CreateFromQuaternion(orientation) * Matrix4x4.CreateTranslation(position);

            // Lazy because it visits every vertex, and any thread may be the first to ask for it.
            boundingBox = new Lazy<AABB>(() => AABB.FromVertices(Blueprint.Mesh.Vertices.Select(v => Vector3.Transform(v.Position, WorldMatrix))));
        }

        public Guid Id { get; }
        public Player Player { get; }
        public Blueprint Blueprint { get; }

        public Vector3 Position { get; }
        public Quaternion Orientation { get; }
        public float Velocity { get; }
        public ImmutableQueue<IOrder> Orders { get; }

        public Matrix4x4 WorldMatrix { get; }
        public AABB BoundingBox => boundingBox.Value;

        public Unit WithMovement(Vector3 position, Quaternion orientation, float velocity)
        {
            return new Unit(Id, Player, Blueprint, position, orientation, velocity, Orders);
        }

        public Unit WithOrders(ImmutableQueue<IOrder> orders)
        {
            return new Unit(Id, Player, Blueprint, Position, Orientation, Velocity, orders);
        }
    }
}
