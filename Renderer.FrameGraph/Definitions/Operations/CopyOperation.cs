namespace Renderer.FrameGraph.Definitions.Operations
{
    public class CopyOperation : IGraphOperation
    {
        public required IGraphResource Source { get; init; }
        public required IGraphResource Destination { get; init; }

        public IEnumerable<ResourceAccess> ReadResources => [new ResourceAccess { Resource = Source, Type = ResourceAccessType.CopySource }];
        public IEnumerable<ResourceAccess> WriteResources => [new ResourceAccess { Resource = Destination, Type = ResourceAccessType.CopyDestination }];
    }
}
