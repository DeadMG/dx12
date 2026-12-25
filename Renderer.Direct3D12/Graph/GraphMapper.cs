using Renderer.FrameGraph.Definitions;
using System;
using System.Collections.Generic;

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
                case ResourceAccessType.UnorderedAccessView: return Vortice.Direct3D12.BarrierLayout.UnorderedAccess;
                case ResourceAccessType.Common: return Vortice.Direct3D12.BarrierLayout.Common;
                case ResourceAccessType.None: return Vortice.Direct3D12.BarrierLayout.Undefined;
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
                case ResourceAccessType.UnorderedAccessView: return Vortice.Direct3D12.BarrierAccess.UnorderedAccess;
                case ResourceAccessType.Common: return Vortice.Direct3D12.BarrierAccess.Common;
                case ResourceAccessType.None: return Vortice.Direct3D12.BarrierAccess.NoAccess;
                default: throw new InvalidOperationException();
            }
        }

        public static Vortice.Direct3D12.ResourceFlags MapResourceFlags(IEnumerable<ResourceAccessType> types)
        {
            var flags = Vortice.Direct3D12.ResourceFlags.None;

            foreach (var type in types)
            {
                flags |= MapResourceFlags(type);
            }

            return flags;
        }

        private static Vortice.Direct3D12.ResourceFlags MapResourceFlags(ResourceAccessType type)
        {
            switch (type)
            {
                case ResourceAccessType.RenderTarget: return Vortice.Direct3D12.ResourceFlags.AllowRenderTarget;
                case ResourceAccessType.UnorderedAccessView: return Vortice.Direct3D12.ResourceFlags.AllowUnorderedAccess;
                case ResourceAccessType.Common: return Vortice.Direct3D12.ResourceFlags.AllowUnorderedAccess; // DLSS writes its output as a UAV
                case ResourceAccessType.CopySource:
                case ResourceAccessType.CopyDestination:
                case ResourceAccessType.Present:
                case ResourceAccessType.None: return Vortice.Direct3D12.ResourceFlags.None;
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
                case GraphSyncType.RenderTarget: return Vortice.Direct3D12.BarrierSync.Draw;
                case GraphSyncType.None: return Vortice.Direct3D12.BarrierSync.None;
                case GraphSyncType.Compute: return Vortice.Direct3D12.BarrierSync.ComputeShading;
                case GraphSyncType.All: return Vortice.Direct3D12.BarrierSync.All;
                default: throw new InvalidOperationException();
            }
        }
    }
}
