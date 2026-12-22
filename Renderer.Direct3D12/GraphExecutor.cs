using Data.Space;
using Renderer.Direct3D12.Graph;
using Renderer.Direct3D12.UIDraw;
using Renderer.FrameGraph;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Definitions.Operations;
using Renderer.FrameGraph.Instructions;
using Renderer.Scene.Operations;
using System;
using System.Linq;

namespace Renderer.Direct3D12
{
    internal class GraphExecutor
    {
        private readonly Vortice.Direct3D12.ID3D12CommandQueue directQueue;
        private readonly Vortice.DXGI.IDXGISwapChain swapChain;
        private readonly Vortice.Direct3D12.ID3D12Device10 device;
        private readonly Vortice.DXGI.Format backBufferFormat;
        private readonly UIRenderer renderer;
        private readonly RaytracingVolumeRenderer volumeRenderer;

        public GraphExecutor(Vortice.Direct3D12.ID3D12Device10 device, Vortice.DXGI.Format backBufferFormat, Vortice.Direct3D12.ID3D12CommandQueue directQueue, Vortice.DXGI.IDXGISwapChain swapChain, UIRenderer renderer, RaytracingVolumeRenderer volumeRenderer)
        {
            this.device = device;
            this.backBufferFormat = backBufferFormat;
            this.directQueue = directQueue;
            this.swapChain = swapChain;
            this.renderer = renderer;
            this.volumeRenderer = volumeRenderer;
        }

        public void Execute(Vortice.Direct3D12.ID3D12Resource backBuffer, ScreenSize screenSize, FrameResources resources, FrameGraphAnalysis graphAnalysis)
        {
            var context = new GraphExecutionContext
            {
                Resources = resources,
                ScreenSize = screenSize
            };

            context.GraphResourceMapping[graphAnalysis.BackBuffer] = backBuffer;

            var instructions = graphAnalysis.Instructions
                .Select(x => MapInstruction(graphAnalysis, x));

            foreach (var instruction in instructions)
            {
                instruction!.Execute(context);
            }
        }

        private ID3D12GraphInstruction MapInstruction(FrameGraphAnalysis graphAnalysis, IGraphInstruction instruction)
        {
            if (instruction is ExecuteOperation op) return GetOperation(op.Operation);
            if (instruction is Barrier barrier) return new BarrierInstruction(barrier);
            if (instruction is BeginResourceLifetime begin) return new BeginResourceInstruction(backBufferFormat, begin, graphAnalysis.IsUnorderedAccess(begin.Resource));
            if (instruction is Present) return new PresentInstruction(directQueue, swapChain);
            if (instruction is EndResourceLifetime) return new Nothing();

            throw new NotImplementedException();
        }

        private ID3D12GraphInstruction GetOperation(IGraphOperation operation)
        {
            if (operation is ClearOperation clear) return new ClearInstruction(clear);
            if (operation is CopyOperation copy) return new CopyInstruction(copy);
            if (operation is RasterOperation raster) return new RasterUIInstruction(raster, renderer);
            if (operation is RaytraceOperation raytrace) return new RaytraceVolumeInstruction(volumeRenderer, raytrace);

            throw new NotImplementedException();
        }

        private class Nothing : ID3D12GraphInstruction
        {
            public void Execute(GraphExecutionContext context) {}
        }
    }
}
