using Vortice.Direct3D12;
using Vortice.DXGI;

namespace Renderer.Direct3D12.Graph
{
    internal class PresentExecutor : IGraphInstructionExecutor
    {
        private readonly ID3D12CommandQueue directQueue;
        private readonly IDXGISwapChain swapChain;

        public PresentExecutor(ID3D12CommandQueue directQueue, IDXGISwapChain swapChain)
        {
            this.directQueue = directQueue;
            this.swapChain = swapChain;
        }

        public void Execute(GraphExecutionContext context)
        {
            context.Resources.CommandList.Close();
            directQueue.ExecuteCommandList(context.Resources.CommandList);
            swapChain.Present(1, PresentFlags.None);
        }
    }
}
