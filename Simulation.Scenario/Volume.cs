using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Simulation
{
    /// <summary>
    /// The state of a volume and its units at one moment. Changing a volume makes a new instance with the same Id.
    /// </summary>
    public class Volume
    {
        private readonly ImmutableDictionary<Guid, Unit> units;

        public Volume(Map map, IEnumerable<Unit> units)
            : this(Guid.NewGuid(), map, units.ToImmutableDictionary(u => u.Id))
        {
        }

        private Volume(Guid id, Map map, ImmutableDictionary<Guid, Unit> units)
        {
            Id = id;
            Map = map;
            this.units = units;
        }

        public Guid Id { get; }
        public Map Map { get; }
        public IEnumerable<Unit> Units => units.Values;

        /// <summary>
        /// The units with these Ids, leaving out any that aren't in this volume.
        /// </summary>
        public IEnumerable<Unit> Find(IEnumerable<Guid> ids)
        {
            foreach (var id in ids)
            {
                if (units.TryGetValue(id, out var unit)) yield return unit;
            }
        }

        /// <summary>
        /// Adds these units, replacing any that have the same Id.
        /// </summary>
        public Volume WithUnits(IEnumerable<Unit> changed)
        {
            return new Volume(Id, Map, units.SetItems(changed.Select(u => KeyValuePair.Create(u.Id, u))));
        }

        public Volume WithoutUnits(IEnumerable<Guid> ids)
        {
            return new Volume(Id, Map, units.RemoveRange(ids));
        }
    }
}
