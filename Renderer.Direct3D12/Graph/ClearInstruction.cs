using Renderer.Scene.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class ClearInstruction : ID3D12GraphInstruction
    {
        private readonly ClearOperation clear;

        public ClearInstruction(ClearOperation clear)
        {
            this.clear = clear;
        }

        public void Execute(GraphExecutionContext context)
        {
            context.Resources.Permanent.CommandList.ClearRenderTargetView(
                context.Resources.HeapAccumulator.AddRenderTargetView(context.GraphResourceMapping[clear.Target]), 
                clear.ClearColour.AsColour4());
        }
    }
}
