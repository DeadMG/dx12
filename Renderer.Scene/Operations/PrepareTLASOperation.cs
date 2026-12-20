using Simulation;
using Renderer.FrameGraph.Definitions;
using System.Collections.Generic;

namespace Renderer.Scene.Operations
{
    public class PrepareTLASOperation : IGraphOperation
    {
        public required IGraphResource TLAS { get; init; }

        public required Volume Volume { get; init; }
        public required Camera Camera { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = TLAS, Type = ResourceAccessType.RaytracingAccelerationStructure, Mode = ResourceAccessMode.Write }
        ];

        public GraphSyncType SyncType => GraphSyncType.BuildAS;
    }
}
