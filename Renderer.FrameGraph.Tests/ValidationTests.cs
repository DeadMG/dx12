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
            var output = AccelerationStructure("Not a texture");
            var write = Op("Write", BuildAS, Write(output, RaytracingAccelerationStructure));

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
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView), Write(output, UnorderedAccessView));
            var both = Op("Both", Copy, Read(texture, CopySource), Read(texture, CopySource));

            Assert.That(() => Analyze(output, write, both), Throws.InvalidOperationException.With.Message.Contains("Twice"));
        }

        [Test]
        [Ignore("Analyzer bug: a graph that never writes its output fails with KeyNotFoundException from the final Present barrier instead of a clear error. Remove this Ignore once fixed.")]
        public void OutputThatIsNeverWritten_Throws()
        {
            var output = BackBuffer();
            var unrelated = Op("Unrelated", Raytrace, Write(Texture("T"), UnorderedAccessView));

            Assert.That(() => Analyze(output, unrelated), Throws.InvalidOperationException);
        }
    }
}
