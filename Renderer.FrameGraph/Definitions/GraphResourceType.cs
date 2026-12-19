using System.Numerics;
using System.Runtime.InteropServices;

namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphResourceType
    {
    }

    public class ASGraphResourceType : IGraphResourceType
    {
    }

    public class BufferGraphResourceType : IGraphResourceType
    {
        public required uint Stride { get; init; }
        public required uint Alignment { get; init; }
        public required uint Elements { get; init; }

        public static BufferGraphResourceType Of<T>(uint elements)
        {
            return new BufferGraphResourceType 
            {
                Alignment = BitOperations.RoundUpToPowerOf2((uint)Marshal.SizeOf<T>()),
                Stride = (uint)Marshal.SizeOf<T>(),
                Elements = elements
            };
        }
    }

    public class UAVGraphResourceType : IGraphResourceType
    {
        public required TextureFormat Format { get; init; }
        public required uint Width { get; init; }
        public required uint Height { get; init; }
    }

    public class RenderTargetResourceType : IGraphResourceType
    {
        public required TextureFormat Format { get; init; }
        public required uint Width { get; init; }
        public required uint Height { get; init; }
    }

    public class BackBufferCompatibleResourceType : IGraphResourceType
    {
    }

    public enum TextureFormat
    {
        A8B8G8R8_Uint,
        A8B8G8R8_UNorm,
        R32G32_Uint,
    }
}
