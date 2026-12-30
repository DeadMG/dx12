using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class BufferPool : IDisposable
    {
        private readonly HashSet<HeapBuffer> heapBuffers = new HashSet<HeapBuffer>();
        private readonly object syncObject = new object();

        private readonly ID3D12Device device;
        private readonly HeapType heapType;
        private readonly ResourceFlags flags;
        private readonly uint bufferSize;
        private readonly string name;

        public BufferPool(ID3D12Device device, uint bufferSize, HeapType heapType, ResourceFlags flags, string name)
        {
            this.device = device;
            this.bufferSize = bufferSize;
            this.heapType = heapType;
            this.flags = flags;
            this.name = name;
        }

        public BufferView AllocateFor<T>(ReadOnlySpan<T> items, uint? alignment = null)
        {
            return Allocate(alignment ?? (uint)Marshal.SizeOf<T>(), (uint)items.Length, (uint)Marshal.SizeOf<T>());
        }

        public BufferView Allocate<T>(uint elements, uint? alignment = null)
        {
            return Allocate(alignment ?? (uint)Marshal.SizeOf<T>(), elements, (uint)Marshal.SizeOf<T>());
        }

        public BufferView Allocate(uint alignment, uint elements, uint structureStride)
        {
            var totalSize = elements * structureStride;

            // Views address the buffer in whole elements, so the offset must be a multiple of the stride too.
            var offsetAlignment = NumericExtensions.LeastCommonMultiple(alignment, structureStride);

            lock (syncObject)
            {
                foreach (var buffer in heapBuffers)
                {
                    var startOffset = buffer.CurrentUsage.Align(offsetAlignment);
                    var endOffset = totalSize + startOffset;

                    if (endOffset < buffer.Resource.Description.Width)
                    {
                        buffer.CurrentUsage = endOffset;
                        return new BufferView(buffer.Resource, startOffset / structureStride, elements, structureStride);
                    }
                }

                var desc = ResourceDescription1.Buffer(new ResourceAllocationInfo(Math.Max(totalSize, bufferSize), 65536), flags);
                var resource = device.CreateCommittedResource3<ID3D12Resource>(
                    new HeapProperties(heapType),
                    HeapFlags.None,
                    desc,
                    BarrierLayout.Undefined,
                    null,
                    null,
                    null).Name($"Pool {name} buffer {heapBuffers.Count}");
                heapBuffers.Add(new HeapBuffer { Resource = resource, CurrentUsage = totalSize });
                return new BufferView(resource, 0, elements, structureStride);
            }
        }

        public void Reset()
        {
            lock (syncObject)
            {
                foreach (var buffer in heapBuffers)
                {
                    buffer.CurrentUsage = 0;
                }
            }
        }

        public void Shrink()
        {
            lock (syncObject)
            {
                foreach (var buffer in heapBuffers)
                {
                    if (buffer.CurrentUsage == 0)
                    {
                        buffer.Resource.Dispose();
                    }
                    heapBuffers.Remove(buffer);
                }
            }
        }

        public void Dispose()
        {
            foreach (var buffer in heapBuffers)
            {
                buffer.Resource.Dispose();
            }
        }

        private class HeapBuffer
        {
            public required ID3D12Resource Resource { get; init; }
            public uint CurrentUsage = 0;
        }
    }

    class ReadonlyPool : BufferPool
    {
        public ReadonlyPool(ID3D12Device device)
            : base(device, 10 * 1024 * 1024, HeapType.Default, ResourceFlags.None, "Permanent readonly")
        {
        }
    }

    class BLASPool : RTASPool
    {
        public BLASPool(ID3D12Device device)
            : base(device, 10 * 1024 * 1024, "Permanent BLAS")
        {
        }
    }
}
