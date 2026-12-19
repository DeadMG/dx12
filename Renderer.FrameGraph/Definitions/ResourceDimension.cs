namespace Renderer.FrameGraph.Definitions
{
    public interface IResourceDimension
    {
    }

    public class SpecificResourceDimension : IResourceDimension
    {
        public required int Width { get; init; }
        public required int Height { get; init; }
    }

    public class BackBufferDimension : IResourceDimension
    {
    }
}
