using Platform.Contracts;
using Renderer.FrameGraph.Definitions;

namespace Renderer.Direct3D12.Passes.Operations
{
    public class DrawUIOperation : IGraphOperation
    {
        public required IUIDrawer Drawer { get; init; }

        public required IGraphResource RenderTarget { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [new ResourceAccess { Resource = RenderTarget, Type = ResourceAccessType.RenderTarget }];
        public IEnumerable<ResourceAccess> WriteResources => [new ResourceAccess { Resource = RenderTarget, Type = ResourceAccessType.RenderTarget }];
    }
}
