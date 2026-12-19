namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphResourceType
    {
    }

    public class ASGraphResourceType : IGraphResourceType
    {
    }

    public class TextureResourceType : IGraphResourceType
    {
        public required TextureFormat Format { get; init; }
        public required IResourceDimension Dimensions { get; init; }
    }

    public enum TextureFormat
    {
        R8G8B8A8_UNorm,
        R32G32_Uint,

        BackBufferFormat, // NOT a specific format, whatever the backend decides is best.
    }
}
