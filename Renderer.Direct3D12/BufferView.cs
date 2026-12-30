using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal sealed record class BufferView(ID3D12Resource Resource, uint FirstElement, uint NumElements, uint ElementSize)
    {
        public BufferShaderResourceView SRV => new BufferShaderResourceView { FirstElement = FirstElement, NumElements = NumElements, StructureByteStride = ElementSize };
        public uint StartOffset => FirstElement * ElementSize;
        public uint Size = NumElements * ElementSize;
        public ulong GPUVirtualAddress => Resource.GPUVirtualAddress + StartOffset;
    }
}
