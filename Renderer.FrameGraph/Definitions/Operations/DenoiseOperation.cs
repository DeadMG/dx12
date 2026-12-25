using System.Collections.Generic;

namespace Renderer.FrameGraph.Definitions.Operations
{
    // Takes noisy linear HDR colour, so it has to run before the tonemap.
    public class DenoiseOperation : IGraphOperation
    {
        public required IGraphResource Colour { get; init; }
        public required IGraphResource Depth { get; init; }
        public required IGraphResource NormalRoughness { get; init; }
        public required IGraphResource Albedo { get; init; }
        public required IGraphResource MotionVectors { get; init; }
        public required IGraphResource SpecularAlbedo { get; init; }
        public required IGraphResource SpecularHitDistance { get; init; }

        public required IGraphResource Output { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            Read(Colour),
            Read(Depth),
            Read(NormalRoughness),
            Read(Albedo),
            Read(MotionVectors),
            Read(SpecularAlbedo),
            Read(SpecularHitDistance),
            new ResourceAccess { Resource = Output, Type = ResourceAccessType.Common, Mode = ResourceAccessMode.Write },
        ];

        public GraphSyncType SyncType => GraphSyncType.All;

        public string Id => "Denoise";

        private static ResourceAccess Read(IGraphResource resource) =>
            new ResourceAccess { Resource = resource, Type = ResourceAccessType.Common, Mode = ResourceAccessMode.Read };
    }
}
