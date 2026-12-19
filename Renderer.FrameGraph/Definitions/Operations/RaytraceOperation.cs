namespace Renderer.FrameGraph.Definitions.Operations
{
    public class RaytraceOperation : IGraphOperation
    {
        public required IGraphResource TLAS { get; init; }

        public required IGraphResource OutputColour { get; init; }
        public required IGraphResource OutputDepthNormal { get; init; }
        public required IGraphResource OutputAlbedo { get; init; }
        public required IEnumerable<IGraphOperation> Dependencies { get; init; }

        public IEnumerable<IGraphResource> ReadResources => [TLAS];
        public IEnumerable<IGraphResource> WriteResources => [OutputColour, OutputDepthNormal, OutputAlbedo];
        public bool SideEffects => false;
    }
}
