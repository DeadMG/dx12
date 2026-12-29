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

    /// <summary>
    /// The size that the scene is rendered at. Smaller than the back buffer if the denoiser also upscales.
    /// </summary>
    public class RenderDimension : IResourceDimension
    {
    }
}
