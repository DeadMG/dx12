using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class PresentInstruction : IGraphInstruction
    {
        public required IGraphResource Target { get; init; }
    }
}
