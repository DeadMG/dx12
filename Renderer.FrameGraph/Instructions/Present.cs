using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class Present : IGraphInstruction
    {
        public required IGraphResource Target { get; init; }
    }
}
