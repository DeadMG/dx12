using Data.Space;
using Renderer.Direct3D12.Graph;
using Renderer.FrameGraph;
using Renderer.FrameGraph.Definitions;
using Renderer.Scene.Operations;

namespace Renderer.Direct3D12
{
    public class GraphExecutor
    {
        private readonly GraphAllocationAnalyzer allocationAnalyzer;
        private readonly Vortice.Direct3D12.ID3D12Device10 device;

        public GraphExecutor(Vortice.Direct3D12.ID3D12Device10 device, Vortice.DXGI.Format backBufferFormat)
        {
            this.device = device;
            allocationAnalyzer = new GraphAllocationAnalyzer(device, backBufferFormat);
        }

        public void Execute(ScreenSize screenSize, FrameGraphAnalysis graphAnalysis)
        {
            var allocationInfo = allocationAnalyzer.AnalyzeAllocations(screenSize, graphAnalysis);


        }

        private ID3D12GraphInstruction GetOperation(IGraphOperation operation)
        {
            if (operation is ClearOperation clear)
            {

            }
        }
    }
}
