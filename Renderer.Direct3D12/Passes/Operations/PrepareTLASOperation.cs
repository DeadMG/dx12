using Renderer.FrameGraph.Definitions;
using Simulation;

namespace Renderer.Direct3D12.Passes.Operations
{
    public class PrepareTLASOperation : IGraphOperation
    {
        public required Volume Volume { get; init; }

        public required IGraphResource TLAS { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [];
        public IEnumerable<ResourceAccess> WriteResources => [new ResourceAccess { Resource = TLAS, Type = ResourceAccessType.RaytracingAccelerationStructure }];
    }
}
