using NUnit.Framework;
using Renderer.FrameGraph.Definitions;
using System;
using static Renderer.FrameGraph.Definitions.GraphSyncType;
using static Renderer.FrameGraph.Definitions.ResourceAccessType;
using static Renderer.FrameGraph.Tests.GraphBuilder;

namespace Renderer.FrameGraph.Tests
{
    [TestFixture]
    public class ValidationTests
    {
        [Test]
        public void OutputMustBeATexture()
        {
            var output = NonTexture("Not a texture");
            var write = Op("Write", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            Assert.That(() => Analyze(output, write), Throws.InvalidOperationException);
        }

        [Test]
        public void OutputMustHaveBackBufferFormat()
        {
            var output = Texture("Wrong format", TextureFormat.R8G8B8A8_UNorm);
            var write = Op("Write", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            Assert.That(() => Analyze(output, write), Throws.InvalidOperationException);
        }

        [Test]
        public void OutputMustHaveBackBufferSize()
        {
            var output = new GraphResource
            {
                Key = new GraphResourceKey { Description = "Wrong size", Id = Guid.NewGuid() },
                Type = new TextureResourceType { Format = TextureFormat.BackBufferFormat, Dimensions = new SpecificResourceDimension { Width = 1920, Height = 1080 } },
            };
            var write = Op("Write", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            Assert.That(() => Analyze(output, write), Throws.InvalidOperationException);
        }

        [Test]
        public void ReadingBeforeWriting_Throws()
        {
            var output = BackBuffer();
            var texture = Texture("Never written");
            var read = Op("Read", Copy, Read(texture, CopySource), Write(output, CopyDestination));

            Assert.That(() => Analyze(output, read), Throws.InvalidOperationException.With.Message.Contains("Never written"));
        }

        [Test]
        public void ReadWriteBeforeWriting_Throws()
        {
            // A read-modify-write of a resource with undefined contents is still a read before write.
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, ReadWrite(output, ResourceAccessType.RenderTarget));

            Assert.That(() => Analyze(output, draw), Throws.InvalidOperationException);
        }

        [Test]
        public void ResourceListedTwiceInOneOperation_Throws()
        {
            var output = BackBuffer();
            var texture = Texture("Twice");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView), Write(output, ResourceAccessType.RenderTarget));
            var both = Op("Both", Copy, Read(texture, CopySource), Read(texture, CopySource));

            Assert.That(() => Analyze(output, write, both), Throws.InvalidOperationException.With.Message.Contains("Twice"));
        }

        [Test]
        public void OutputWrittenAsUAV_Throws()
        {
            var output = BackBuffer("Output");
            var write = Op("Write", Raytrace, Write(output, UnorderedAccessView));

            Assert.That(() => Analyze(output, write), Throws.InvalidOperationException.With.Message.Contains("Output").And.Message.Contains("unordered access"));
        }

        [Test]
        public void OutputReadAsUAVAfterAnotherWrite_Throws()
        {
            // Even when the first access is legal, a later UAV access to the output is rejected.
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
            var read = Op("Read", Raytrace, Read(output, UnorderedAccessView));

            Assert.That(() => Analyze(output, draw, read), Throws.InvalidOperationException.With.Message.Contains("unordered access"));
        }

        [Test]
        public void OutputReadWrittenAsUAV_Throws()
        {
            var output = BackBuffer();
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
            var modify = Op("Modify", Raytrace, ReadWrite(output, UnorderedAccessView));

            Assert.That(() => Analyze(output, draw, modify), Throws.InvalidOperationException.With.Message.Contains("unordered access"));
        }

        [Test]
        public void OutputHistoryAccessedAsUAV_Throws()
        {
            // The history of the output is the same resource, so it can't be a UAV either.
            var output = BackBuffer();
            var readHistory = Op("Read history", Raytrace, Read(History(output), UnorderedAccessView), Write(Texture("T"), UnorderedAccessView));
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            Assert.That(() => Analyze(output, readHistory, draw), Throws.InvalidOperationException.With.Message.Contains("unordered access"));
        }

        [Test]
        public void OutputCopiedIntoAfterRaytracing_IsAllowed()
        {
            // The shape the renderer uses: raytrace into a UAV texture, then copy it into the output.
            var output = BackBuffer();
            var colour = Texture("Colour", TextureFormat.BackBufferFormat);
            var trace = Op("Trace", Raytrace, Write(colour, UnorderedAccessView));
            var copy = Op("Copy", Copy, Read(colour, CopySource), Write(output, CopyDestination));

            Assert.That(() => Analyze(output, trace, copy), Throws.Nothing);
        }

        [Test]
        public void OutputThatIsNeverWritten_Throws()
        {
            var output = BackBuffer();
            var unrelated = Op("Unrelated", Raytrace, Write(Texture("T"), UnorderedAccessView));

            Assert.That(() => Analyze(output, unrelated), Throws.InvalidOperationException);
        }
    }
}
