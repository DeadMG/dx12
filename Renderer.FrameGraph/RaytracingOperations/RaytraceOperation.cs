namespace Renderer.FrameGraph.RaytracingOperations
{
    public class RaytraceOperation : IGraphOperation
    {
        public required GraphResource TLAS { get; init; }
        public required GraphResource SBT { get; init; }
        public required GraphResource LightData { get; init; }

        public required GraphResource OutputColour { get; init; }
        public required GraphResource OutputDepthNormal { get; init; }
        public required GraphResource OutputAlbedo { get; init; }

        public IEnumerable<IGraphResource> InputResources => [LightData, TLAS, SBT];
        public IEnumerable<IGraphResource> OutputResources => [OutputColour, OutputDepthNormal, OutputAlbedo];
    }
}
