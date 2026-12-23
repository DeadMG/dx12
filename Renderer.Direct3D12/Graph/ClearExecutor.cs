using Renderer.Scene.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class ClearExecutor : IGraphInstructionExecutor
    {
        private readonly ClearOperation clear;

        public ClearExecutor(ClearOperation clear)
        {
            this.clear = clear;
        }

        public void Execute(GraphExecutionContext context)
        {
            context.Resources.CommandList.ClearRenderTargetView(
                context.Resources.HeapAccumulator.AddRenderTargetView(context.GraphResourceMapping[clear.Target]), 
                clear.ClearColour.AsColour4());
        }
    }
}
