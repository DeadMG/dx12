using NUnit.Framework;
using Renderer.FrameGraph.Definitions;
using System.Linq;
using static Renderer.FrameGraph.Definitions.GraphSyncType;
using static Renderer.FrameGraph.Definitions.ResourceAccessType;
using static Renderer.FrameGraph.Tests.GraphBuilder;

namespace Renderer.FrameGraph.Tests
{
    [TestFixture]
    public class ResourceTests
    {
        private GraphResource output = null!;
        private TestOperation writeOutput = null!;

        [SetUp]
        public void SetUp()
        {
            output = BackBuffer();
            writeOutput = Op("Write output", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
        }

        [Test]
        public void OutputOnly_ListsJustTheOutput()
        {
            var analysis = AnalyzeGraph(output, writeOutput);

            Assert.That(analysis.Resources.Select(r => r.Resource), Is.EqualTo(new[] { output }));
            Assert.That(analysis.IsUnorderedAccess(output), Is.False);
        }

        [Test]
        public void Resources_AreListedOnceInOrderOfFirstUse()
        {
            var a = Texture("A");
            var b = Texture("B");
            var tlas = AccelerationStructure("TLAS");
            var build = Op("Build", BuildAS, Write(tlas, RaytracingAccelerationStructure));
            var trace = Op("Trace", Raytrace, Read(tlas, RaytracingAccelerationStructure), Write(b, UnorderedAccessView), Write(a, UnorderedAccessView));
            var copyA = Op("Copy A", Copy, Read(a, CopySource), Write(output, CopyDestination));
            var readBoth = Op("Read both", Copy, Read(a, CopySource), Read(b, UnorderedAccessView));

            var analysis = AnalyzeGraph(output, build, trace, copyA, readBoth);

            Assert.That(analysis.Resources.Select(r => r.Resource), Is.EqualTo(new[] { tlas, b, a, output }));
        }

        [Test]
        public void ResourceWrittenAsUAV_IsUnorderedAccess()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));

            var analysis = AnalyzeGraph(output, write, writeOutput);

            Assert.That(analysis.IsUnorderedAccess(texture), Is.True);
        }

        [Test]
        public void ResourceOnlyLaterReadAsUAV_IsUnorderedAccess()
        {
            // The flag covers every access, not just the one that creates the resource.
            var texture = Texture("T");
            var write = Op("Write", GraphSyncType.RenderTarget, Write(texture, ResourceAccessType.RenderTarget));
            var read = Op("Read", Raytrace, Read(texture, UnorderedAccessView));

            var analysis = AnalyzeGraph(output, write, read, writeOutput);

            Assert.That(analysis.IsUnorderedAccess(texture), Is.True);
        }

        [Test]
        public void ResourceNeverAccessedAsUAV_IsNotUnorderedAccess()
        {
            var texture = Texture("T");
            var write = Op("Write", GraphSyncType.RenderTarget, Write(texture, ResourceAccessType.RenderTarget));
            var copy = Op("Copy", Copy, Read(texture, CopySource), Write(output, CopyDestination));

            var analysis = AnalyzeGraph(output, write, copy);

            Assert.That(analysis.IsUnorderedAccess(texture), Is.False);
            Assert.That(analysis.IsUnorderedAccess(output), Is.False);
        }

        [Test]
        public void AccelerationStructure_IsNotUnorderedAccess()
        {
            var tlas = AccelerationStructure("TLAS");
            var build = Op("Build", BuildAS, Write(tlas, RaytracingAccelerationStructure));
            var trace = Op("Trace", Raytrace, Read(tlas, RaytracingAccelerationStructure), Write(Texture("Colour"), UnorderedAccessView));

            var analysis = AnalyzeGraph(output, build, trace, writeOutput);

            Assert.That(analysis.IsUnorderedAccess(tlas), Is.False);
        }

        [Test]
        public void HistoryAndCurrent_AreOneResource()
        {
            var texture = Texture("T");
            var history = History(texture);
            var accumulate = Op("Accumulate", Raytrace, Read(history, UnorderedAccessView), Write(texture, UnorderedAccessView));

            var analysis = AnalyzeGraph(output, accumulate, writeOutput);

            Assert.That(analysis.Resources.Select(r => r.Resource), Is.EqualTo(new[] { texture, output }));
            Assert.That(analysis.GetResource(history), Is.SameAs(analysis.GetResource(texture)));
        }

        [Test]
        public void HistoryReadAsUAV_MakesTheResourceUnorderedAccess()
        {
            // The history is the same physical resource, so a UAV access through it counts.
            var texture = Texture("T");
            var readHistory = Op("Read history", Raytrace, Read(History(texture), UnorderedAccessView));
            var write = Op("Write", GraphSyncType.RenderTarget, Write(texture, ResourceAccessType.RenderTarget));

            var analysis = AnalyzeGraph(output, readHistory, write, writeOutput);

            Assert.That(analysis.IsUnorderedAccess(texture), Is.True);
        }

        [Test]
        public void ResourceNotInGraph_Throws()
        {
            var analysis = AnalyzeGraph(output, writeOutput);

            Assert.That(() => analysis.GetResource(Texture("Elsewhere")), Throws.ArgumentException.With.Message.Contains("Elsewhere"));
        }
    }
}
