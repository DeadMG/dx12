namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphResource
    {
        public IGraphResourceType Type { get; }
        public GraphResourceKey Key { get; }
    }

    public class HistoryGraphResource : IGraphResource
    {
        public required GraphResource Of { get; init; }
        public required int Frames { get; init; }

        public IGraphResourceType Type => Of.Type;
        public GraphResourceKey Key => Of.Key;
    }

    public class GraphResource : IGraphResource
    {
        public required IGraphResourceType Type { get; init; }
        public required GraphResourceKey Key { get; init; }
    }
}
