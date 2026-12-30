using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class RTASPool : BufferPool
    {
        public RTASPool(ID3D12Device device, uint bufferSize, string name) : base(device, bufferSize, HeapType.Default, ResourceFlags.RaytracingAccelerationStructure, name)
        {
        }

        public BufferView AllocateAS(uint size)
        {
            return Allocate(256, size, 1);
        }
    }
}
