namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphResourceType
    {
    }

    public class ASGraphResourceType : IGraphResourceType
    {
    }

    public class UAVGraphResourceType : IGraphResourceType
    {
        public required TextureFormat Format { get; init; }
        public required IResourceDimension Dimensions { get; init; }
    }

    public class RenderTargetResourceType : IGraphResourceType
    {
        public required TextureFormat Format { get; init; }
        public required IResourceDimension Dimensions { get; init; }
    }

    public enum TextureFormat
    {
        B8G8R8A8_UNorm,
        R32G32_Uint,

        BackBufferFormat, // NOT a specific format, whatever the backend decides is best.
    }
}
