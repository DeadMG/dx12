using Data.Space;
using Renderer.FrameGraph.Definitions;
using System;

namespace Renderer.Direct3D12.Graph
{
    public class BeginResourceInstruction : ID3D12GraphInstruction
    {
        private readonly TextureResourceType texture;
        private readonly bool isUAV;
        private readonly ScreenSize screenSize;
        private readonly Vortice.DXGI.Format backBufferFormat;

        public BeginResourceInstruction(ScreenSize screenSize, Vortice.DXGI.Format backBufferFormat, TextureResourceType texture, bool isUAV)
        {
            this.texture = texture;
            this.isUAV = isUAV;
            this.screenSize = screenSize;
            this.backBufferFormat = backBufferFormat;
        }

        public void Execute()
        {
            throw new NotImplementedException();
        }

        public Vortice.Direct3D12.ResourceDescription1[] GetResources()
        {
            var specificDimensions = texture.Dimensions as SpecificResourceDimension;
            return [
                new Vortice.Direct3D12.ResourceDescription1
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
                }
            ];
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
