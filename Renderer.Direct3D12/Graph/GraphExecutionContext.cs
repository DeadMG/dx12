using Data.Space;
using Renderer.FrameGraph.Definitions;
using System.Collections.Generic;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.Graph
{
    internal class GraphExecutionContext
    {
        public required FrameResources Resources { get; init; }
        public required ScreenSize ScreenSize { get; init; }

        /// <summary>Set by the raytrace operation.</summary>
        public RaytraceView? RaytraceView { get; set; }

        public Dictionary<IGraphResource, ID3D12Resource> GraphResourceMapping { get; } = new Dictionary<IGraphResource, ID3D12Resource>();
    }
}
