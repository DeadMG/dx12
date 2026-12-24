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
        private BackBufferResource output = null!;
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
            Assert.That(analysis.GetResource(output).AccessTypes, Is.EquivalentTo(new[] { ResourceAccessType.RenderTarget }));
        }

        [Test]
        public void Resources_AreListedOnceInOrderOfFirstUse()
        {
            var a = Texture("A");
            var b = Texture("B");
            var c = Texture("C");
            var writeC = Op("Write C", Raytrace, Write(c, UnorderedAccessView));
            var trace = Op("Trace", Raytrace, Read(c, UnorderedAccessView), Write(b, UnorderedAccessView), Write(a, UnorderedAccessView));
            var copyA = Op("Copy A", Copy, Read(a, CopySource), Write(output, CopyDestination));
            var readBoth = Op("Read both", Copy, Read(a, CopySource), Read(b, UnorderedAccessView));

            var analysis = AnalyzeGraph(output, writeC, trace, copyA, readBoth);

            Assert.That(analysis.Resources.Select(r => r.Resource), Is.EqualTo(new IGraphResource[] { c, b, a, output }));
        }

        [Test]
        public void AccessTypes_IncludeEveryUseNotJustTheFirst()
        {
            var texture = Texture("T");
            var trace = Op("Trace", Raytrace, Write(texture, UnorderedAccessView));
            var draw = Op("Draw", GraphSyncType.RenderTarget, ReadWrite(texture, ResourceAccessType.RenderTarget));
            var copy = Op("Copy", Copy, Read(texture, CopySource), Write(output, CopyDestination));

            var analysis = AnalyzeGraph(output, trace, draw, copy);

            Assert.That(analysis.GetResource(texture).AccessTypes, Is.EquivalentTo(new[] { UnorderedAccessView, ResourceAccessType.RenderTarget, CopySource }));
        }

        [Test]
        public void AccessTypes_ListRepeatedUsesOnce()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var read = Op("Read", Raytrace, Read(texture, UnorderedAccessView));

            var analysis = AnalyzeGraph(output, write, read, writeOutput);

            Assert.That(analysis.GetResource(texture).AccessTypes, Is.EquivalentTo(new[] { UnorderedAccessView }));
        }

        [Test]
        public void AccessTypes_AreTrackedSeparatelyForEachResource()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var copy = Op("Copy", Copy, Read(texture, CopySource), Write(output, CopyDestination));

            var analysis = AnalyzeGraph(output, write, copy, writeOutput);

            Assert.That(analysis.GetResource(texture).AccessTypes, Is.EquivalentTo(new[] { UnorderedAccessView, CopySource }));
            Assert.That(analysis.GetResource(output).AccessTypes, Is.EquivalentTo(new[] { CopyDestination, ResourceAccessType.RenderTarget }));
        }

        [Test]
        public void ResourceNotInGraph_Throws()
        {
            var analysis = AnalyzeGraph(output, writeOutput);

            Assert.That(() => analysis.GetResource(Texture("Elsewhere")), Throws.ArgumentException.With.Message.Contains("Elsewhere"));
        }
    }
}
