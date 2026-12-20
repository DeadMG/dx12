using Renderer.FrameGraph.Definitions;
using System.Collections.Generic;

namespace Renderer.Scene.Operations
{
    // All the shader parameters are baked into the SBT as part of the PrepareTLASOperation
    public class RaytraceOperation : IGraphOperation
    {
        public required IGraphResource TLAS { get; init; }

        public required IGraphResource OutputColour { get; init; }
        public required IGraphResource OutputDepthNormal { get; init; }
        public required IGraphResource OutputAlbedo { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = TLAS, Type = ResourceAccessType.RaytracingAccelerationStructure, Mode = ResourceAccessMode.Read },
            new ResourceAccess { Resource = OutputColour, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputDepthNormal, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputAlbedo, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
        ];

        public GraphSyncType SyncType => GraphSyncType.Raytrace;
    }
}
