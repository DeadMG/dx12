namespace Renderer.FrameGraph.Definitions
{
    public class Graph
    {
        public required IGraphOperation[] Operations { get; init; }
        public required IGraphResource Output { get; init; }
    }
}
