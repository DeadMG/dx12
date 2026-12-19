namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphOperation
    {
        IEnumerable<ResourceAccess> ReadResources { get; }
        IEnumerable<ResourceAccess> WriteResources { get; }
    }
}
