namespace Renderer.Direct3D12.FrameGraph
{
    internal class RenderGraph
    {
        public List<IGraphOperation> Operations { get; } = new List<IGraphOperation>();
    }
}
