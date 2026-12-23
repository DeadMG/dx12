using System;
using System.Collections.Generic;
using System.Linq;
using Data.Space;
using Renderer.Direct3D12.Shaders;
using Renderer.Direct3D12.Shaders.Data;
using Util;

namespace Renderer.Direct3D12.UIDraw
{
    internal class UIRenderer : IDisposable
    {
        private readonly DisposeTracker tracker = new DisposeTracker();
        private readonly Shaders.Rasteriser.SingleColourTriangle.RasterPixel trianglePixelShader;
        private readonly Shaders.Rasteriser.SingleColourTriangle.RasterVertex triangleVertexShader;
        private readonly Shaders.Rasteriser.SingleColourLine.RasterPixel linePixelShader;
        private readonly Shaders.Rasteriser.SingleColourLine.RasterVertex lineVertexShader;
        private readonly Vortice.Direct3D12.ID3D12PipelineState trianglePipelineState;
        private readonly Vortice.Direct3D12.ID3D12PipelineState linePipelineState;
        private readonly Vortice.Direct3D12.ID3D12GraphicsCommandList7 commandList;

        public UIRenderer(Vortice.Direct3D12.ID3D12Device10 device, Vortice.Direct3D12.ID3D12GraphicsCommandList7 commandList, Vortice.DXGI.Format renderTargetFormat)
        {
            this.commandList = commandList;
            trianglePixelShader = tracker.Track(new Shaders.Rasteriser.SingleColourTriangle.RasterPixel(device));
            triangleVertexShader = tracker.Track(new Shaders.Rasteriser.SingleColourTriangle.RasterVertex(device));

            trianglePipelineState = tracker.Track(device.CreateGraphicsPipelineState(CreateRasteriserPipelineState(triangleVertexShader, trianglePixelShader, Vortice.Direct3D12.PrimitiveTopologyType.Triangle, renderTargetFormat)));

            linePixelShader = tracker.Track(new Shaders.Rasteriser.SingleColourLine.RasterPixel(device));
            lineVertexShader = tracker.Track(new Shaders.Rasteriser.SingleColourLine.RasterVertex(device));

            linePipelineState = tracker.Track(device.CreateGraphicsPipelineState(CreateRasteriserPipelineState(lineVertexShader, linePixelShader, Vortice.Direct3D12.PrimitiveTopologyType.Line, renderTargetFormat)));
        }

        public void Draw(FrameResources resources, ScreenSize size, Vortice.Direct3D12.ID3D12Resource renderTarget, IList<IDrawOperation> operations)
        {
            var triangles = operations.OfType<DrawClipTriangle>().Select(x => new RasterTriangle { A = x.A, B = x.B, C = x.C, Colour = (x.Brush as SolidBrush).Colour.AsVector() }).ToArray();

            if (triangles.Length > 0)
            {
                var pullIndex = resources.HeapAccumulator.AddStructuredBuffer(resources.TransferToUpload(triangles));
                RasterPrimitives(resources, size, trianglePipelineState, triangleVertexShader, Vortice.Direct3D.PrimitiveTopology.TriangleList, renderTarget, (uint)triangles.Length, new VertexTriangleParameters { TrianglesIndex = pullIndex });
            }

            var lines = operations.OfType<DrawClipLine>().Select(x => new RasterLine { A = x.A, B = x.B, Colour = (x.Brush as SolidBrush).Colour.AsVector() }).ToArray();

            if (lines.Length > 0)
            {
                var pullIndex = resources.HeapAccumulator.AddStructuredBuffer(resources.TransferToUpload(lines));
                RasterPrimitives(resources, size, linePipelineState, lineVertexShader, Vortice.Direct3D.PrimitiveTopology.LineList, renderTarget, (uint)lines.Length, new VertexLineParameters { LinesIndex = pullIndex });
            }
        }

        public void Dispose() => tracker.Dispose();

        private void RasterPrimitives<Params>(FrameResources resources, ScreenSize size, Vortice.Direct3D12.ID3D12PipelineState state, IRasteriserShader vertexShader, Vortice.Direct3D.PrimitiveTopology topology, Vortice.Direct3D12.ID3D12Resource renderTarget,  uint instances, Params shaderParams)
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

            if (topology == Vortice.Direct3D.PrimitiveTopology.TriangleList) commandList.DrawInstanced(3, instances, 0, 0);
            if (topology == Vortice.Direct3D.PrimitiveTopology.LineList) commandList.DrawInstanced(2, instances, 0, 0);
        }

        private Vortice.Direct3D12.GraphicsPipelineStateDescription CreateRasteriserPipelineState(IRasteriserShader vertex, IRasteriserShader pixel, Vortice.Direct3D12.PrimitiveTopologyType topology, Vortice.DXGI.Format renderTargetFormat)
        {
            return new Vortice.Direct3D12.GraphicsPipelineStateDescription
            {
                VertexShader = vertex.DXIL,
                PixelShader = pixel.DXIL,
                RootSignature = vertex.RootSignature,
                RenderTargetFormats = [renderTargetFormat],
                SampleMask = 0xFFFFFFFF,
                SampleDescription = Vortice.DXGI.SampleDescription.Default,
                NodeMask = 0,
                Flags = Vortice.Direct3D12.PipelineStateFlags.None,
                RasterizerState = new Vortice.Direct3D12.RasterizerDescription
                {
                    FillMode = Vortice.Direct3D12.FillMode.Solid,
                    CullMode = Vortice.Direct3D12.CullMode.None,
                    DepthClipEnable = false,
                    MultisampleEnable = false,
                },
                PrimitiveTopologyType = topology,
                DepthStencilState = new Vortice.Direct3D12.DepthStencilDescription
                {
                    StencilEnable = false,
                    DepthEnable = false,
                },
                BlendState = new Vortice.Direct3D12.BlendDescription
                {
                    RenderTarget = new Vortice.Direct3D12.BlendDescription.RenderTarget__FixedBuffer
                    {
                        e0 = new Vortice.Direct3D12.RenderTargetBlendDescription
                        {
                            RenderTargetWriteMask = Vortice.Direct3D12.ColorWriteEnable.All,
                            BlendEnable = true,
                            SourceBlend = Vortice.Direct3D12.Blend.SourceAlpha,
                            SourceBlendAlpha = Vortice.Direct3D12.Blend.One,
                            DestinationBlend = Vortice.Direct3D12.Blend.InverseSourceAlpha,
                            DestinationBlendAlpha = Vortice.Direct3D12.Blend.InverseSourceAlpha,
                            BlendOperation = Vortice.Direct3D12.BlendOperation.Add,
                            BlendOperationAlpha = Vortice.Direct3D12.BlendOperation.Add,
                        }
                    }
                }
            };
        }
    }
}
