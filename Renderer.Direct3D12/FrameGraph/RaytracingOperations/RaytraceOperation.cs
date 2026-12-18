namespace Renderer.Direct3D12.FrameGraph.RaytracingOperations
{
    internal class RaytraceOperation : IGraphOperation
    {
        public required GraphResource TLAS { get; init; }
        public required GraphResource SBT { get; init; }
        public required GraphResource LightData { get; init; }
        public required HistoryGraphResource HistoryIlluminance { get; init; }

        public required GraphResource OutputIlluminance { get; init; }
        public required GraphResource OutputDepthNormal { get; init; }
        public required GraphResource OutputAlbedoEmission { get; init; }

        public IEnumerable<IGraphResource> InputResources => [HistoryIlluminance, LightData, TLAS, SBT];
        public IEnumerable<IGraphResource> OutputResources => [OutputIlluminance, OutputDepthNormal, OutputAlbedoEmission];
    }
}
