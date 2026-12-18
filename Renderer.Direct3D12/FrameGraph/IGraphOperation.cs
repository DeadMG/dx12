namespace Renderer.Direct3D12.FrameGraph
{
    internal interface IGraphOperation
    {
        IEnumerable<IGraphResource> InputResources { get; }
        IEnumerable<IGraphResource> OutputResources { get; }
    }
}
