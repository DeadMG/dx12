using Data.Space;
using System.Runtime.InteropServices;
using Util;

namespace Renderer.Direct3D12
{
    internal class ScreenSizeRaytraceResources : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();

        public ScreenSizeRaytraceResources(Vortice.Direct3D12.ID3D12Device10 device, ScreenSize screenSize, Vortice.DXGI.Format renderTargetFormat)
        {
            ResourcePool = disposeTracker.Track(new ResourcePool(device));

            var numElements = (uint)(screenSize.Width * screenSize.Height);

            // Primary-hit albedo, written by the hit/miss shaders.
            // Nothing reads it yet: it is kept as the albedo guide for DLSS Ray Reconstruction.
            FrameDataKey = new GBufferKey
            {
                HeapType = Vortice.Direct3D12.HeapType.Default,
                InitialLayout = Vortice.Direct3D12.BarrierLayout.Undefined,
                Description = new Vortice.Direct3D12.ResourceDescription1
                {
                    SampleDescription = new Vortice.DXGI.SampleDescription { Count = 1, Quality = 0 },
                    DepthOrArraySize = 1,
                    Dimension = Vortice.Direct3D12.ResourceDimension.Buffer,
                    Format = Vortice.DXGI.Format.Unknown,
                    MipLevels = 1,
                    Height = 1,
                    Width = numElements * (ulong)Marshal.SizeOf<Shaders.Data.RaytracingOutputData>(),
                    Layout = Vortice.Direct3D12.TextureLayout.RowMajor,
                    Flags = Vortice.Direct3D12.ResourceFlags.AllowUnorderedAccess
                },
                UAV = new Vortice.Direct3D12.UnorderedAccessViewDescription
                {
                    ViewDimension = Vortice.Direct3D12.UnorderedAccessViewDimension.Buffer,
                    Buffer = new Vortice.Direct3D12.BufferUnorderedAccessView
                    {
                        StructureByteStride = (uint)Marshal.SizeOf<Shaders.Data.RaytracingOutputData>(),
                        FirstElement = 0,
                        NumElements = numElements
                    }
                }
            };

            // Final colour (emission + incoming light * albedo), written by the hit/miss shaders and copied to the render target.
            FrameTextureKey = new OutputTextureKey
            {
                HeapType = Vortice.Direct3D12.HeapType.Default,
                InitialLayout = Vortice.Direct3D12.BarrierLayout.UnorderedAccess,
                Description = new Vortice.Direct3D12.ResourceDescription1
                {
                    SampleDescription = new Vortice.DXGI.SampleDescription { Count = 1, Quality = 0 },
                    DepthOrArraySize = 1,
                    Dimension = Vortice.Direct3D12.ResourceDimension.Texture2D,
                    Format = renderTargetFormat,
                    MipLevels = 1,
                    Height = screenSize.Height,
                    Width = screenSize.Width,
                    Layout = Vortice.Direct3D12.TextureLayout.Unknown,
                    Flags = Vortice.Direct3D12.ResourceFlags.AllowUnorderedAccess
                },
                UAV = new Vortice.Direct3D12.UnorderedAccessViewDescription
                {
                    ViewDimension = Vortice.Direct3D12.UnorderedAccessViewDimension.Texture2D
                }
            };

            // Primary-hit depth and packed normal, written by the hit/miss shaders.
            // Nothing reads it yet: it is kept as the depth/normal guide for DLSS Ray Reconstruction.
            DepthNormalTextureKey = new DepthNormalDataTextureKey
            {
                HeapType = Vortice.Direct3D12.HeapType.Default,
                InitialLayout = Vortice.Direct3D12.BarrierLayout.UnorderedAccess,
                Description = new Vortice.Direct3D12.ResourceDescription1
                {
                    SampleDescription = new Vortice.DXGI.SampleDescription { Count = 1, Quality = 0 },
                    DepthOrArraySize = 1,
                    Dimension = Vortice.Direct3D12.ResourceDimension.Texture2D,
                    Format = Vortice.DXGI.Format.R32G32_UInt,
                    MipLevels = 1,
                    Height = screenSize.Height,
                    Width = screenSize.Width,
                    Layout = Vortice.Direct3D12.TextureLayout.Unknown,
                    Flags = Vortice.Direct3D12.ResourceFlags.AllowUnorderedAccess
                },
                UAV = new Vortice.Direct3D12.UnorderedAccessViewDescription
                {
                    ViewDimension = Vortice.Direct3D12.UnorderedAccessViewDimension.Texture2D
                }
            };
        }

        public ResourcePool ResourcePool { get; }
        public GBufferKey FrameDataKey { get; }
        public OutputTextureKey FrameTextureKey { get; }
        public DepthNormalDataTextureKey DepthNormalTextureKey { get; }

        public void Dispose() => disposeTracker.Dispose();

        public class GBufferKey : ResourcePool.UAVResourceKey { }
        public class OutputTextureKey : ResourcePool.UAVResourceKey { }
        public class DepthNormalDataTextureKey : ResourcePool.UAVResourceKey { }
    }
}
