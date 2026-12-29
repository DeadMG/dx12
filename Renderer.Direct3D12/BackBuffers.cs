using System;
using System.Collections.Generic;
using Util;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class BackBuffers : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();

        public readonly List<ID3D12Resource> backBuffers = new List<ID3D12Resource>();

        public BackBuffers(IDXGISwapChain swapChain)
        {
            for (int i = 0; i < swapChain.Description1.BufferCount; ++i)
            {
                var backBuffer = disposeTracker.Track(swapChain.GetBuffer<ID3D12Resource>(i).Name($"Back buffer {i}"));

                backBuffers.Add(backBuffer);
            }
        }

        public void Dispose()
        {
            disposeTracker.Dispose();
        }
    }
}
