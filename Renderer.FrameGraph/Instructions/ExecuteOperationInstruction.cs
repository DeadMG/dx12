using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class ExecuteOperationInstruction : IGraphInstruction
    {
        public required IGraphOperation Operation { get; init; }
    }
}
