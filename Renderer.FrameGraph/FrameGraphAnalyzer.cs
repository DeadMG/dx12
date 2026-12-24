using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Renderer.FrameGraph
{
    public class FrameGraphAnalyzer
    {
        public FrameGraphAnalysis Analyze(FrameGraphDefinition graph)
        {
            var instructions = new List<IGraphInstruction>();
            var lifetimes = new Dictionary<IGraphResource, ResourceLifetime>();

            // Every distinct resource, in the order it is first used.
            var resources = new List<IGraphResource>();
            var accessTypes = new Dictionary<IGraphResource, HashSet<ResourceAccessType>>();

            foreach (var op in graph.Operations)
            {
                foreach (var access in op.ResourceAccesses)
                {
                    if (!accessTypes.ContainsKey(access.Resource))
                    {
                        resources.Add(access.Resource);
                        accessTypes[access.Resource] = new HashSet<ResourceAccessType>();
                    }

                    accessTypes[access.Resource].Add(access.Type);

                    // The executor treats the output as the swap chain back buffer, which it
                    // does not create with UAV access.
                    if (access.Type == ResourceAccessType.UnorderedAccessView && access.Resource == graph.Output)
                    {
                        throw new InvalidOperationException($"Graph output {graph.Output.Key.Description} may not be accessed as an unordered access view, by {op.GetType().Name} {op.Id}.");
                    }

                    if (lifetimes.ContainsKey(access.Resource))
                    {
                        lifetimes[access.Resource].End = op;
                    } 
                    else
                    {
                        if (access.Mode != ResourceAccessMode.Write) throw new InvalidOperationException($"Tried to read {access.Resource.Key.Description} before writing it!");
                        lifetimes[access.Resource] = new ResourceLifetime { Begin = op, End = op };
                    }
                }

                // Each resource may only appear ONCE in the list.
                foreach (var resource in op.ResourceAccesses.CountBy(x => x.Resource).Where(x => x.Value > 1))
                {
                    throw new InvalidOperationException($"Resource {resource.Key.Key.Description} appeared twice in the resource access list for {op.GetType().Name} {op.Id}.");
                }
            }

            // Reading before writing was rejected above, so any use means that it was written.
            if (!lifetimes.ContainsKey(graph.Output)) throw new InvalidOperationException($"Graph output {graph.Output.Key.Description} is never written.");

            var resourceStates = new Dictionary<IGraphResource, ResourceTracking>();

            // The back buffer already exists, so it has no begin or end, and its first use needs a barrier.
            resourceStates[graph.Output] = new ResourceTracking
            {
                CurrentResourceType = ResourceAccessType.None,
                LastWriteType = GraphSyncType.None,
            };

            foreach (var op in graph.Operations)
            {
                foreach (var access in op.ResourceAccesses)
                {
                    if (access.Resource is GraphResource created && lifetimes[created].Begin == op)
                    {
                        // No barrier needed; resource should be created in the required state.
                        instructions.Add(new BeginResourceLifetimeInstruction { Access = access.Type, Resource = created });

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
                        instructions.Add(new BarrierInstruction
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
                    instructions.Add(new BarrierInstruction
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

                instructions.Add(new ExecuteOperationInstruction { Operation = op });

                foreach (var access in op.ResourceAccesses)
                {
                    if (access.Resource is GraphResource created && lifetimes[created].End == op)
                    {
                        instructions.Add(new EndResourceLifetimeInstruction { Resource = created });
                    }
                }
            }

            // Barrier the backbuffer into Present state
            var backBufferState = resourceStates[graph.Output];
            if (backBufferState.CurrentResourceType != ResourceAccessType.Present || !backBufferState.ValidReadTypes.Contains(GraphSyncType.Present))
            {
                instructions.Add(new BarrierInstruction
                {
                    Resource = graph.Output,

                    FromResourceType = backBufferState.CurrentResourceType,
                    ToResourceType = ResourceAccessType.Present,

                    FromSyncType = backBufferState.SyncBefore,
                    ToSyncType = GraphSyncType.Present,
                });
            }

            instructions.Add(new PresentInstruction { Target = graph.Output });

            return new FrameGraphAnalysis
            {
                Instructions = instructions,
                Resources = resources.Select(r => new AnalyzedResource { Resource = r, AccessTypes = accessTypes[r] }).ToList(),
                BackBuffer = graph.Output,
            };
        }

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
