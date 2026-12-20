using System;

namespace Renderer.FrameGraph.Definitions
{
    public class GraphResourceKey
    {
        public required Guid Id { get; init; }
        public required string Description { get; init; }

        public bool Equals(GraphResourceKey? other)
        {
            return other?.Id == Id;
        }

        public override bool Equals(object? obj)
        {
            if (obj is GraphResourceKey key) return Equals(key);
            return false;
        }

        public override int GetHashCode() => Id.GetHashCode();
    }
}
