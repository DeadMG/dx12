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
        CopySource,
        CopyDestination,
        RenderTarget,
        UnorderedAccessView,
        Present,
        Common, // For libraries that do their own barriers, which have to start and end in the common layout.
        None,
    }

    public enum ResourceAccessMode
    {
        Read,
        Write,
        ReadWrite
    }
}
