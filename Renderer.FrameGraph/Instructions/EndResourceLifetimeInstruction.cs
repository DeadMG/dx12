using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class EndResourceLifetimeInstruction : IGraphInstruction
    {
        public required GraphResource Resource { get; init; }
    }
}
