using Data.Space;
using System.Collections.Generic;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class ClearOperation : IGraphOperation
    {
        public required IGraphResource Target { get; init; }
        public required RGBA ClearColour { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = Target, Type = ResourceAccessType.RenderTarget, Mode = ResourceAccessMode.Write }
        ];

        public GraphSyncType SyncType => GraphSyncType.RenderTarget;
    }
}
