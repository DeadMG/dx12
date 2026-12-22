using Renderer.FrameGraph.Definitions;
using Simulation;
using System.Collections.Generic;

namespace Renderer.Scene.Operations
{
    // Builds the TLAS and the SBT as well as tracing the rays. The TLAS instances refer to the SBT's hit
    // records by index, so they have to be built together. Nothing else uses the TLAS, so it is not a graph resource.
    public class RaytraceOperation : IGraphOperation
    {
        public required IGraphResource OutputColour { get; init; }
        public required IGraphResource OutputDepthNormal { get; init; }
        public required IGraphResource OutputAlbedo { get; init; }

        public required Volume Volume { get; init; }
        public required Camera Camera { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = OutputColour, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputDepthNormal, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputAlbedo, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
        ];

        public GraphSyncType SyncType => GraphSyncType.Raytrace;
    }
}
