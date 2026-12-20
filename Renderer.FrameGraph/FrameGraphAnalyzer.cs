using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Renderer.FrameGraph
{
    public class FrameGraphAnalyzer
    {
        public FrameGraphAnalysis Analyze(Graph graph)
        {
            if (!(graph.Output.Type is TextureResourceType outputTextureType)) throw new InvalidOperationException("The frame graph must produce a Texture output");
            if (outputTextureType.Format != TextureFormat.BackBufferFormat) throw new InvalidOperationException("The frame graph must produce a texture of BackBuffer format");
            if (!(outputTextureType.Dimensions is BackBufferDimension)) throw new InvalidOperationException("The frame graph must produce a texture of BackBuffer size");

            var instructions = new List<IGraphInstruction>();
            var lifetimes = new Dictionary<IGraphResource, ResourceLifetime>();

            // Every distinct resource, in the order it is first used. A history resource is the
            // same physical resource as the one it is the history of, so both map to that one.
            var resources = new List<GraphResource>();
            var unorderedAccessResources = new HashSet<GraphResource>();

            foreach (var op in graph.Operations)
            {
                foreach (var access in op.ResourceAccesses)
                {
                    var physical = Physical(access.Resource);
                    if (!resources.Contains(physical)) resources.Add(physical);

                    if (access.Type == ResourceAccessType.UnorderedAccessView)
                    {
                        // The executor treats the output as the swap chain back buffer, which it
                        // does not create with UAV access.
                        if (physical == graph.Output) throw new InvalidOperationException($"Graph output {graph.Output.Key.Description} may not be accessed as an unordered access view, by {op.GetType().Name} {op.Id}.");
                        unorderedAccessResources.Add(physical);
                    }

                    if (lifetimes.ContainsKey(access.Resource))
                    {
                        lifetimes[access.Resource].End = op;
                    } 
                    else
                    {
                        if (access.Mode != ResourceAccessMode.Write && !(access.Resource is HistoryGraphResource)) throw new InvalidOperationException($"Tried to read {access.Resource.Key.Description} before writing it!");
                        lifetimes[access.Resource] = new ResourceLifetime { Begin = op, End = op };
                    }
                }

                // Each resource may only appear ONCE in the list.
                foreach (var resource in op.ResourceAccesses.CountBy(x => x.Resource).Where(x => x.Value > 1))
                {
                    throw new InvalidOperationException($"Resource {resource.Key.Key.Description} appeared twice in the resource access list for {op.GetType().Name} {op.Id}.");
                }
            }

            var resourceStates = new Dictionary<IGraphResource, ResourceTracking>();

            foreach (var op in graph.Operations)
            {
                foreach (var access in op.ResourceAccesses)
                {
                    if (lifetimes[access.Resource].Begin == op)
                    {
                        // No barrier needed; resource should be created in the required state.
                        if (access.Resource is GraphResource currentFrameResource)
                        {
                            instructions.Add(new BeginResourceLifetime { Access = access.Type, Resource = currentFrameResource });
                        }

                        resourceStates[access.Resource] = new ResourceTracking
                        {
                            CurrentResourceType = access.Type,
                            LastWriteType = op.SyncType
                        };

                        continue;
                    }

                    var resourceState = resourceStates[access.Resource];

                    if (resourceState.CurrentResourceType == access.Type)
                    {
                        if (resourceState.ValidReadTypes.Contains(op.SyncType) && access.Mode == ResourceAccessMode.Read) continue;

                        // Emit sync only barrier. A read only has to wait for the last write, but a write
                        // also has to wait for every read since then to finish.
                        instructions.Add(new Barrier
                        {
                            FromResourceType = resourceState.CurrentResourceType,
                            ToResourceType = resourceState.CurrentResourceType,

                            FromSyncType = access.Mode == ResourceAccessMode.Read ? [resourceState.LastWriteType] : resourceState.SyncBefore,
                            ToSyncType = op.SyncType,

                            Resource = access.Resource,
                        });

                        // Since we didn't change layout, we only "write" if the resource access was a write.
                        if (access.Mode != ResourceAccessMode.Read)
                        {
                            resourceState.ValidReadTypes.Clear();
                            resourceState.LastWriteType = op.SyncType;
                        }

                        if (access.Mode == ResourceAccessMode.Read) resourceState.ValidReadTypes.Add(op.SyncType);

                        continue;
                    }

                    // Since we are changing layout, this is essentially a write, even if we are reading
                    // since we are still mutating the resource in structure even if not in contents.
                    instructions.Add(new Barrier
                    {
                        FromResourceType = resourceState.CurrentResourceType,
                        ToResourceType = access.Type,

                        FromSyncType = resourceState.SyncBefore,
                        ToSyncType = op.SyncType,

                        Resource = access.Resource,
                    });

                    resourceState.CurrentResourceType = access.Type;
                    resourceState.ValidReadTypes.Clear();
                    resourceState.LastWriteType = op.SyncType;

                    if (access.Mode == ResourceAccessMode.Read) resourceState.ValidReadTypes.Add(op.SyncType);
                }

                instructions.Add(new ExecuteOperation { Operation = op });

                foreach (var access in op.ResourceAccesses)
                {
                    if (!(access.Resource is GraphResource currentFrameResource)) continue;

                    if (lifetimes[access.Resource].End == op && access.Resource != graph.Output)
                    {
                        instructions.Add(new EndResourceLifetime { Resource = currentFrameResource });
                    }
                }
            }

            // Barrier the backbuffer into Present state
            if (!resourceStates.ContainsKey(graph.Output)) throw new InvalidOperationException($"Graph output {graph.Output.Key.Description} is never written.");

            var backBufferState = resourceStates[graph.Output];
            if (backBufferState.CurrentResourceType != ResourceAccessType.Present || !backBufferState.ValidReadTypes.Contains(GraphSyncType.Present))
            {
                instructions.Add(new Barrier
                {
                    Resource = graph.Output,

                    FromResourceType = backBufferState.CurrentResourceType,
                    ToResourceType = ResourceAccessType.Present,

                    FromSyncType = backBufferState.SyncBefore,
                    ToSyncType = GraphSyncType.Present,
                });
            }

            instructions.Add(new Present { Target = graph.Output });
            instructions.Add(new EndResourceLifetime { Resource = graph.Output });

            return new FrameGraphAnalysis
            {
                Instructions = instructions,
                Resources = resources.Select(r => new AnalyzedResource { Resource = r, IsUnorderedAccess = unorderedAccessResources.Contains(r) }).ToList(),
            };
        }

        private static GraphResource Physical(IGraphResource resource) => resource switch
        {
            GraphResource current => current,
            HistoryGraphResource history => history.Of,
            _ => throw new InvalidOperationException($"Unknown resource kind {resource.GetType().Name} for {resource.Key.Description}."),
        };

        private class ResourceTracking
        {
            public required ResourceAccessType CurrentResourceType { get; set; }
            public required GraphSyncType LastWriteType { get; set; }
            public HashSet<GraphSyncType> ValidReadTypes { get; } = new HashSet<GraphSyncType>();

            public GraphSyncType[] SyncBefore => ValidReadTypes.Concat([LastWriteType]).Distinct().ToArray();
        }

        private class ResourceLifetime
        {
            public required IGraphOperation Begin { get; init; }
            public required IGraphOperation End { get; set; }
        }
    }
}
