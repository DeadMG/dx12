using Data.Space;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;

namespace Renderer.Direct3D12.Graph
{
    internal class BeginResourceInstruction : ID3D12GraphInstruction
    {
        private readonly BeginResourceLifetime begin;
        private readonly bool isUAV;
        private readonly Vortice.DXGI.Format backBufferFormat;

        public BeginResourceInstruction(Vortice.DXGI.Format backBufferFormat, BeginResourceLifetime begin, bool isUAV)
        {
            this.begin = begin;
            this.isUAV = isUAV;
            this.backBufferFormat = backBufferFormat;
        }

        public void Execute(GraphExecutionContext context)
        {
            if (begin.Resource.Type is ASGraphResourceType) return; // These resources have their own dedicated create instruction.

            if (begin.Resource.Type is TextureResourceType texture)
            {
                context.GraphResourceMapping[begin.Resource] = context.Resources.DisposeOnFrameEnd(context.Resources.Permanent.Device.CreateCommittedResource3<Vortice.Direct3D12.ID3D12Resource>(
                    Vortice.Direct3D12.HeapProperties.DefaultHeapProperties,
                    Vortice.Direct3D12.HeapFlags.None,
                    Description(context.ScreenSize, texture),
                    GraphMapper.MapLayout(begin.Access),
                    null,
                    null,
                    null
                    ));
            }

            // ??
            throw new NotImplementedException();
        }

        public Vortice.Direct3D12.ResourceDescription1 Description(ScreenSize screenSize, TextureResourceType texture)
        {
            var specificDimensions = texture.Dimensions as SpecificResourceDimension;
            return new Vortice.Direct3D12.ResourceDescription1
            {
                SampleDescription = new Vortice.DXGI.SampleDescription { Count = 1, Quality = 0 },
                DepthOrArraySize = 1,
                Dimension = Vortice.Direct3D12.ResourceDimension.Texture2D,
                Format = texture.Format == TextureFormat.BackBufferFormat ? backBufferFormat : MapFormat(texture.Format),
                MipLevels = 1,
                Height = (uint)(specificDimensions?.Height ?? screenSize.Height),
                Width = (ulong)(specificDimensions?.Width ?? screenSize.Width),
                Layout = Vortice.Direct3D12.TextureLayout.Unknown,
                Flags = isUAV ? Vortice.Direct3D12.ResourceFlags.AllowUnorderedAccess : Vortice.Direct3D12.ResourceFlags.None,
            };
        }

        private Vortice.DXGI.Format MapFormat(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.BackBufferFormat: return backBufferFormat;
                case TextureFormat.R8G8B8A8_UNorm: return Vortice.DXGI.Format.R8G8B8A8_UNorm;
                case TextureFormat.R32G32_Uint: return Vortice.DXGI.Format.R32G32_UInt;
            }

            throw new InvalidOperationException($"Unrecognised TextureFormat {format}");
        }
    }
}
