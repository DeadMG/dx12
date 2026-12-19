namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphOperation
    {
        IEnumerable<IGraphResource> ReadResources { get; }
        IEnumerable<IGraphResource> WriteResources { get; }
        bool SideEffects { get; }

        IEnumerable<IGraphOperation> Dependencies { get; }
    }
}
