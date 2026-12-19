namespace Renderer.FrameGraph.Definitions.Operations
{
    public class PrepareTLASOperation : IGraphOperation
    {
        public required IGraphResource TLAS { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [];
        public IEnumerable<ResourceAccess> WriteResources => [new ResourceAccess { Resource = TLAS, Type = ResourceAccessType.RaytracingAccelerationStructure }];
    }
}
