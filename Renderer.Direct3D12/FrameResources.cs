using System;
using Util;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class FrameResources : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly DescriptorHeapAccumulator heapAccumulator;
        private readonly ID3D12CommandAllocator directCommandAllocator;
        private readonly FrameUploadBufferPool uploadBufferPool;
        private readonly FrameTLASPool frameTlasPool;
        private readonly FrameUnorderedAccessPool frameUnorderedAccessPool;
        private readonly ID3D12GraphicsCommandList commandList;
        private readonly ID3D12Device device;
        private readonly ReadonlyPool readonlyPool;

        private DisposeTracker perFrameTracker = new DisposeTracker();

        public FrameResources(ID3D12Device device, ID3D12GraphicsCommandList commandList, ReadonlyPool readonlyPool)
        {
            this.commandList = commandList;
            this.device = device;
            this.readonlyPool = readonlyPool;

            frameUnorderedAccessPool = disposeTracker.Track(new FrameUnorderedAccessPool(device));
            frameTlasPool = disposeTracker.Track(new FrameTLASPool(device));
            heapAccumulator = disposeTracker.Track(new DescriptorHeapAccumulator(device));
            directCommandAllocator = disposeTracker.Track(device.CreateCommandAllocator(CommandListType.Direct)).Name("Frame direct allocator");
            uploadBufferPool = disposeTracker.Track(new FrameUploadBufferPool(device));
        }

        public FrameResources Reset()
        {
            HeapAccumulator.Reset();
            directCommandAllocator.Reset();
            uploadBufferPool.Reset();
            frameTlasPool.Reset();
            frameUnorderedAccessPool.Reset();
            commandList.Reset(directCommandAllocator);
            perFrameTracker.Dispose();
            perFrameTracker = new DisposeTracker();
            return this;
        }

        public ID3D12Device Device => device;
        public ID3D12GraphicsCommandList CommandList => commandList;
        public DescriptorHeapAccumulator HeapAccumulator => heapAccumulator;
        public FrameTLASPool FrameTLASPool => frameTlasPool;

        public T DisposeOnFrameEnd<T>(T item)
            where T : IDisposable
        {
            return perFrameTracker.Track(item);
        }

        public BufferView TransferToUpload<T>(T[] items, uint? alignment = null)
            where T : unmanaged
        {
            return TransferToUpload(new ReadOnlySpan<T>(items), alignment);
        }

        public BufferView TransferToUpload<T>(ReadOnlySpan<T> items, uint? alignment = null)
            where T : unmanaged
        {
            var uploadBuffer = uploadBufferPool.AllocateFor(items, alignment);
            uploadBuffer.Resource.SetData(items, (int)uploadBuffer.StartOffset);
            return uploadBuffer;
        }

        public BufferView TransferToUnorderedAccess<T>(T[] items, uint? alignment = null)
            where T : unmanaged
        {
            return TransferToUnorderedAccess(new ReadOnlySpan<T>(items), alignment);
        }

        public BufferView TransferToUnorderedAccess<T>(ReadOnlySpan<T> items, uint? alignment = null)
            where T : unmanaged
        {
            var buffer = TransferToUpload<T>(items, alignment);
            var uaBuffer = frameUnorderedAccessPool.AllocateFor(items, alignment);
            commandList.CopyBufferRegion(uaBuffer.Resource, uaBuffer.StartOffset, buffer.Resource, buffer.StartOffset, buffer.Size);
            return uaBuffer;
        }

        public BufferView BuildAS(RTASPool asPool, BuildRaytracingAccelerationStructureInputs asDesc)
        {
            var prebuild = device.GetRaytracingAccelerationStructurePrebuildInfo(asDesc);
            var scratch = frameUnorderedAccessPool.Allocate(256, (uint)prebuild.ScratchDataSizeInBytes, 1);
            var result = asPool.AllocateAS((uint)prebuild.ResultDataMaxSizeInBytes);

            commandList.BuildRaytracingAccelerationStructure(new BuildRaytracingAccelerationStructureDescription
            {
                DestinationAccelerationStructureData = result.GPUVirtualAddress,
                ScratchAccelerationStructureData = scratch.GPUVirtualAddress,
                Inputs = asDesc,
                SourceAccelerationStructureData = 0,
            });

            commandList.Barrier(new BarrierGroup([
                new BufferBarrier
                {
                    Resource = result.Resource,
                    Offset = 0,
                    Size = result.Resource.Description.Width,
                    SyncBefore = BarrierSync.BuildRaytracingAccelerationStructure,
                    SyncAfter = BarrierSync.Raytracing |
                        BarrierSync.BuildRaytracingAccelerationStructure,
                    AccessBefore = BarrierAccess.RaytracingAccelerationStructureWrite,
                    AccessAfter = BarrierAccess.RaytracingAccelerationStructureWrite |
                        BarrierAccess.RaytracingAccelerationStructureRead,
                }
            ]));

            return result;
        }

        public BufferView UploadReadonly<T>(T[] items)
            where T : unmanaged
        {
            return UploadReadonly(new ReadOnlySpan<T>(items));
        }

        public BufferView UploadReadonly<T>(ReadOnlySpan<T> items)
            where T : unmanaged
        {
            var uploadBuffer = uploadBufferPool.AllocateFor(items);
            uploadBuffer.Resource.SetData(items, (int)uploadBuffer.StartOffset);
            var defaultBuffer = readonlyPool.AllocateFor(items);
            commandList.CopyBufferRegion(defaultBuffer.Resource, defaultBuffer.StartOffset, uploadBuffer.Resource, uploadBuffer.StartOffset, uploadBuffer.Size);
            return defaultBuffer;
        }

        public void Dispose()
        {
            perFrameTracker.Dispose();
            disposeTracker.Dispose();
        }
    }

    internal class FrameUploadBufferPool : BufferPool
    {
        public FrameUploadBufferPool(ID3D12Device device) : base(device, 10 * 1024 * 1024, HeapType.Upload, ResourceFlags.None, "Frame upload buffer pool")
        {
        }
    }

    internal class FrameUnorderedAccessPool : BufferPool
    {
        public FrameUnorderedAccessPool(ID3D12Device device) : base(device, 10 * 1024 * 1024, HeapType.Default, ResourceFlags.AllowUnorderedAccess, "Frame unordered access pool")
        {
        }
    }

    internal class FrameTLASPool : RTASPool
    {
        public FrameTLASPool(ID3D12Device device) : base(device, 10 * 1024 * 1024, "Frame TLAS pool")
        {
        }
    }
}
