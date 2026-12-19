namespace Renderer.FrameGraph.Definitions.Operations
{
    public class CopyOperation : IGraphOperation
    {
        public required IGraphResource Source { get; init; }
        public required IGraphResource Dest { get; init; }
        public required IEnumerable<IGraphOperation> Dependencies { get; init; }

        public IEnumerable<IGraphResource> ReadResources => [Source];
        public IEnumerable<IGraphResource> WriteResources => [Dest];
        public bool SideEffects => false;
    }
}
