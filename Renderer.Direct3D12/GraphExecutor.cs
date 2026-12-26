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
    internal class GraphExecutor : IDisposable
    {
        private readonly Vortice.Direct3D12.ID3D12CommandQueue directQueue;
        private readonly Vortice.DXGI.IDXGISwapChain swapChain;
        private readonly Vortice.DXGI.Format backBufferFormat;
        private readonly UIRenderer renderer;
        private readonly RaytracingVolumeRenderer volumeRenderer;
        private readonly Shaders.Rasteriser.Tonemap.RasterPixel tonemapShader;
        private readonly Vortice.Direct3D12.ID3D12PipelineState tonemapPipelineState;
        private readonly RayReconstruction? rayReconstruction;
        private GraphExecutionContext? previousFrameContext = null;

        public GraphExecutor(Vortice.DXGI.Format backBufferFormat, Vortice.Direct3D12.ID3D12CommandQueue directQueue, Vortice.DXGI.IDXGISwapChain swapChain, UIRenderer renderer, RaytracingVolumeRenderer volumeRenderer, Shaders.Rasteriser.Tonemap.RasterPixel tonemapShader, Vortice.Direct3D12.ID3D12PipelineState tonemapPipelineState, RayReconstruction? rayReconstruction)
        {
            this.backBufferFormat = backBufferFormat;
            this.directQueue = directQueue;
            this.swapChain = swapChain;
            this.renderer = renderer;
            this.volumeRenderer = volumeRenderer;
            this.tonemapShader = tonemapShader;
            this.tonemapPipelineState = tonemapPipelineState;
            this.rayReconstruction = rayReconstruction;
        }

        public void Execute(FrameStats stats, Vortice.Direct3D12.ID3D12Resource backBuffer, ScreenSize screenSize, FrameResources resources, FrameGraphAnalysis graphAnalysis)
        {
            var context = new GraphExecutionContext
            {
                Resources = resources,
                ScreenSize = screenSize
            };

            using (stats.Measure("Set up context"))
            {
                context.GraphResourceMapping[graphAnalysis.BackBuffer] = backBuffer;

                if (previousFrameContext != null)
                {
                    foreach (var pair in previousFrameContext.GraphResourceMapping)
                    {
                        // Use it or lose it. The previous frame may still be running on the GPU, so lose it once this frame is done.
                        var resource = pair.Key;
                        if (resource is BackBufferResource) continue;

                        var thisFrameResource = graphAnalysis.Resources.SingleOrDefault(x => x.Resource.Key == resource.Key);
                        if (thisFrameResource == null)
                        {
                            resources.DisposeOnFrameEnd(pair.Value);
                            continue;
                        }

                        if (resource.Type is TextureResourceType textureType)
                        {
                            if (textureType.Dimensions is BackBufferDimension)
                            {
                                if (previousFrameContext.ScreenSize == screenSize)
                                {
                                    context.GraphResourceMapping[thisFrameResource.Resource] = pair.Value;
                                    continue;
                                }
                            }
                        }

                        resources.DisposeOnFrameEnd(pair.Value);
                        continue;
                    }
                }
            }

            var instructions = graphAnalysis.Instructions
                .Select(x => (Instruction: x, Executor: MapInstruction(graphAnalysis, x)))
                .Where(x => x.Executor is not Nothing);

            foreach (var (instruction, executor) in instructions)
            {
                using (stats.Measure($"Execute {executor.GetType().Name}"))
                using (PixEventFor(instruction, resources))
                {
                    executor.Execute(context);
                }
            }

            previousFrameContext = context;
        }

        // Only the operations are worth naming. Presenting also closes the command list, so it can't be inside an event.
        private static IDisposable? PixEventFor(IGraphInstruction instruction, FrameResources resources)
        {
            return instruction is ExecuteOperationInstruction op ? new PixEvent(resources.CommandList, op.Operation.Id) : null;
        }

        private IGraphInstructionExecutor MapInstruction(FrameGraphAnalysis graphAnalysis, IGraphInstruction instruction)
        {
            if (instruction is ExecuteOperationInstruction op) return GetOperation(op.Operation);
            if (instruction is BarrierInstruction barrier) return new BarrierExecutor(barrier);
            if (instruction is BeginResourceLifetimeInstruction begin) return new BeginResourceExecutor(backBufferFormat, begin, graphAnalysis.GetResource(begin.Resource).AccessTypes);
            if (instruction is PresentInstruction) return new PresentExecutor(directQueue, swapChain);
            if (instruction is EndResourceLifetimeInstruction) return new Nothing();

            throw new NotImplementedException();
        }

        private IGraphInstructionExecutor GetOperation(IGraphOperation operation)
        {
            if (operation is ClearOperation clear) return new ClearExecutor(clear);
            if (operation is CopyOperation copy) return new CopyExecutor(copy);
            if (operation is RasterOperation raster) return new RasterUIExecutor(raster, renderer);
            if (operation is RaytraceOperation raytrace) return new RaytraceVolumeExecutor(volumeRenderer, raytrace);
            if (operation is DenoiseOperation denoise) return new DenoiseExecutor(denoise, rayReconstruction);
            if (operation is TonemapOperation tonemap) return new TonemapExecutor(tonemap, tonemapShader, tonemapPipelineState);

            throw new NotImplementedException();
        }

        public void Dispose()
        {
            if (previousFrameContext != null)
            {
                foreach(var resource in previousFrameContext.GraphResourceMapping)
                {
                    if (resource.Key is BackBufferResource) continue;
                    resource.Value.Dispose();
                }
            }
        }

        private class Nothing : IGraphInstructionExecutor
        {
            public void Execute(GraphExecutionContext context) {}
        }
    }
}
