using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Linq;

namespace Renderer.Direct3D12.Graph
{
    internal class BarrierExecutor : IGraphInstructionExecutor
    {
        private readonly BarrierInstruction barrier;

        public BarrierExecutor(BarrierInstruction barrier)
        {
            this.barrier = barrier;
        }

        public void Execute(GraphExecutionContext context)
        {
            if (barrier.Resource.Type is TextureResourceType)
            {
                context.Resources.CommandList.Barrier(new Vortice.Direct3D12.BarrierGroup([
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

            throw new InvalidOperationException();
        }
    }
}
