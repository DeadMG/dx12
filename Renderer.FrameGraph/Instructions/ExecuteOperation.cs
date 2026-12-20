using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    public class ExecuteOperation : IGraphInstruction
    {
        public required IGraphOperation Operation { get; init; }
    }
}
