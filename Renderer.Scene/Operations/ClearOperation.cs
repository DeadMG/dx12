using Data.Space;
using Renderer.FrameGraph.Definitions;
using System.Collections.Generic;

namespace Renderer.Scene.Operations
{
    public class ClearOperation : IGraphOperation
    {
        public required IGraphResource Target { get; init; }
        public required SRGBA ClearColour { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = Target, Type = ResourceAccessType.RenderTarget, Mode = ResourceAccessMode.Write }
        ];

        public GraphSyncType SyncType => GraphSyncType.RenderTarget;
    }
}
