namespace Renderer.FrameGraph.Definitions.Operations
{
    public class RasterOperation : IGraphOperation
    {
        public required IGraphResource RenderTarget { get; init; }
        public required IEnumerable<IGraphOperation> Dependencies { get; init; }

        public IEnumerable<IGraphResource> ReadResources => [RenderTarget];
        public IEnumerable<IGraphResource> WriteResources => [RenderTarget];
        public bool SideEffects => false;
    }
}
