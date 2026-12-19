using Platform.Contracts;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class RasterOperation : IGraphOperation
    {
        public required IGraphResource RenderTarget { get; init; }
        public required IUIDrawer Drawer { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [new ResourceAccess { Resource = RenderTarget, Type = ResourceAccessType.RenderTarget }];
        public IEnumerable<ResourceAccess> WriteResources => [new ResourceAccess { Resource = RenderTarget, Type = ResourceAccessType.RenderTarget }];
    }
}
