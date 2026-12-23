using Renderer.FrameGraph.Definitions;

namespace Renderer.FrameGraph.Instructions
{
    // Note that From/To MAY be the same value.
    public class BarrierInstruction : IGraphInstruction
    {
        public required IGraphResource Resource { get; init; }

        public required ResourceAccessType FromResourceType { get; init; }
        public required GraphSyncType[] FromSyncType { get; init; }

        public required ResourceAccessType ToResourceType { get; init; }
        public required GraphSyncType ToSyncType { get; init; }
    }
}
