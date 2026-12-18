using System.Numerics;
using System.Runtime.InteropServices;

namespace Renderer.Direct3D12.FrameGraph
{
    internal interface IGraphResourceType
    {
    }

    internal class ASGraphResourceType : IGraphResourceType
    {
        public required uint Size { get; init; }
        public uint Alignment => 256;
    }

    internal class BufferGraphResourceType : IGraphResourceType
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

    internal class UAVGraphResourceType : IGraphResourceType
    {
        public required Vortice.DXGI.Format Format { get; init; }
        public required uint Width { get; init; }
        public required uint Height { get; init; }
    }
}
