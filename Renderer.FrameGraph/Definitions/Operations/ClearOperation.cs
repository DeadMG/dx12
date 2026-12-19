using System.Numerics;

namespace Renderer.FrameGraph.Definitions.Operations
{
    public class ClearOperation : IGraphOperation
    {
        public required IGraphResource Target { get; init; }
        public required Vector4 ClearColour { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [];
        public IEnumerable<ResourceAccess> WriteResources => [new ResourceAccess { Resource = Target, Type = ResourceAccessType.RenderTarget }];
    }
}
