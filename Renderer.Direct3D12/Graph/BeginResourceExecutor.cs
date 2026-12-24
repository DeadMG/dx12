using Data.Space;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Collections.Generic;

namespace Renderer.Direct3D12.Graph
{
    internal class BeginResourceExecutor : IGraphInstructionExecutor
    {
        private readonly BeginResourceLifetimeInstruction begin;
        private readonly IReadOnlySet<ResourceAccessType> accessTypes;
        private readonly Vortice.DXGI.Format backBufferFormat;

        public BeginResourceExecutor(Vortice.DXGI.Format backBufferFormat, BeginResourceLifetimeInstruction begin, IReadOnlySet<ResourceAccessType> accessTypes)
        {
            this.begin = begin;
            this.accessTypes = accessTypes;
            this.backBufferFormat = backBufferFormat;
        }

        public void Execute(GraphExecutionContext context)
        {
            if (begin.Resource.Type is TextureResourceType texture)
            {
                context.GraphResourceMapping[begin.Resource] = context.Resources.DisposeOnFrameEnd(context.Resources.Device.CreateCommittedResource3<Vortice.Direct3D12.ID3D12Resource>(
                    Vortice.Direct3D12.HeapProperties.DefaultHeapProperties,
                    Vortice.Direct3D12.HeapFlags.None,
                    Description(context.ScreenSize, texture),
                    GraphMapper.MapLayout(begin.Access),
                    null,
                    null,
                    null
                    ).Name(begin.Resource.Key.Description));
                return;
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
                Flags = GraphMapper.MapResourceFlags(accessTypes),
            };
        }

        private Vortice.DXGI.Format MapFormat(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.BackBufferFormat: return backBufferFormat;
                case TextureFormat.R8G8B8A8_UNorm: return Vortice.DXGI.Format.R8G8B8A8_UNorm;
                case TextureFormat.R32_F: return Vortice.DXGI.Format.R32_Float;
                case TextureFormat.R16G16_F: return Vortice.DXGI.Format.R16G16_Float;
                case TextureFormat.R16G16B16A16_F: return Vortice.DXGI.Format.R16G16B16A16_Float;
            }

            throw new InvalidOperationException($"Unrecognised TextureFormat {format}");
        }
    }
}
