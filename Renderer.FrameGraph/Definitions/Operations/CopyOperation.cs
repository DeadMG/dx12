using System.Collections.Generic;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class CopyOperation : IGraphOperation
    {
        public required IGraphResource Source { get; init; }
        public required IGraphResource Destination { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = Destination, Type = ResourceAccessType.CopyDestination, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = Source, Type = ResourceAccessType.CopySource, Mode = ResourceAccessMode.Read }
        ];

        public GraphSyncType SyncType => GraphSyncType.Copy;
    }
}
