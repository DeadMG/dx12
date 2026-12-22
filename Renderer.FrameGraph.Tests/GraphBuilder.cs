using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Renderer.FrameGraph.Tests
{
    /// <summary>
    /// An operation with an arbitrary sync type and access list, so tests can build graphs
    /// that the real operations can't express (e.g. a UAV read in the Copy stage).
    /// </summary>
    public class TestOperation : IGraphOperation
    {
        private readonly ResourceAccess[] accesses;

        public TestOperation(string id, GraphSyncType syncType, params ResourceAccess[] accesses)
        {
            Id = id;
            SyncType = syncType;
            this.accesses = accesses;
        }

        public IEnumerable<ResourceAccess> ResourceAccesses => accesses;
        public GraphSyncType SyncType { get; }
        public string Id { get; }

        public override string ToString() => Id;
    }

    /// <summary>A resource type that isn't a texture. The graph has no real one, so it only exists for tests.</summary>
    public class NonTextureResourceType : IGraphResourceType
    {
    }

    public static class GraphBuilder
    {
        public static GraphResource BackBuffer(string name = "BackBuffer") => new GraphResource
        {
            Key = new GraphResourceKey { Description = name, Id = Guid.NewGuid() },
            Type = new TextureResourceType { Format = TextureFormat.BackBufferFormat, Dimensions = new BackBufferDimension() },
        };

        public static GraphResource Texture(string name, TextureFormat format = TextureFormat.R8G8B8A8_UNorm) => new GraphResource
        {
            Key = new GraphResourceKey { Description = name, Id = Guid.NewGuid() },
            Type = new TextureResourceType { Format = format, Dimensions = new BackBufferDimension() },
        };

        public static GraphResource NonTexture(string name) => new GraphResource
        {
            Key = new GraphResourceKey { Description = name, Id = Guid.NewGuid() },
            Type = new NonTextureResourceType(),
        };

        public static ResourceAccess Write(IGraphResource resource, ResourceAccessType type) =>
            new ResourceAccess { Resource = resource, Type = type, Mode = ResourceAccessMode.Write };

        public static ResourceAccess Read(IGraphResource resource, ResourceAccessType type) =>
            new ResourceAccess { Resource = resource, Type = type, Mode = ResourceAccessMode.Read };

        public static ResourceAccess ReadWrite(IGraphResource resource, ResourceAccessType type) =>
            new ResourceAccess { Resource = resource, Type = type, Mode = ResourceAccessMode.ReadWrite };

        public static TestOperation Op(string id, GraphSyncType syncType, params ResourceAccess[] accesses) =>
            new TestOperation(id, syncType, accesses);

        public static Graph Graph(GraphResource output, params IGraphOperation[] operations) =>
            new Graph { Operations = operations, Output = output };

        public static List<IGraphInstruction> Analyze(GraphResource output, params IGraphOperation[] operations) =>
            AnalyzeGraph(output, operations).Instructions.ToList();

        public static FrameGraphAnalysis AnalyzeGraph(GraphResource output, params IGraphOperation[] operations) =>
            new FrameGraphAnalyzer().Analyze(Graph(output, operations));

        public static HistoryGraphResource History(GraphResource of, int frames = 1) =>
            new HistoryGraphResource { Of = of, Frames = frames };
    }

    /// <summary>
    /// Turns instructions into short strings so that tests can compare whole instruction
    /// streams and get a readable diff when they fail.
    /// </summary>
    public static class InstructionText
    {
        public static string Describe(IGraphInstruction instruction) => instruction switch
        {
            BeginResourceLifetime begin => $"Begin {begin.Resource.Key.Description} as {begin.Access}",
            EndResourceLifetime end => $"End {end.Resource.Key.Description}",
            ExecuteOperation execute => $"Execute {execute.Operation.Id}",
            Present present => $"Present {present.Target.Key.Description}",
            Barrier barrier => $"Barrier {barrier.Resource.Key.Description}: {barrier.FromResourceType}{Syncs(barrier.FromSyncType)} -> {barrier.ToResourceType}{Syncs([barrier.ToSyncType])}",
            _ => throw new ArgumentException($"Unknown instruction type {instruction.GetType().Name}"),
        };

        public static string[] Describe(IEnumerable<IGraphInstruction> instructions) => instructions.Select(Describe).ToArray();

        // The reader set is a HashSet in the analyzer, so sort by name for a stable description.
        private static string Syncs(IEnumerable<GraphSyncType> syncs) => "[" + string.Join(", ", syncs.Select(s => s.ToString()).Order(StringComparer.Ordinal)) + "]";
    }

    public static class InstructionQueries
    {
        public static List<Barrier> BarriersFor(this IEnumerable<IGraphInstruction> instructions, IGraphResource resource) =>
            instructions.OfType<Barrier>().Where(b => b.Resource == resource).ToList();

        public static int IndexOfExecute(this List<IGraphInstruction> instructions, IGraphOperation op) =>
            instructions.FindIndex(i => i is ExecuteOperation e && e.Operation == op);

        /// <summary>The barriers emitted between the previous operation's execution and this one's.</summary>
        public static List<Barrier> BarriersBefore(this List<IGraphInstruction> instructions, IGraphOperation op)
        {
            var index = instructions.IndexOfExecute(op);
            if (index < 0) throw new ArgumentException($"{op.Id} was never executed");

            var start = index == 0 ? 0 : instructions.FindLastIndex(index - 1, i => i is ExecuteOperation) + 1;
            return instructions.Skip(start).Take(index - start).OfType<Barrier>().ToList();
        }
    }
}
