using Data.Space;
using Renderer.Direct3D12.Shaders.Data;
using Util;

namespace Renderer.Direct3D12.UIDraw
{
    internal class UIRenderer : IDisposable
    {
        private readonly DisposeTracker tracker = new DisposeTracker();
        private readonly Shaders.Rasteriser.SingleColourTriangle.RasterPixel pixelShader;
        private readonly Shaders.Rasteriser.SingleColourTriangle.RasterVertex vertexShader;
        private readonly Vortice.Direct3D12.ID3D12PipelineState simplePipelineState;

        public UIRenderer(PermanentResources permanent, Vortice.DXGI.Format renderTargetFormat)
        {
            var device = permanent.Device;
            pixelShader = tracker.Track(new Shaders.Rasteriser.SingleColourTriangle.RasterPixel(device));
            vertexShader = tracker.Track(new Shaders.Rasteriser.SingleColourTriangle.RasterVertex(device));

            simplePipelineState = tracker.Track(device.CreateGraphicsPipelineState(new Vortice.Direct3D12.GraphicsPipelineStateDescription
            {
                VertexShader = vertexShader.DXIL,
                PixelShader = pixelShader.DXIL,
                RootSignature = vertexShader.RootSignature,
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
                PrimitiveTopologyType = Vortice.Direct3D12.PrimitiveTopologyType.Triangle,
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
            }));
        }

        public void Draw(FrameResources resources, ScreenSize size, Vortice.Direct3D12.ID3D12Resource renderTarget, IList<IDrawOperation> operations)
        {
            var commandList = resources.Permanent.CommandList;

            var simples = operations.OfType<DrawClipTriangle>().ToArray();

            if (simples.Length == 0) return;

            var triangles = simples.Select(x => new RasterTriangle { A = x.A, B = x.B, C = x.C, Colour = (x.Brush as SolidBrush).Colour.AsVector() }).ToArray();

            var pullIndex = resources.HeapAccumulator.AddStructuredBuffer(resources.TransferToUpload(triangles));

            commandList.SetPipelineState(simplePipelineState);
            commandList.IASetPrimitiveTopology(Vortice.Direct3D.PrimitiveTopology.TriangleList);

            commandList.SetGraphicsRootSignature(vertexShader.RootSignature);
            commandList.SetGraphicsRoot32BitConstants(0, [new VertexParameters { TrianglesIndex = pullIndex }], 0);

            commandList.RSSetViewport(0, 0, size.Width, size.Height);
            commandList.RSSetScissorRect(size.Width, size.Height);

            commandList.OMSetRenderTargets(resources.HeapAccumulator.AddRenderTargetView(renderTarget));

            commandList.DrawInstanced(3, (uint)triangles.Length, 0, 0);
        }

        public void Dispose() => tracker.Dispose();
    }
}
