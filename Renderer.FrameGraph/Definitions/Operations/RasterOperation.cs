using Platform.Contracts;
using System.Collections.Generic;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class RasterOperation : IGraphOperation
    {
        public required IGraphResource RenderTarget { get; init; }
        public required IUIDrawer Drawer { get; init; }

        public required string Id { get; init; }

        public IEnumerable<ResourceAccess> ResourceAccesses => [
            new ResourceAccess { Resource = RenderTarget, Type = ResourceAccessType.RenderTarget, Mode = ResourceAccessMode.ReadWrite }
        ];

        public GraphSyncType SyncType => GraphSyncType.RenderTarget;
    }
}
