namespace Renderer.Direct3D12.FrameGraph.RaytracingOperations
{
    internal class AtrousPassOperation : IGraphOperation
    {
        public required GraphResource InputDepthNormal { get; init; }
        public required GraphResource InputIlluminance { get; init; }
        public required GraphResource InputVariance { get; init; }
        public required GraphResource OutputIlluminance { get; init; }
        public required GraphResource OutputVariance { get; init; }

        public IEnumerable<IGraphResource> InputResources => [InputDepthNormal, InputIlluminance, InputVariance];
        public IEnumerable<IGraphResource> OutputResources => [OutputIlluminance, OutputVariance];
    }
}
