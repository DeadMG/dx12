using NUnit.Framework;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System.Linq;
using static Renderer.FrameGraph.Definitions.GraphSyncType;
using static Renderer.FrameGraph.Definitions.ResourceAccessType;
using static Renderer.FrameGraph.Tests.GraphBuilder;
using static Renderer.FrameGraph.Tests.InstructionText;

namespace Renderer.FrameGraph.Tests
{
    [TestFixture]
    public class BarrierTests
    {
        private GraphResource output = null!;
        private TestOperation writeOutput = null!;

        [SetUp]
        public void SetUp()
        {
            // Every graph needs to produce the back buffer. Tests that are not about the output
            // append this operation so that the graph is valid.
            output = BackBuffer();
            writeOutput = Op("Write output", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
        }

        [Test]
        public void FirstWrite_EmitsNoBarrier()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, writeOutput);

            Assert.That(instructions.BarriersFor(texture), Is.Empty);
        }

        [Test]
        public void LayoutChange_TransitionsFromWriterStageToReaderStage()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var read = Op("Read", Copy, Read(texture, CopySource));

            var instructions = Analyze(output, write, read, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(read)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> CopySource[Copy]",
            }));
        }

        [Test]
        public void ReadInSameLayoutFromNewStage_EmitsSyncOnlyBarrier()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var read = Op("Read", Copy, Read(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, read, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(read)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Copy]",
            }));
        }

        [Test]
        public void ReadInStageAlreadySyncedSinceLastWrite_EmitsNoBarrier()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var firstRead = Op("Read 1", Copy, Read(texture, UnorderedAccessView));
            var secondRead = Op("Read 2", Copy, Read(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, firstRead, secondRead, writeOutput);

            Assert.That(instructions.BarriersBefore(firstRead), Has.Count.EqualTo(1));
            Assert.That(instructions.BarriersBefore(secondRead), Is.Empty);
        }

        [Test]
        public void ReadInAnotherNewStage_SyncsOnlyAgainstTheWriter()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var firstRead = Op("Read 1", Copy, Read(texture, UnorderedAccessView));
            var secondRead = Op("Read 2", BuildAS, Read(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, firstRead, secondRead, writeOutput);

            // Reads don't have to wait for each other, so the earlier Copy read is not included.
            Assert.That(Describe(instructions.BarriersBefore(secondRead)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[BuildAS]",
            }));
        }

        [Test]
        public void WriteAfterReads_SyncsFromUnionOfReaderStages()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copyRead = Op("Copy read", Copy, Read(texture, UnorderedAccessView));
            var buildRead = Op("Build read", BuildAS, Read(texture, UnorderedAccessView));
            var rewrite = Op("Rewrite", GraphSyncType.RenderTarget, Write(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, copyRead, buildRead, rewrite, writeOutput);

            var barrier = instructions.BarriersBefore(rewrite).Single();
            Assert.That(barrier.FromSyncType, Is.EquivalentTo(new[] { Raytrace, Copy, BuildAS }));
            Assert.That(barrier.ToSyncType, Is.EqualTo(GraphSyncType.RenderTarget));
        }

        [Test]
        public void WriteResetsTheReaderSet()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copyRead = Op("Copy read", Copy, Read(texture, UnorderedAccessView));
            var rewrite = Op("Rewrite", Raytrace, Write(texture, UnorderedAccessView));
            var buildRead = Op("Build read", BuildAS, Read(texture, UnorderedAccessView));
            var copyReadAgain = Op("Copy read again", Copy, Read(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, copyRead, rewrite, buildRead, copyReadAgain, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(buildRead)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[BuildAS]",
            }));
            // Copy had already synced against the first write, but not the second one.
            Assert.That(Describe(instructions.BarriersBefore(copyReadAgain)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Copy]",
            }));
        }

        [Test]
        public void WriteAfterWriteInSameLayoutAndStage_EmitsBarrier()
        {
            var texture = Texture("T");
            var first = Op("Write 1", Raytrace, Write(texture, UnorderedAccessView));
            var second = Op("Write 2", Raytrace, Write(texture, UnorderedAccessView));

            var instructions = Analyze(output, first, second, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(second)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Raytrace]",
            }));
        }

        [Test]
        public void ReadWriteInSameLayoutAndStage_EmitsRenderTargetToRenderTargetBarrier()
        {
            // The graph deliberately emits RT -> RT; the D3D12 backend is responsible for eliding it.
            var clear = Op("Clear", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
            var draw = Op("Draw", GraphSyncType.RenderTarget, ReadWrite(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, clear, draw);

            Assert.That(Describe(instructions.BarriersBefore(draw)), Is.EqualTo(new[]
            {
                "Barrier BackBuffer: RenderTarget[RenderTarget] -> RenderTarget[RenderTarget]",
            }));
        }

        [Test]
        public void ReadThatChangesLayout_CountsAsWriteForLaterReaders()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copyRead = Op("Copy read", Copy, Read(texture, CopySource));
            var buildRead = Op("Build read", BuildAS, Read(texture, CopySource));

            var instructions = Analyze(output, write, copyRead, buildRead, writeOutput);

            // The layout transition is the last "write", so the writer's stage is no longer relevant.
            Assert.That(Describe(instructions.BarriersBefore(buildRead)), Is.EqualTo(new[]
            {
                "Barrier T: CopySource[Copy] -> CopySource[BuildAS]",
            }));
        }

        [Test]
        public void LayoutChangeAfterReads_SyncsFromAllReaderStages()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copyRead = Op("Copy read", Copy, Read(texture, UnorderedAccessView));
            var copy = Op("Copy from", Copy, Read(texture, CopySource));

            var instructions = Analyze(output, write, copyRead, copy, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(copy)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Copy, Raytrace] -> CopySource[Copy]",
            }));
        }

        [Test]
        public void EarlierBarriersAreNotChangedByLaterAccesses()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copyRead = Op("Copy read", Copy, Read(texture, UnorderedAccessView));
            var buildRead = Op("Build read", BuildAS, Read(texture, UnorderedAccessView));
            var rewrite = Op("Rewrite", Raytrace, Write(texture, UnorderedAccessView));
            var copyReadAgain = Op("Copy read again", Copy, Read(texture, UnorderedAccessView));
            var rewriteAgain = Op("Rewrite again", BuildAS, Write(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, copyRead, buildRead, rewrite, copyReadAgain, rewriteAgain, writeOutput);

            // Each write barrier takes a snapshot of the reader set rather than sharing the live set.
            Assert.That(Describe(instructions.BarriersFor(texture)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Copy]",
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[BuildAS]",
                "Barrier T: UnorderedAccessView[BuildAS, Copy, Raytrace] -> UnorderedAccessView[Raytrace]",
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Copy]",
                "Barrier T: UnorderedAccessView[Copy, Raytrace] -> UnorderedAccessView[BuildAS]",
            }));
        }

        [Test]
        public void BarriersAreEmittedImmediatelyBeforeTheOperationThatNeedsThem()
        {
            var a = Texture("A");
            var b = Texture("B");
            var writeA = Op("Write A", Raytrace, Write(a, UnorderedAccessView));
            var writeB = Op("Write B", Raytrace, Write(b, UnorderedAccessView));
            var readA = Op("Read A", Copy, Read(a, CopySource), Write(output, CopyDestination));
            var readB = Op("Read B", GraphSyncType.RenderTarget, Read(b, UnorderedAccessView), ReadWrite(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, writeA, writeB, readA, readB);

            Assert.That(Describe(instructions), Is.EqualTo(new[]
            {
                "Begin A as UnorderedAccessView",
                "Execute Write A",
                "Begin B as UnorderedAccessView",
                "Execute Write B",
                "Barrier A: UnorderedAccessView[Raytrace] -> CopySource[Copy]",
                "Begin BackBuffer as CopyDestination",
                "Execute Read A",
                "End A",
                "Barrier B: UnorderedAccessView[Raytrace] -> UnorderedAccessView[RenderTarget]",
                "Barrier BackBuffer: CopyDestination[Copy] -> RenderTarget[RenderTarget]",
                "Execute Read B",
                "End B",
                "Barrier BackBuffer: RenderTarget[RenderTarget] -> Present[Present]",
                "Present BackBuffer",
                "End BackBuffer",
            }));
        }

        [Test]
        public void ResourcesAreTrackedIndependently()
        {
            var a = Texture("A");
            var b = Texture("B");
            var writeBoth = Op("Write both", Raytrace, Write(a, UnorderedAccessView), Write(b, UnorderedAccessView));
            var readA = Op("Read A", Copy, Read(a, UnorderedAccessView));
            var readBoth = Op("Read both", Copy, Read(a, UnorderedAccessView), Read(b, UnorderedAccessView));

            var instructions = Analyze(output, writeBoth, readA, readBoth, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(readA)), Is.EqualTo(new[]
            {
                "Barrier A: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Copy]",
            }));
            Assert.That(Describe(instructions.BarriersBefore(readBoth)), Is.EqualTo(new[]
            {
                "Barrier B: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Copy]",
            }));
        }

        [Test]
        public void AccelerationStructureBuiltThenTraced_SyncsBuildToRaytrace()
        {
            var tlas = AccelerationStructure("TLAS");
            var build = Op("Build", BuildAS, Write(tlas, RaytracingAccelerationStructure));
            var trace = Op("Trace", Raytrace, Read(tlas, RaytracingAccelerationStructure), Write(Texture("Colour"), UnorderedAccessView));

            var instructions = Analyze(output, build, trace, writeOutput);

            Assert.That(Describe(instructions.BarriersFor(tlas)), Is.EqualTo(new[]
            {
                "Barrier TLAS: RaytracingAccelerationStructure[BuildAS] -> RaytracingAccelerationStructure[Raytrace]",
            }));
        }

        [Test]
        public void ReadAfterWriteInSameStage_EmitsBarrier()
        {
            // Two raytracing dispatches: the first writes a UAV, the second reads it. Without a
            // UAV barrier between them, the second may read before the first's writes land.
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var read = Op("Read", Raytrace, Read(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, read, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(read)), Is.EqualTo(new[]
            {
                "Barrier T: UnorderedAccessView[Raytrace] -> UnorderedAccessView[Raytrace]",
            }));
        }

        [Test]
        public void SecondReadInWritersStage_EmitsNoFurtherBarrier()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var firstRead = Op("Read 1", Raytrace, Read(texture, UnorderedAccessView));
            var secondRead = Op("Read 2", Raytrace, Read(texture, UnorderedAccessView));

            var instructions = Analyze(output, write, firstRead, secondRead, writeOutput);

            Assert.That(instructions.BarriersBefore(firstRead), Has.Count.EqualTo(1));
            Assert.That(instructions.BarriersBefore(secondRead), Is.Empty);
        }

        [Test]
        public void ReadThatChangesLayout_SyncsItsOwnStageForLaterReads()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var firstCopy = Op("Copy 1", Copy, Read(texture, CopySource));
            var secondCopy = Op("Copy 2", Copy, Read(texture, CopySource));

            var instructions = Analyze(output, write, firstCopy, secondCopy, writeOutput);

            Assert.That(instructions.BarriersBefore(firstCopy), Has.Count.EqualTo(1));
            Assert.That(instructions.BarriersBefore(secondCopy), Is.Empty);
        }

        [Test]
        public void WriteThatChangesLayout_DoesNotSyncItsOwnStageForLaterReads()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copyInto = Op("Copy into", Copy, Write(texture, CopyDestination));
            var readBack = Op("Read back", Copy, Read(texture, CopyDestination));

            var instructions = Analyze(output, write, copyInto, readBack, writeOutput);

            Assert.That(Describe(instructions.BarriersBefore(readBack)), Is.EqualTo(new[]
            {
                "Barrier T: CopyDestination[Copy] -> CopyDestination[Copy]",
            }));
        }
    }

    [TestFixture]
    public class PresentBarrierTests
    {
        [Test]
        public void OutputLastUsedAsRenderTarget_TransitionsToPresentAfterLastOperation()
        {
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, draw);

            Assert.That(Describe(instructions), Is.EqualTo(new[]
            {
                "Begin BackBuffer as RenderTarget",
                "Execute Draw",
                "Barrier BackBuffer: RenderTarget[RenderTarget] -> Present[Present]",
                "Present BackBuffer",
                "End BackBuffer",
            }));
        }

        [Test]
        public void OutputLastWrittenByCopy_TransitionsFromCopyDestination()
        {
            var output = BackBuffer();
            var source = Texture("Source", TextureFormat.BackBufferFormat);
            var write = Op("Write", Raytrace, Write(source, UnorderedAccessView));
            var copy = Op("Copy", Copy, Write(output, CopyDestination), Read(source, CopySource));

            var instructions = Analyze(output, write, copy);

            Assert.That(Describe(instructions.BarriersFor(output)), Is.EqualTo(new[]
            {
                "Barrier BackBuffer: CopyDestination[Copy] -> Present[Present]",
            }));
        }

        [Test]
        public void OutputWithManyReaders_SyncsPresentFromAllOfThem()
        {
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
            var raytraceRead = Op("Raytrace read", Raytrace, Read(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, draw, raytraceRead);

            Assert.That(Describe(instructions.BarriersFor(output)).Last(), Is.EqualTo(
                "Barrier BackBuffer: RenderTarget[Raytrace, RenderTarget] -> Present[Present]"));
        }

        [Test]
        public void OutputAlreadyInPresentState_GetsNoExtraBarrier()
        {
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
            var toPresent = Op("To present", GraphSyncType.Present, Read(output, ResourceAccessType.Present));

            var instructions = Analyze(output, draw, toPresent);

            Assert.That(Describe(instructions.BarriersFor(output)), Is.EqualTo(new[]
            {
                "Barrier BackBuffer: RenderTarget[RenderTarget] -> Present[Present]",
            }));
            Assert.That(instructions.IndexOf(instructions.BarriersFor(output).Single()), Is.LessThan(instructions.IndexOfExecute(toPresent)));
        }

        [Test]
        public void PresentIsTheLastOperationBeforeTheOutputIsReleased()
        {
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, draw);

            Assert.That(instructions[^2], Is.InstanceOf<Present>().With.Property(nameof(Instructions.Present.Target)).SameAs(output));
            Assert.That(instructions[^1], Is.InstanceOf<EndResourceLifetime>().With.Property(nameof(EndResourceLifetime.Resource)).SameAs(output));
        }
    }
}
