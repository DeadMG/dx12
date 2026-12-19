namespace Renderer.FrameGraph
{
    public interface IGraphOperation
    {
        IEnumerable<IGraphResource> InputResources { get; }
        IEnumerable<IGraphResource> OutputResources { get; }
    }
}
