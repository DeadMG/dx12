using System;
using System.Collections.Generic;
using System.Linq;
using Data.Space;
using Renderer.Direct3D12.Shaders;
using Renderer.Direct3D12.Shaders.Data;
using Util;
using Vortice.Direct3D;
using Vortice.Direct3D12;
using Vortice.DXGI;

namespace Renderer.Direct3D12.UIDraw
{
    internal class UIRenderer : IDisposable
    {
        private readonly DisposeTracker tracker = new DisposeTracker();
        private readonly Shaders.Rasteriser.SingleColourTriangle.RasterPixel trianglePixelShader;
        private readonly Shaders.Rasteriser.SingleColourTriangle.RasterVertex triangleVertexShader;
        private readonly Shaders.Rasteriser.SingleColourLine.RasterPixel linePixelShader;
        private readonly Shaders.Rasteriser.SingleColourLine.RasterVertex lineVertexShader;
        private readonly ID3D12PipelineState trianglePipelineState;
        private readonly ID3D12PipelineState linePipelineState;
        private readonly ID3D12GraphicsCommandList commandList;

        public UIRenderer(ID3D12Device device, ID3D12GraphicsCommandList commandList, Format renderTargetFormat)
        {
            this.commandList = commandList;
            trianglePixelShader = tracker.Track(new Shaders.Rasteriser.SingleColourTriangle.RasterPixel(device));
            triangleVertexShader = tracker.Track(new Shaders.Rasteriser.SingleColourTriangle.RasterVertex(device));

            trianglePipelineState = tracker.Track(device.CreateGraphicsPipelineState(CreateRasteriserPipelineState(triangleVertexShader, trianglePixelShader, PrimitiveTopologyType.Triangle, renderTargetFormat)));

            linePixelShader = tracker.Track(new Shaders.Rasteriser.SingleColourLine.RasterPixel(device));
            lineVertexShader = tracker.Track(new Shaders.Rasteriser.SingleColourLine.RasterVertex(device));

            linePipelineState = tracker.Track(device.CreateGraphicsPipelineState(CreateRasteriserPipelineState(lineVertexShader, linePixelShader, PrimitiveTopologyType.Line, renderTargetFormat)));
        }

        public void Draw(FrameResources resources, ScreenSize size, ID3D12Resource renderTarget, IList<IDrawOperation> operations)
        {
            var triangles = operations.OfType<DrawClipTriangle>().Select(x => new RasterTriangle { A = x.A, B = x.B, C = x.C, Colour = (x.Brush as SolidBrush).Colour.AsVector() }).ToArray();

            if (triangles.Length > 0)
            {
                var pullIndex = resources.HeapAccumulator.AddStructuredBuffer(resources.TransferToUpload(triangles));
                RasterPrimitives(resources, size, trianglePipelineState, triangleVertexShader, PrimitiveTopology.TriangleList, renderTarget, (uint)triangles.Length, new VertexTriangleParameters { TrianglesIndex = pullIndex });
            }

            var lines = operations.OfType<DrawClipLine>().Select(x => new RasterLine { A = x.A, B = x.B, Colour = (x.Brush as SolidBrush).Colour.AsVector() }).ToArray();

            if (lines.Length > 0)
            {
                var pullIndex = resources.HeapAccumulator.AddStructuredBuffer(resources.TransferToUpload(lines));
                RasterPrimitives(resources, size, linePipelineState, lineVertexShader, PrimitiveTopology.LineList, renderTarget, (uint)lines.Length, new VertexLineParameters { LinesIndex = pullIndex });
            }
        }

        public void Dispose() => tracker.Dispose();

        private void RasterPrimitives<Params>(FrameResources resources, ScreenSize size, ID3D12PipelineState state, IRasteriserShader vertexShader, PrimitiveTopology topology, ID3D12Resource renderTarget,  uint instances, Params shaderParams)
            where Params : unmanaged
        {
            commandList.SetDescriptorHeaps(resources.HeapAccumulator.GetHeaps());

            commandList.SetPipelineState(state);
            commandList.IASetPrimitiveTopology(topology);

            commandList.SetGraphicsRootSignature(vertexShader.RootSignature);
            commandList.SetGraphicsRoot32BitConstants(0, [shaderParams], 0);

            commandList.RSSetViewport(0, 0, size.Width, size.Height);
            commandList.RSSetScissorRect(size.Width, size.Height);

            commandList.OMSetRenderTargets(resources.HeapAccumulator.AddRenderTargetView(renderTarget));

            if (topology == PrimitiveTopology.TriangleList) commandList.DrawInstanced(3, instances, 0, 0);
            if (topology == PrimitiveTopology.LineList) commandList.DrawInstanced(2, instances, 0, 0);
        }

        private GraphicsPipelineStateDescription CreateRasteriserPipelineState(IRasteriserShader vertex, IRasteriserShader pixel, PrimitiveTopologyType topology, Format renderTargetFormat)
        {
            return new GraphicsPipelineStateDescription
            {
                VertexShader = vertex.DXIL,
                PixelShader = pixel.DXIL,
                RootSignature = vertex.RootSignature,
                RenderTargetFormats = [renderTargetFormat],
                SampleMask = 0xFFFFFFFF,
                SampleDescription = SampleDescription.Default,
                NodeMask = 0,
                Flags = PipelineStateFlags.None,
                RasterizerState = new RasterizerDescription
                {
                    FillMode = FillMode.Solid,
                    CullMode = CullMode.None,
                    DepthClipEnable = false,
                    MultisampleEnable = false,
                },
                PrimitiveTopologyType = topology,
                DepthStencilState = new DepthStencilDescription
                {
                    StencilEnable = false,
                    DepthEnable = false,
                },
                BlendState = new BlendDescription
                {
                    RenderTarget = new BlendDescription.RenderTarget__FixedBuffer
                    {
                        e0 = new RenderTargetBlendDescription
                        {
                            RenderTargetWriteMask = ColorWriteEnable.All,
                            BlendEnable = true,
                            SourceBlend = Blend.SourceAlpha,
                            SourceBlendAlpha = Blend.One,
                            DestinationBlend = Blend.InverseSourceAlpha,
                            DestinationBlendAlpha = Blend.InverseSourceAlpha,
                            BlendOperation = BlendOperation.Add,
                            BlendOperationAlpha = BlendOperation.Add,
                        }
                    }
                }
            };
        }
    }
}
