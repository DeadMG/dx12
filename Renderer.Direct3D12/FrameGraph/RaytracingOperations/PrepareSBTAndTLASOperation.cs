namespace Renderer.Direct3D12.FrameGraph.RaytracingOperations
{
    internal class PrepareSBTAndTLASOperation : IGraphOperation
    {
        public required GraphResource InstanceData { get; init; }

        public required GraphResource TLASScratch { get; init; }
        public required GraphResource TLAS { get; init; }
        public required GraphResource SBT { get; init; }

        public IEnumerable<IGraphResource> InputResources => [InstanceData];
        public IEnumerable<IGraphResource> OutputResources => [SBT, TLAS];
    }
}
