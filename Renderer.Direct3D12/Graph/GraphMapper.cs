using Renderer.FrameGraph.Definitions;
using System;
using System.Collections.Generic;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.Graph
{
    internal class GraphMapper
    {
        public static BarrierLayout MapLayout(ResourceAccessType type)
        {
            switch (type)
            {
                case ResourceAccessType.CopySource: return BarrierLayout.CopySource;
                case ResourceAccessType.CopyDestination: return BarrierLayout.CopyDestination;
                case ResourceAccessType.Present: return BarrierLayout.Present;
                case ResourceAccessType.RenderTarget: return BarrierLayout.RenderTarget;
                case ResourceAccessType.UnorderedAccessView: return BarrierLayout.UnorderedAccess;
                case ResourceAccessType.Common: return BarrierLayout.Common;
                case ResourceAccessType.None: return BarrierLayout.Undefined;
                default: throw new InvalidOperationException();
            }
        }

        public static BarrierAccess MapAccess(ResourceAccessType type)
        {
            switch (type)
            {
                case ResourceAccessType.CopySource: return BarrierAccess.CopySource;
                case ResourceAccessType.CopyDestination: return BarrierAccess.CopyDestination;
                case ResourceAccessType.Present: return BarrierAccess.NoAccess;
                case ResourceAccessType.RenderTarget: return BarrierAccess.RenderTarget;
                case ResourceAccessType.UnorderedAccessView: return BarrierAccess.UnorderedAccess;
                case ResourceAccessType.Common: return BarrierAccess.Common;
                case ResourceAccessType.None: return BarrierAccess.NoAccess;
                default: throw new InvalidOperationException();
            }
        }

        public static ResourceFlags MapResourceFlags(IEnumerable<ResourceAccessType> types)
        {
            var flags = ResourceFlags.None;

            foreach (var type in types)
            {
                flags |= MapResourceFlags(type);
            }

            return flags;
        }

        private static ResourceFlags MapResourceFlags(ResourceAccessType type)
        {
            switch (type)
            {
                case ResourceAccessType.RenderTarget: return ResourceFlags.AllowRenderTarget;
                case ResourceAccessType.UnorderedAccessView: return ResourceFlags.AllowUnorderedAccess;
                case ResourceAccessType.Common: return ResourceFlags.AllowUnorderedAccess; // DLSS writes its output as a UAV
                case ResourceAccessType.CopySource:
                case ResourceAccessType.CopyDestination:
                case ResourceAccessType.Present:
                case ResourceAccessType.None: return ResourceFlags.None;
                default: throw new InvalidOperationException();
            }
        }

        public static BarrierSync MapSyncType(GraphSyncType syncType)
        {
            switch (syncType)
            {
                case GraphSyncType.Copy: return BarrierSync.Copy;
                case GraphSyncType.Present: return BarrierSync.None;
                case GraphSyncType.Raytrace: return BarrierSync.Raytracing;
                case GraphSyncType.RenderTarget: return BarrierSync.Draw;
                case GraphSyncType.None: return BarrierSync.None;
                case GraphSyncType.Compute: return BarrierSync.ComputeShading;
                case GraphSyncType.All: return BarrierSync.All;
                default: throw new InvalidOperationException();
            }
        }
    }
}
