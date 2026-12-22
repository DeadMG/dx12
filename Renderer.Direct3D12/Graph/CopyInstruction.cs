using Renderer.FrameGraph.Definitions.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class CopyInstruction : ID3D12GraphInstruction
    {
        private readonly CopyOperation copy;

        public CopyInstruction(CopyOperation copy)
        {
            this.copy = copy;
        }

        public void Execute(GraphExecutionContext context)
        {
            context.Resources.Permanent.CommandList.CopyResource(
                context.GraphResourceMapping[copy.Destination],
                context.GraphResourceMapping[copy.Source]);
        }
    }
}
