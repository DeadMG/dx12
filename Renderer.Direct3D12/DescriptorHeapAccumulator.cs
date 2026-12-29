using System;
using System.Collections.Generic;
using Util;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class DescriptorHeapAccumulator : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly ID3D12Device device;

        private readonly BufferHeap cbvUavSrvHeap;
        private readonly RenderTargetHeap renderTargetHeap;

        public DescriptorHeapAccumulator(ID3D12Device device)
        {
            this.device = device;

            cbvUavSrvHeap = disposeTracker.Track(new BufferHeap(device, new DescriptorHeapDescription
            {
                DescriptorCount = 100000,
                Flags = DescriptorHeapFlags.ShaderVisible,
                NodeMask = 0,
                Type = DescriptorHeapType.ConstantBufferViewShaderResourceViewUnorderedAccessView
            }));

            renderTargetHeap = disposeTracker.Track(new RenderTargetHeap(device, new DescriptorHeapDescription
            {
                DescriptorCount = 10000,
                Flags = DescriptorHeapFlags.None,
                NodeMask = 0,
                Type = DescriptorHeapType.RenderTargetView
            }));
        }

        public uint AddStructuredBuffer(BufferView buffer) =>
            cbvUavSrvHeap.AddStructuredBuffer(buffer).Index;

        public uint Add2DUAV(ID3D12Resource buffer) =>
            cbvUavSrvHeap.AddUAV(buffer, new UnorderedAccessViewDescription { ViewDimension = UnorderedAccessViewDimension.Texture2D }).Index;

        public TLASReservation ReserveRaytracingStructure() =>
            cbvUavSrvHeap.ReserveRaytracingStructure();

        public CpuDescriptorHandle AddRenderTargetView(ID3D12Resource renderTarget, RenderTargetViewDescription? desc = null) =>
            renderTargetHeap.AddRenderTargetView(renderTarget, desc).Handle;

        public void Reset()
        {
            cbvUavSrvHeap.Reset();
            renderTargetHeap.Reset();
        }

        public ID3D12DescriptorHeap[] GetHeaps()
        {
            return [cbvUavSrvHeap.Heap];
        }

        public void Dispose()
        {
            disposeTracker.Dispose();
        }

        private class DescriptorHeapHolder : IDisposable
        {
            private readonly DisposeTracker disposeTracker = new DisposeTracker();
            private readonly ID3D12DescriptorHeap heap;
            private readonly uint increment;
            protected readonly ID3D12Device device;

            private uint start;

            public DescriptorHeapHolder(string name, ID3D12Device device, DescriptorHeapDescription desc)
            {
                this.device = device;

                heap = disposeTracker.Track(device.CreateDescriptorHeap(desc)).Name(name);
                increment = device.GetDescriptorHandleIncrementSize(desc.Type);

                start = 0;
            }

            public void Reset()
            {
                start = 0;
            }

            public void Dispose()
            {
                disposeTracker.Dispose();
            }

            protected DescriptorHeapSlot GetSlot()
            {
                var slot = start++;
                return new DescriptorHeapSlot
                {
                    Index = slot,
                    Handle = heap.GetCPUDescriptorHandleForHeapStart().Offset((int)slot, increment),
                };
            }

            public ID3D12DescriptorHeap Heap => heap;
        }

        private class BufferHeap : DescriptorHeapHolder
        {
            public BufferHeap(ID3D12Device device, DescriptorHeapDescription desc) : base("Accumulator CBV/UAV/SRV heap", device, desc)
            {
            }

            public DescriptorHeapSlot AddStructuredBuffer(BufferView buffer)
            {
                var slot = GetSlot();

                if (buffer.NumElements == 0)
                {
                    device.CreateShaderResourceView(null,
                        new ShaderResourceViewDescription
                        {
                            Buffer = buffer.SRV,
                            ViewDimension = ShaderResourceViewDimension.Buffer,
                            Shader4ComponentMapping = ShaderComponentMapping.Default,
                        },
                        slot.Handle);
                }
                else
                {
                    device.CreateShaderResourceView(buffer.Resource,
                        new ShaderResourceViewDescription
                        {
                            Buffer = buffer.SRV,
                            ViewDimension = ShaderResourceViewDimension.Buffer,
                            Shader4ComponentMapping = ShaderComponentMapping.Default,
                        },
                        slot.Handle);
                }
                return slot;
            }

            public DescriptorHeapSlot AddUAV(ID3D12Resource buffer, UnorderedAccessViewDescription desc)
            {
                var slot = GetSlot();
                
                device.CreateUnorderedAccessView(buffer, null, desc, slot.Handle);

                return slot;
            }

            public TLASReservation ReserveRaytracingStructure()
            {
                return new TLASReservation(GetSlot(), device);
            }
        }

        private class RenderTargetHeap : DescriptorHeapHolder
        {
            public RenderTargetHeap(ID3D12Device device, DescriptorHeapDescription desc) : base("Accumulator Render target heap", device, desc)
            {
            }
            
            public DescriptorHeapSlot AddRenderTargetView(ID3D12Resource renderTarget, RenderTargetViewDescription? desc)
            {
                var slot = GetSlot();
                device.CreateRenderTargetView(renderTarget, desc, slot.Handle);
                return slot;
            }
        }

        public struct DescriptorHeapSlot
        {
            public uint Index;
            public CpuDescriptorHandle Handle;
        }

        public class TLASReservation
        {
            private readonly DescriptorHeapSlot slot;
            private readonly ID3D12Device device;

            public TLASReservation(DescriptorHeapSlot slot, ID3D12Device device)
            {
                this.slot = slot;
                this.device = device;
            }

            public uint Offset => slot.Index;

            public void Commit(BufferView TLAS)
            {
                device.CreateShaderResourceView(null,
                    new ShaderResourceViewDescription
                    {
                        ViewDimension = ShaderResourceViewDimension.RaytracingAccelerationStructure,
                        Shader4ComponentMapping = ShaderComponentMapping.Default,
                        RaytracingAccelerationStructure = new RaytracingAccelerationStructureShaderResourceView
                        {
                            Location = TLAS.GPUVirtualAddress,
                        }
                    },
                    slot.Handle);
            }
        }
    }
}
