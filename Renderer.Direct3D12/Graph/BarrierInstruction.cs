using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Linq;

namespace Renderer.Direct3D12.Graph
{
    internal class BarrierInstruction : ID3D12GraphInstruction
    {
        private readonly Barrier barrier;

        public BarrierInstruction(Barrier barrier)
        {
            this.barrier = barrier;
        }

        public void Execute(GraphExecutionContext context)
        {
            var resource = context.GraphResourceMapping[barrier.Resource];

            if (barrier.Resource.Type is TextureResourceType)
            {
                context.Resources.Permanent.CommandList.Barrier(new Vortice.Direct3D12.BarrierGroup([
                    new Vortice.Direct3D12.TextureBarrier
                    {
                        Resource = context.GraphResourceMapping[barrier.Resource],
                    
                        SyncBefore = barrier.FromSyncType.Select(x => GraphMapper.MapSyncType(x)).Aggregate((x, y) => x | y),
                        SyncAfter = GraphMapper.MapSyncType(barrier.ToSyncType),
                    
                        AccessAfter = GraphMapper.MapAccess(barrier.ToResourceType),
                        AccessBefore = GraphMapper.MapAccess(barrier.FromResourceType),
                    
                        LayoutAfter = GraphMapper.MapLayout(barrier.ToResourceType),
                        LayoutBefore = GraphMapper.MapLayout(barrier.FromResourceType),
                    }
                ]));
                return;
            }

            if (barrier.Resource.Type is ASGraphResourceType)
            {
                context.Resources.Permanent.CommandList.Barrier(new Vortice.Direct3D12.BarrierGroup([
                    new Vortice.Direct3D12.BufferBarrier
                    {
                        Resource = context.GraphResourceMapping[barrier.Resource],

                        SyncBefore = barrier.FromSyncType.Select(x => GraphMapper.MapSyncType(x)).Aggregate((x, y) => x | y),
                        SyncAfter = GraphMapper.MapSyncType(barrier.ToSyncType),

                        AccessAfter = GraphMapper.MapAccess(barrier.ToResourceType),
                        AccessBefore = GraphMapper.MapAccess(barrier.FromResourceType),
                        
                        Offset = 0,
                        Size = resource.Description.Width
                    }
                ]));

                return;
            }

            throw new InvalidOperationException();
        }

    }
}
