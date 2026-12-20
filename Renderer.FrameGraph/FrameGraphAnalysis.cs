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
        /// includes the output, which the executor can assume is the back buffer. A resource that
        /// is only accessed through its history is listed as the resource it is the history of.
        /// </summary>
        public required IReadOnlyList<AnalyzedResource> Resources { get; init; }

        public AnalyzedResource GetResource(IGraphResource resource)
        {
            var physical = resource is HistoryGraphResource history ? history.Of : resource;
            return Resources.FirstOrDefault(r => r.Resource == physical)
                ?? throw new ArgumentException($"Resource {resource.Key.Description} is not used by this graph.", nameof(resource));
        }

        public bool IsUnorderedAccess(IGraphResource resource) => GetResource(resource).IsUnorderedAccess;
    }

    public class AnalyzedResource
    {
        public required GraphResource Resource { get; init; }

        /// <summary>
        /// True if any operation accesses the resource (or its history) as an unordered access
        /// view, so the backend must create it with UAV access. Never true for the graph output.
        /// </summary>
        public required bool IsUnorderedAccess { get; init; }
    }
}
