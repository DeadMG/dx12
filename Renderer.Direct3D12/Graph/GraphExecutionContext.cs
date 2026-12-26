using Data.Space;
using Renderer.FrameGraph.Definitions;
using System;
using System.Collections.Generic;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.Graph
{
    internal class GraphExecutionContext
    {
        public required FrameResources Resources { get; init; }
        public required ScreenSize ScreenSize { get; init; }

        /// <summary>The size that the scene is raytraced at. The denoiser upscales it to <see cref="ScreenSize"/>.</summary>
        public required ScreenSize RenderSize { get; init; }

        public ScreenSize GetSize(IResourceDimension dimension) => dimension switch
        {
            SpecificResourceDimension specific => new ScreenSize((ushort)specific.Width, (ushort)specific.Height),
            BackBufferDimension => ScreenSize,
            RenderDimension => RenderSize,
            _ => throw new InvalidOperationException($"Unrecognised dimension {dimension}"),
        };

        /// <summary>Set by the raytrace operation.</summary>
        public RaytraceView? RaytraceView { get; set; }

        public Dictionary<IGraphResource, ID3D12Resource> GraphResourceMapping { get; } = new Dictionary<IGraphResource, ID3D12Resource>();
    }
}
