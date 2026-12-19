using Simulation;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class RaytraceOperation : IGraphOperation
    {
        public required IGraphResource TLAS { get; init; }

        public required IGraphResource OutputColour { get; init; }
        public required IGraphResource OutputDepthNormal { get; init; }
        public required IGraphResource OutputAlbedo { get; init; }

        public required Volume Volume { get; init; }
        public required Camera Camera { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [new ResourceAccess { Resource = TLAS, Type = ResourceAccessType.RaytracingAccelerationStructure }];
        public IEnumerable<ResourceAccess> WriteResources => [
            new ResourceAccess { Resource = OutputColour, Type = ResourceAccessType.UnorderedAccessView },
            new ResourceAccess { Resource = OutputDepthNormal, Type = ResourceAccessType.UnorderedAccessView },
            new ResourceAccess { Resource = OutputAlbedo, Type = ResourceAccessType.UnorderedAccessView },
        ];
    }
}
