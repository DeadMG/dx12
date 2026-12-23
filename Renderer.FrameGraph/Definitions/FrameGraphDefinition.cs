namespace Renderer.FrameGraph.Definitions
{
    public class FrameGraphDefinition
    {
        public required IGraphOperation[] Operations { get; init; }
        public required BackBufferResource Output { get; init; }
    }
}
