using System.Collections.Generic;

namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphOperation
    {
        IEnumerable<ResourceAccess> ResourceAccesses { get; }
        GraphSyncType SyncType { get; }
        string Id { get; }
    }
}
