using System.Numerics;
using System.Runtime.InteropServices;

namespace Renderer.FrameGraph
{
    public interface IGraphResourceType
    {
    }

    public class ASGraphResourceType : IGraphResourceType
    {
        public required uint Size { get; init; }
        public uint Alignment => 256;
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
        public required Vortice.DXGI.Format Format { get; init; }
        public required uint Width { get; init; }
        public required uint Height { get; init; }
    }
}
