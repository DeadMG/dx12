namespace Renderer.FrameGraph
{
    public interface IGraphResource
    {
        public IGraphResourceType Type { get; }
    }

    public class HistoryGraphResource : IGraphResource
    {
        public required GraphResource Of { get; init; }
        public required int Frames { get; init; }

        public IGraphResourceType Type => Of.Type;
    }

    public class GraphResource : IGraphResource
    {
        public required IGraphResourceType Type { get; init; }
        public required IResourceUsage Usage { get; init; }
    }
}
