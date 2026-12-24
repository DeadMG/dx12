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
        public required IGraphResource OutputDepth { get; init; }
        public required IGraphResource OutputNormalRoughness { get; init; }
        public required IGraphResource OutputAlbedo { get; init; }

        // Where each pixel's surface was last frame, relative to where it is now, in pixels and without jitter.
        public required IGraphResource OutputMotionVectors { get; init; }

        // Constant until materials have specular properties, but DLSS needs them as inputs.
        public required IGraphResource OutputSpecularAlbedo { get; init; }
        public required IGraphResource OutputSpecularHitDistance { get; init; }

        public required Volume Volume { get; init; }
        public required Camera Camera { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = OutputColour, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputDepth, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputNormalRoughness, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputAlbedo, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputMotionVectors, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputSpecularAlbedo, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
            new ResourceAccess { Resource = OutputSpecularHitDistance, Type = ResourceAccessType.UnorderedAccessView, Mode = ResourceAccessMode.Write },
        ];

        public GraphSyncType SyncType => GraphSyncType.Raytrace;
    }
}
