namespace Renderer.FrameGraph.Definitions
{
    public enum GraphSyncType
    {
        Copy,
        Raytrace,
        RenderTarget,
        Present,
        None,
        Compute,
        All, // For work that could run at any stage, such as a library's own.
    }
}
