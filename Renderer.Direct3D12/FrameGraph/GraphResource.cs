namespace Renderer.Direct3D12.FrameGraph
{
    internal interface IGraphResource
    {
        public IGraphResourceType Type { get; }
    }

    internal class HistoryGraphResource : IGraphResource
    {
        public required GraphResource Of { get; init; }
        public required int Frames { get; init; }

        public IGraphResourceType Type => Of.Type;
    }

    internal class GraphResource : IGraphResource
    {
        public required IGraphResourceType Type { get; init; }
        public required IResourceUsage Usage { get; init; }
    }
}
