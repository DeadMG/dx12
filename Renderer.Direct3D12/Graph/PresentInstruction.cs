namespace Renderer.Direct3D12.Graph
{
    internal class PresentInstruction : ID3D12GraphInstruction
    {
        private readonly Vortice.Direct3D12.ID3D12CommandQueue directQueue;
        private readonly Vortice.DXGI.IDXGISwapChain swapChain;

        public PresentInstruction(Vortice.Direct3D12.ID3D12CommandQueue directQueue, Vortice.DXGI.IDXGISwapChain swapChain)
        {
            this.directQueue = directQueue;
            this.swapChain = swapChain;
        }

        public void Execute(GraphExecutionContext context)
        {
            context.Resources.Permanent.CommandList.Close();
            directQueue.ExecuteCommandList(context.Resources.Permanent.CommandList);
            swapChain.Present(1, Vortice.DXGI.PresentFlags.None);
        }
    }
}
