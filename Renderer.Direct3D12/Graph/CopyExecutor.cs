using Renderer.FrameGraph.Definitions.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class CopyExecutor : IGraphInstructionExecutor
    {
        private readonly CopyOperation copy;

        public CopyExecutor(CopyOperation copy)
        {
            this.copy = copy;
        }

        public void Execute(GraphExecutionContext context)
        {
            context.Resources.CommandList.CopyResource(
                context.GraphResourceMapping[copy.Destination],
                context.GraphResourceMapping[copy.Source]);
        }
    }
}
