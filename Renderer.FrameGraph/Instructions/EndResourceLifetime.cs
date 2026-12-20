using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class EndResourceLifetime : IGraphInstruction
    {
        public required GraphResource Resource { get; init; }
    }
}
