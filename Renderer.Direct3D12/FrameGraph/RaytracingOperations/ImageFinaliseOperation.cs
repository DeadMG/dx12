namespace Renderer.Direct3D12.FrameGraph.RaytracingOperations
{
    internal class ImageFinaliseOperation : IGraphOperation
    {
        public required GraphResource InputAlbedoEmission { get; init; }
        public required GraphResource InputIlluminance { get; init; }
        public required GraphResource OutputIlluminance { get; init; }

        public IEnumerable<IGraphResource> InputResources => [InputAlbedoEmission, InputIlluminance];
        public IEnumerable<IGraphResource> OutputResources => [OutputIlluminance];
    }
}
