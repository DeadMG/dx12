namespace Renderer.FrameGraph.Definitions.Operations
{
    public class PrepareTLASOperation : IGraphOperation
    {
        public required IGraphResource TLAS { get; init; }
        public required IEnumerable<IGraphOperation> Dependencies { get; init; }

        public IEnumerable<IGraphResource> ReadResources => [];
        public IEnumerable<IGraphResource> WriteResources => [TLAS];
        public bool SideEffects => false;
    }
}
