using Data.Space;
using Renderer.FrameGraph;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Linq;

namespace Renderer.Direct3D12
{
    public class GraphAllocationAnalyzer
    {
        private readonly Vortice.Direct3D12.ID3D12Device10 device;
        private readonly Vortice.DXGI.Format backBufferFormat;

        public GraphAllocationAnalyzer(Vortice.Direct3D12.ID3D12Device10 device, Vortice.DXGI.Format backBufferFormat)
        {
            this.device = device;
            this.backBufferFormat = backBufferFormat;
        }

        public GraphAllocationDetails AnalyzeAllocations(ScreenSize screenSize, FrameGraphAnalysis graphAnalysis)
        {
            var backbuffer = graphAnalysis.Instructions.OfType<Present>().Single().Target;

            var elements = graphAnalysis.Resources
                .Where(x => x.Resource != backbuffer && x.Resource.Type is not ASGraphResourceType)
                .Select(x => new
                {
                    Resource = x.Resource,
                    Description = Describe(screenSize, x.IsUnorderedAccess, x.Resource.Type)
                })
                .ToArray();

            var resources = elements.Select(x => x.Description).ToArray();

            var allocationInfo = new Vortice.Direct3D12.ResourceAllocationInfo1[resources.Length];
            var results = device.GetResourceAllocationInfo2(0, (uint)resources.Length, resources, allocationInfo);

            return new GraphAllocationDetails 
            { 
                MaxSize = results.SizeInBytes,
                Alignment = results.Alignment,
                Allocations = elements
                    .Zip(allocationInfo)
                    .Select(x => new GraphResourceAllocation
                    {
                        Resource = x.First.Resource,
                        Description = x.First.Description,
                        Size = x.Second.SizeInBytes,
                        Alignment = x.Second.Alignment,
                        Offset = x.Second.Offset
                    })
                    .ToArray()
            };
        }
    }

    public class GraphAllocationDetails
    {
        public required ulong MaxSize { get; init; }
        public required ulong Alignment { get; init; }
        public required GraphResourceAllocation[] Allocations { get; init; }
    }

    public class GraphResourceAllocation
    {
        public required IGraphResource Resource { get; init; }
        public required ulong Size { get; init; }
        public required ulong Alignment { get; init; }
        public required ulong Offset { get; init; }
        public required Vortice.Direct3D12.ResourceDescription1 Description { get; init; }
    }
}
