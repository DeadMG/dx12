using NUnit.Framework;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System.Collections.Generic;
using System.Linq;
using static Renderer.FrameGraph.Definitions.GraphSyncType;
using static Renderer.FrameGraph.Definitions.ResourceAccessType;
using static Renderer.FrameGraph.Tests.GraphBuilder;
using static Renderer.FrameGraph.Tests.InstructionText;

namespace Renderer.FrameGraph.Tests
{
    [TestFixture]
    public class LifetimeTests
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
        public void SingleUseResource_BeginsBeforeAndEndsAfterItsOnlyOperation()
        {
            var scratch = Texture("Scratch");
            var write = Op("Write", Raytrace, Write(scratch, UnorderedAccessView));

            var instructions = Analyze(output, write, writeOutput);

            Assert.That(Describe(instructions).Take(3), Is.EqualTo(new[]
            {
                "Begin Scratch as UnorderedAccessView",
                "Execute Write",
                "End Scratch",
            }));
        }

        [Test]
        public void Lifetime_BeginsInTheStateOfItsFirstAccess()
        {
            var texture = Texture("T");
            var write = Op("Write", Copy, Write(texture, CopyDestination));
            var read = Op("Read", Copy, Read(texture, CopySource));

            var instructions = Analyze(output, write, read, writeOutput);

            var begin = instructions.OfType<BeginResourceLifetime>().Single(b => b.Resource == texture);
            Assert.That(begin.Access, Is.EqualTo(CopyDestination));
        }

        [Test]
        public void Lifetime_SpansFromFirstToLastUse()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var unrelated = Op("Unrelated", Raytrace, Write(Texture("Other"), UnorderedAccessView));
            var read = Op("Read", Copy, Read(texture, CopySource));
            var after = Op("After", Raytrace, Write(Texture("Another"), UnorderedAccessView));

            var instructions = Analyze(output, write, unrelated, read, after, writeOutput);

            var begin = instructions.FindIndex(i => i is BeginResourceLifetime b && b.Resource == texture);
            var end = instructions.FindIndex(i => i is EndResourceLifetime e && e.Resource == texture);

            Assert.That(begin, Is.EqualTo(instructions.IndexOfExecute(write) - 1), "Begins immediately before its first use");
            Assert.That(end, Is.EqualTo(instructions.IndexOfExecute(read) + 1), "Ends immediately after its last use");
        }

        [Test]
        public void EachResourceBeginsAndEndsExactlyOnce()
        {
            var texture = Texture("T");
            var write = Op("Write", Raytrace, Write(texture, UnorderedAccessView));
            var read1 = Op("Read 1", Copy, Read(texture, CopySource));
            var rewrite = Op("Rewrite", Raytrace, Write(texture, UnorderedAccessView));
            var read2 = Op("Read 2", Copy, Read(texture, CopySource));

            var instructions = Analyze(output, write, read1, rewrite, read2, writeOutput);

            Assert.That(instructions.OfType<BeginResourceLifetime>().Count(b => b.Resource == texture), Is.EqualTo(1));
            Assert.That(instructions.OfType<EndResourceLifetime>().Count(e => e.Resource == texture), Is.EqualTo(1));
            Assert.That(instructions.FindIndex(i => i is EndResourceLifetime e && e.Resource == texture),
                Is.EqualTo(instructions.IndexOfExecute(read2) + 1));
        }

        [Test]
        public void ResourcesWithDisjointUses_HaveDisjointLifetimes()
        {
            // This is what lets the backend alias A and B onto the same memory.
            var a = Texture("A");
            var b = Texture("B");
            var writeA = Op("Write A", Raytrace, Write(a, UnorderedAccessView));
            var readA = Op("Read A", Copy, Read(a, CopySource));
            var writeB = Op("Write B", Raytrace, Write(b, UnorderedAccessView));
            var readB = Op("Read B", Copy, Read(b, CopySource));

            var instructions = Analyze(output, writeA, readA, writeB, readB, writeOutput);

            var endA = instructions.FindIndex(i => i is EndResourceLifetime e && e.Resource == a);
            var beginB = instructions.FindIndex(i => i is BeginResourceLifetime bg && bg.Resource == b);
            Assert.That(endA, Is.LessThan(beginB));
        }

        [Test]
        public void ResourcesUsedTogether_HaveOverlappingLifetimes()
        {
            var a = Texture("A");
            var b = Texture("B");
            var writeA = Op("Write A", Raytrace, Write(a, UnorderedAccessView));
            var writeB = Op("Write B", Raytrace, Write(b, UnorderedAccessView));
            var readBoth = Op("Read both", Copy, Read(a, CopySource), Read(b, CopySource));

            var instructions = Analyze(output, writeA, writeB, readBoth, writeOutput);

            var executeReadBoth = instructions.IndexOfExecute(readBoth);
            foreach (var resource in new[] { a, b })
            {
                var begin = instructions.FindIndex(i => i is BeginResourceLifetime bg && bg.Resource == resource);
                var end = instructions.FindIndex(i => i is EndResourceLifetime e && e.Resource == resource);
                Assert.That(begin, Is.LessThan(executeReadBoth));
                Assert.That(end, Is.GreaterThan(executeReadBoth));
            }
        }

        [Test]
        public void SeveralResourcesEndingAtOneOperation_AllEndAfterIt()
        {
            var a = Texture("A");
            var b = Texture("B");
            var write = Op("Write", Raytrace, Write(a, UnorderedAccessView), Write(b, UnorderedAccessView));
            var read = Op("Read", Copy, Read(a, CopySource), Read(b, CopySource), Write(output, CopyDestination));

            var instructions = Analyze(output, write, read);

            var executeRead = instructions.IndexOfExecute(read);
            Assert.That(Describe(instructions.Skip(executeRead + 1).TakeWhile(i => i is EndResourceLifetime)),
                Is.EquivalentTo(new[] { "End A", "End B" }));
        }

        [Test]
        public void Output_IsNotReleasedUntilAfterPresent()
        {
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));
            var drawAgain = Op("Draw again", GraphSyncType.RenderTarget, ReadWrite(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, draw, drawAgain);

            var ends = instructions.OfType<EndResourceLifetime>().Where(e => e.Resource == output).ToList();
            Assert.That(ends, Has.Count.EqualTo(1));
            Assert.That(instructions.IndexOf(ends[0]), Is.EqualTo(instructions.Count - 1));
            Assert.That(instructions.FindIndex(i => i is Present), Is.EqualTo(instructions.Count - 2));
        }

        [Test]
        public void Output_BeginsLikeAnyOtherResource()
        {
            var draw = Op("Draw", GraphSyncType.RenderTarget, Write(output, ResourceAccessType.RenderTarget));

            var instructions = Analyze(output, draw);

            Assert.That(Describe(instructions)[0], Is.EqualTo("Begin BackBuffer as RenderTarget"));
        }

        [Test]
        public void EveryOperationIsExecutedOnceInGraphOrder()
        {
            var texture = Texture("T");
            var ops = new IGraphOperation[]
            {
                Op("A", Raytrace, Write(texture, UnorderedAccessView)),
                Op("B", Copy, Read(texture, CopySource)),
                Op("C", Raytrace, Write(Texture("U"), UnorderedAccessView)),
                writeOutput,
            };

            var instructions = Analyze(output, ops);

            Assert.That(instructions.OfType<ExecuteOperation>().Select(e => e.Operation), Is.EqualTo(ops));
        }

        [Test]
        public void ResourceIsNeverUsedOutsideItsLifetime()
        {
            var tlas = AccelerationStructure("TLAS");
            var colour = Texture("Colour", TextureFormat.BackBufferFormat);
            var albedo = Texture("Albedo");
            var ops = new IGraphOperation[]
            {
                Op("Build", BuildAS, Write(tlas, RaytracingAccelerationStructure)),
                Op("Trace", Raytrace, Read(tlas, RaytracingAccelerationStructure), Write(colour, UnorderedAccessView), Write(albedo, UnorderedAccessView)),
                Op("Shade", Raytrace, Read(albedo, UnorderedAccessView), ReadWrite(colour, UnorderedAccessView)),
                Op("Copy", Copy, Read(colour, CopySource), Write(output, CopyDestination)),
                Op("UI", GraphSyncType.RenderTarget, ReadWrite(output, ResourceAccessType.RenderTarget)),
            };

            var instructions = Analyze(output, ops);

            LifetimeAssert.ResourcesAreOnlyUsedWhileAlive(instructions);
        }
    }

    public static class LifetimeAssert
    {
        /// <summary>
        /// Walks the instruction stream and checks that every resource is begun once, ended once,
        /// and that every barrier and execution only touches resources that are currently alive.
        /// </summary>
        public static void ResourcesAreOnlyUsedWhileAlive(IReadOnlyList<IGraphInstruction> instructions)
        {
            var alive = new HashSet<IGraphResource>();
            var dead = new HashSet<IGraphResource>();

            foreach (var instruction in instructions)
            {
                switch (instruction)
                {
                    case BeginResourceLifetime begin:
                        Assert.That(dead, Does.Not.Contain(begin.Resource), $"{begin.Resource.Key.Description} was begun after it ended");
                        Assert.That(alive.Add(begin.Resource), Is.True, $"{begin.Resource.Key.Description} was begun twice");
                        break;
                    case EndResourceLifetime end:
                        Assert.That(alive.Remove(end.Resource), Is.True, $"{end.Resource.Key.Description} was ended while not alive");
                        dead.Add(end.Resource);
                        break;
                    case Barrier barrier:
                        Assert.That(alive, Does.Contain(barrier.Resource), $"Barrier on {barrier.Resource.Key.Description} outside its lifetime");
                        break;
                    case ExecuteOperation execute:
                        foreach (var access in execute.Operation.ResourceAccesses)
                        {
                            Assert.That(alive, Does.Contain(access.Resource), $"{execute.Operation.Id} used {access.Resource.Key.Description} outside its lifetime");
                        }
                        break;
                    case Present present:
                        Assert.That(alive, Does.Contain(present.Target), "Presented a resource that is not alive");
                        break;
                }
            }

            Assert.That(alive, Is.Empty, "Every resource must be ended by the end of the frame");
        }
    }
}
