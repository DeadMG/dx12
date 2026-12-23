using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class BeginResourceLifetimeInstruction : IGraphInstruction
    {
        public required GraphResource Resource { get; init; }
        public required ResourceAccessType Access { get; init; } 
    }
}
