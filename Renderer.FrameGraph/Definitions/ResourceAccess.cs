namespace Renderer.FrameGraph.Definitions
{
    public class ResourceAccess
    {
        public required ResourceAccessType Type { get; init; }
        public required IGraphResource Resource { get; init; }
        public required ResourceAccessMode Mode { get; init; }
    }

    public enum ResourceAccessType
    {
        RaytracingAccelerationStructure,
        CopySource,
        CopyDestination,
        RenderTarget,
        UnorderedAccessView,
        Present,
    }

    public enum ResourceAccessMode
    {
        Read,
        Write,
        ReadWrite
    }
}
