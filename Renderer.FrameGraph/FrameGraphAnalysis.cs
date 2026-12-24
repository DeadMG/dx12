using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Renderer.FrameGraph
{
    public class FrameGraphAnalysis
    {
        public required IReadOnlyList<IGraphInstruction> Instructions { get; init; }

        /// <summary>
        /// Every resource the graph uses, each listed once, in the order it is first used. This
        /// includes the back buffer.
        /// </summary>
        public required IReadOnlyList<AnalyzedResource> Resources { get; init; }

        public required IGraphResource BackBuffer { get; init; }

        public AnalyzedResource GetResource(IGraphResource resource)
        {
            return Resources.FirstOrDefault(r => r.Resource == resource)
                ?? throw new ArgumentException($"Resource {resource.Key.Description} is not used by this graph.", nameof(resource));
        }
    }

    public class AnalyzedResource
    {
        public required IGraphResource Resource { get; init; }

        /// <summary>
        /// Every way that the graph's operations access the resource, so the backend can create it
        /// to support them all. Never includes unordered access for the graph output.
        /// </summary>
        public required IReadOnlySet<ResourceAccessType> AccessTypes { get; init; }
    }
}
