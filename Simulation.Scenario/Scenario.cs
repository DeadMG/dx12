using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Data.Mesh;
using System.Diagnostics;
using System.Numerics;

namespace Simulation
{
    public class Scenario
    {
        public readonly List<Force> Forces = new List<Force>();
        public readonly List<Player> Players = new List<Player>();
        public readonly SimRate Rate = new SimRate();

        /// <summary>
        /// The latest state of each volume, by Id.
        /// </summary>
        public ImmutableDictionary<Guid, Volume> Volumes { get; private set; } = ImmutableDictionary<Guid, Volume>.Empty;

        public async Task Update(TimeSpan realElapsedTime)
        {
            var ticks = Rate.TicksFor(realElapsedTime);

            for (uint i = 0; i < ticks; ++i)
            {
                Tick();
            }
        }

        public Volume AddVolume(Map map, IEnumerable<Unit> units)
        {
            var volume = new Volume(map, units);
            Volumes = Volumes.Add(volume.Id, volume);
            return volume;
        }

        /// <summary>
        /// Gives an order to some of a volume's units, either after their existing orders or instead of them.
        /// </summary>
        /// <returns>The new state of the volume.</returns>
        public Volume GiveOrder(Guid volumeId, IEnumerable<Guid> unitIds, IOrder order, bool keepExisting)
        {
            var volume = Volumes[volumeId];
            var updated = volume.WithUnits(volume.Find(unitIds)
                .Select(u => u.WithOrders((keepExisting ? u.Orders : ImmutableQueue<IOrder>.Empty).Enqueue(order))));

            Volumes = Volumes.SetItem(volumeId, updated);
            return updated;
        }

        public Force AddForce()
        {
            var force = new Force();
            Forces.Add(force);
            return force;
        }

        public Player AddPlayer(Force force)
        {
            var player = new Player { Force = force };
            Players.Add(player);
            return player;
        }

        private void Tick()
        {
            Volumes = Volumes.SetItems(Volumes.Values.Select(v => KeyValuePair.Create(v.Id, Tick(v))).ToArray());
        }

        private Volume Tick(Volume volume)
        {
            return volume.WithUnits(volume.Units.Where(u => !u.Orders.IsEmpty).Select(Tick).ToArray());
        }

        private Unit Tick(Unit unit)
        {
            return unit.Orders.Peek() switch
            {
                MoveOrder move => Move(unit, move),
                _ => unit,
            };
        }

        private Unit Move(Unit unit, MoveOrder move)
        {
            var orientation = unit.Orientation;

            // First, try to turn towards the target
            var distance = move.Destination - unit.Position;
            var targetVector = Vector3.Normalize(distance);
            var currentHeading = Vector3.Transform(Mesh.Facing, orientation);

            var axis = Vector3.Normalize(Vector3.Cross(-targetVector, currentHeading));
            var angle = (float)Math.Acos(Vector3.Dot(targetVector, currentHeading));

            if (!float.IsNaN(axis.X) && !float.IsNaN(angle))
            {
                if (angle > 1) angle = 1;
                if (angle < -1) angle = -1;

                var maxTurnRate = unit.Blueprint.TurnRate * Rate.TickStep.TotalSeconds;
                angle = angle > 0 ? (float)Math.Min(angle, maxTurnRate) : (float)Math.Max(angle, -maxTurnRate);

                orientation = Quaternion.Normalize(orientation * Quaternion.CreateFromAxisAngle(axis, angle));
                Debug.Assert(!float.IsNaN(orientation.X));
                currentHeading = Vector3.Transform(Mesh.Facing, orientation);
            }

            var maxAcceleration = unit.Blueprint.Acceleration * Rate.TickStep.TotalSeconds;
            var testPosition = unit.Position + (currentHeading * unit.Velocity * (unit.Velocity / unit.Blueprint.Acceleration));
            var testDistance = testPosition - unit.Position;

            // Slow down if we need to so that we can hit the target
            var velocity = testDistance.Length() > distance.Length() || distance.Length() < 0.1f
                ? (float)Math.Max(unit.Velocity - maxAcceleration, 0)
                : (float)Math.Min(unit.Velocity + maxAcceleration, unit.Blueprint.MaxSpeed);

            if (velocity == 0)
            {
                // We have reached our destination and should just stop here, yep.
                return unit.WithMovement(unit.Position, orientation, velocity).WithOrders(unit.Orders.Dequeue());
            }

            return unit.WithMovement(unit.Position + (currentHeading * (velocity * (float)Rate.TickStep.TotalSeconds)), orientation, velocity);
        }
    }
}
