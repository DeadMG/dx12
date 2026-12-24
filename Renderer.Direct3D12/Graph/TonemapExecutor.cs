using Renderer.Direct3D12.Shaders.Data;
using Renderer.FrameGraph.Definitions.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class TonemapExecutor : IGraphInstructionExecutor
    {
        private readonly TonemapOperation tonemap;
        private readonly Shaders.Rasteriser.Tonemap.RasterPixel pixelShader;
        private readonly Vortice.Direct3D12.ID3D12PipelineState pipelineState;

        public TonemapExecutor(TonemapOperation tonemap, Shaders.Rasteriser.Tonemap.RasterPixel pixelShader, Vortice.Direct3D12.ID3D12PipelineState pipelineState)
        {
            this.tonemap = tonemap;
            this.pixelShader = pixelShader;
            this.pipelineState = pipelineState;
        }

        public void Execute(GraphExecutionContext context)
        {
            var commandList = context.Resources.CommandList;
            var source = context.GraphResourceMapping[tonemap.Source];
            var sourceIndex = context.Resources.HeapAccumulator.Add2DUAV(source);

            commandList.SetDescriptorHeaps(context.Resources.HeapAccumulator.GetHeaps());

            commandList.SetPipelineState(pipelineState);
            commandList.IASetPrimitiveTopology(Vortice.Direct3D.PrimitiveTopology.TriangleList);

            commandList.SetGraphicsRootSignature(pixelShader.RootSignature);
            commandList.SetGraphicsRoot32BitConstants(0, [new TonemapRootParameters {
                Exposure = 1,
                LinearHDRTextureIndex = sourceIndex
            }], 0);

            commandList.RSSetViewport(0, 0, context.ScreenSize.Width, context.ScreenSize.Height);
            commandList.RSSetScissorRect(context.ScreenSize.Width, context.ScreenSize.Height);

            commandList.OMSetRenderTargets(context.Resources.HeapAccumulator.AddRenderTargetView(
                context.GraphResourceMapping[tonemap.Destination], 
                new Vortice.Direct3D12.RenderTargetViewDescription { 
                    ViewDimension = Vortice.Direct3D12.RenderTargetViewDimension.Texture2D,
                    Format = Vortice.DXGI.Format.R8G8B8A8_UNorm_SRgb
                }));

            commandList.DrawInstanced(3, 2, 0, 0);
        }
    }
}
