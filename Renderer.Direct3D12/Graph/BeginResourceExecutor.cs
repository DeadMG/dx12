using Data.Space;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Collections.Generic;
using Vortice.Direct3D12;
using Vortice.DXGI;

namespace Renderer.Direct3D12.Graph
{
    internal class BeginResourceExecutor : IGraphInstructionExecutor
    {
        private readonly BeginResourceLifetimeInstruction begin;
        private readonly IReadOnlySet<ResourceAccessType> accessTypes;
        private readonly Format backBufferFormat;

        public BeginResourceExecutor(Format backBufferFormat, BeginResourceLifetimeInstruction begin, IReadOnlySet<ResourceAccessType> accessTypes)
        {
            this.begin = begin;
            this.accessTypes = accessTypes;
            this.backBufferFormat = backBufferFormat;
        }

        public void Execute(GraphExecutionContext context)
        {
            if (begin.Resource.Type is TextureResourceType texture)
            {
                if (context.GraphResourceMapping.ContainsKey(begin.Resource))
                {
                    // We were re-used from a previous frame.
                    // Just barrier it into the right state.
                    context.Resources.CommandList.Barrier(new BarrierGroup([
                        new TextureBarrier
                        {
                            Resource = context.GraphResourceMapping[begin.Resource],

                            SyncBefore = BarrierSync.None,
                            AccessBefore = BarrierAccess.NoAccess,
                            LayoutBefore = BarrierLayout.Undefined,

                            SyncAfter = BarrierSync.All,
                            LayoutAfter = GraphMapper.MapLayout(begin.Access),
                            AccessAfter = GraphMapper.MapAccess(begin.Access)
                        }
                    ]));
                    return;
                }

                context.GraphResourceMapping[begin.Resource] = context.Resources.Device.CreateCommittedResource3<ID3D12Resource>(
                    HeapProperties.DefaultHeapProperties,
                    HeapFlags.None,
                    Description(context.GetSize(texture.Dimensions), texture),
                    GraphMapper.MapLayout(begin.Access),
                    null,
                    null,
                    null
                    ).Name(begin.Resource.Key.Description);

                return;
            }

            // ??
            throw new NotImplementedException();
        }

        public ResourceDescription1 Description(ScreenSize size, TextureResourceType texture)
        {
            return new ResourceDescription1
            {
                SampleDescription = new SampleDescription { Count = 1, Quality = 0 },
                DepthOrArraySize = 1,
                Dimension = ResourceDimension.Texture2D,
                Format = texture.Format == TextureFormat.BackBufferFormat ? backBufferFormat : MapFormat(texture.Format),
                MipLevels = 1,
                Height = size.Height,
                Width = size.Width,
                Layout = TextureLayout.Unknown,
                Flags = GraphMapper.MapResourceFlags(accessTypes),
            };
        }

        private Format MapFormat(TextureFormat format)
        {
            switch (format)
            {
                case TextureFormat.BackBufferFormat: return backBufferFormat;
                case TextureFormat.R8G8B8A8_UNorm: return Format.R8G8B8A8_UNorm;
                case TextureFormat.R32_F: return Format.R32_Float;
                case TextureFormat.R16G16_F: return Format.R16G16_Float;
                case TextureFormat.R16G16B16A16_F: return Format.R16G16B16A16_Float;
            }

            throw new InvalidOperationException($"Unrecognised TextureFormat {format}");
        }
    }
}
