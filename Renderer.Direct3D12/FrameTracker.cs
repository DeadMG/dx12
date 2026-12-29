using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Util;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class FrameTracker : IDisposable
    {
        private readonly DisposeTracker tracker = new DisposeTracker();
        private readonly Queue<FrameResourcesEntry> frames = new Queue<FrameResourcesEntry>();
        private readonly object queueLock = new object();
        private ulong fenceValue = 0;

        private readonly ID3D12Fence fence;
        private readonly ID3D12CommandQueue directQueue;
        private readonly ID3D12Device device;
        private readonly ID3D12GraphicsCommandList commandList;
        private readonly ReadonlyPool readonlyPool;

        public FrameTracker(int framesInFlight, ID3D12CommandQueue directQueue, ID3D12Fence fence, ID3D12Device device, ID3D12GraphicsCommandList commandList, ReadonlyPool readonlyPool)
        {
            this.fence = fence;
            this.directQueue = directQueue;
            this.device = device;
            this.commandList = commandList;
            this.readonlyPool = readonlyPool;

            for (int i = 0; i < framesInFlight; i++)
            {
                frames.Enqueue(new FrameResourcesEntry(0, tracker.Track(new FrameResources(device, commandList, readonlyPool))));
            }
        }

        public async Task<FrameLease> Get()
        {
            return new FrameLease { Resources = await GetResources(), Tracker = this };
        }

        private async Task<FrameResources> GetResources()
        {
            var entry = frames.Dequeue();
            if (fence.CompletedValue >= entry.FenceId) return entry.Resources.Reset();

            await new FenceWait(fence, entry.FenceId).AsTask();

            return entry.Resources.Reset();
        }

        public void Return(FrameResources resources)
        {
            var waitValue = Interlocked.Increment(ref fenceValue);
            directQueue.Signal(fence, waitValue);

            lock (queueLock)
            {
                frames.Enqueue(new FrameResourcesEntry(waitValue, resources));
            }
        }

        /// <summary>Waits until the GPU has finished every frame so far.</summary>
        public Task WaitForIdle() => new FenceWait(fence, fenceValue).AsTask();

        public void Dispose() => tracker.Dispose();

        private record class FrameResourcesEntry(ulong FenceId, FrameResources Resources)
        {
        }
    }

    internal class FrameLease : IDisposable
    {
        public required FrameResources Resources { get; init; }
        public required FrameTracker Tracker { get; init; }

        public void Dispose() => Tracker.Return(Resources);
    }
}
