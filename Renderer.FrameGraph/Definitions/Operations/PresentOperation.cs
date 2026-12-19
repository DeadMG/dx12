namespace Renderer.FrameGraph.Definitions.Operations
{
    public class PresentOperation : IGraphOperation
    {
        public required IGraphResource SourceTexture { get; init; }
        public required IEnumerable<IGraphOperation> Dependencies { get; init; }

        public IEnumerable<IGraphResource> ReadResources => [SourceTexture];
        public IEnumerable<IGraphResource> WriteResources => [];
        public bool SideEffects => true;
    }
}
