namespace Renderer.Direct3D12.FrameGraph.RaytracingOperations
{
    internal class ComputeMeanVarianceOperation : IGraphOperation
    {
        public required GraphResource InputDepthNormal { get; init; }
        public required GraphResource InputIlluminance { get; init; }
        public required GraphResource OutputVariance { get; init; }
        public required GraphResource OutputMean { get; init; }

        public IEnumerable<IGraphResource> InputResources => [InputDepthNormal, InputIlluminance];
        public IEnumerable<IGraphResource> OutputResources => [OutputVariance, OutputMean];
    }
}
