using Renderer.FrameGraph.Definitions;
using System;

namespace Renderer.Direct3D12.Graph
{
    internal class GraphMapper
    {
        public static Vortice.Direct3D12.BarrierLayout MapLayout(ResourceAccessType type)
        {
            switch (type)
            {
                case ResourceAccessType.CopySource: return Vortice.Direct3D12.BarrierLayout.CopySource;
                case ResourceAccessType.CopyDestination: return Vortice.Direct3D12.BarrierLayout.CopyDestination;
                case ResourceAccessType.Present: return Vortice.Direct3D12.BarrierLayout.Present;
                case ResourceAccessType.RenderTarget: return Vortice.Direct3D12.BarrierLayout.RenderTarget;
                case ResourceAccessType.RaytracingAccelerationStructure: return Vortice.Direct3D12.BarrierLayout.Present;
                case ResourceAccessType.UnorderedAccessView: return Vortice.Direct3D12.BarrierLayout.UnorderedAccess;
                default: throw new InvalidOperationException();
            }
        }

        public static Vortice.Direct3D12.BarrierAccess MapAccess(ResourceAccessType type)
        {
            switch (type)
            {
                case ResourceAccessType.CopySource: return Vortice.Direct3D12.BarrierAccess.CopySource;
                case ResourceAccessType.CopyDestination: return Vortice.Direct3D12.BarrierAccess.CopyDestination;
                case ResourceAccessType.Present: return Vortice.Direct3D12.BarrierAccess.NoAccess;
                case ResourceAccessType.RenderTarget: return Vortice.Direct3D12.BarrierAccess.RenderTarget;
                case ResourceAccessType.RaytracingAccelerationStructure: return Vortice.Direct3D12.BarrierAccess.RaytracingAccelerationStructureRead;
                case ResourceAccessType.UnorderedAccessView: return Vortice.Direct3D12.BarrierAccess.UnorderedAccess;
                default: throw new InvalidOperationException();
            }
        }

        public static Vortice.Direct3D12.BarrierSync MapSyncType(GraphSyncType syncType)
        {
            switch (syncType)
            {
                case GraphSyncType.Copy: return Vortice.Direct3D12.BarrierSync.Copy;
                case GraphSyncType.Present: return Vortice.Direct3D12.BarrierSync.None;
                case GraphSyncType.Raytrace: return Vortice.Direct3D12.BarrierSync.Raytracing;
                case GraphSyncType.RenderTarget: return Vortice.Direct3D12.BarrierSync.RenderTarget;
                case GraphSyncType.BuildAS: return Vortice.Direct3D12.BarrierSync.BuildRaytracingAccelerationStructure;
                default: throw new InvalidOperationException();
            }
        }
    }
}
