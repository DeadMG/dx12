using System.Collections.Generic;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class TonemapOperation : IGraphOperation
    {
        public GraphSyncType SyncType => GraphSyncType.RenderTarget;

        public required IGraphResource Source { get; init; }
        public required IGraphResource Destination { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Mode = ResourceAccessMode.Read, Resource = Source, Type = ResourceAccessType.UnorderedAccessView },
            new ResourceAccess { Mode = ResourceAccessMode.Write, Resource = Destination, Type = ResourceAccessType.RenderTarget },
        ];

        public string Id => "Tonemap";
    }
}
