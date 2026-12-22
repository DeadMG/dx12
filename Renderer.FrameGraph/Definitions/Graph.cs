namespace Renderer.FrameGraph.Definitions
{
    public class Graph
    {
        public required IGraphOperation[] Operations { get; init; }
        public required BackBufferResource Output { get; init; }
    }
}
