using NUnit.Framework;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using System.Collections.Generic;

namespace Renderer.FrameGraph.Tests
{
    public static class LifetimeAssert
    {
        /// <summary>
        /// Walks the instruction stream and checks that every resource is begun once, ended once,
        /// and that every barrier and execution only touches resources that are currently alive.
        /// The back buffer belongs to the swap chain, so it is always alive.
        /// </summary>
        public static void ResourcesAreOnlyUsedWhileAlive(IReadOnlyList<IGraphInstruction> instructions)
        {
            var alive = new HashSet<IGraphResource>();
            var dead = new HashSet<IGraphResource>();

            bool IsAlive(IGraphResource resource) => resource is BackBufferResource || alive.Contains(resource);

            foreach (var instruction in instructions)
            {
                switch (instruction)
                {
                    case BeginResourceLifetimeInstruction begin:
                        Assert.That(dead, Does.Not.Contain(begin.Resource), $"{begin.Resource.Key.Description} was begun after it ended");
                        Assert.That(alive.Add(begin.Resource), Is.True, $"{begin.Resource.Key.Description} was begun twice");
                        break;
                    case EndResourceLifetimeInstruction end:
                        Assert.That(alive.Remove(end.Resource), Is.True, $"{end.Resource.Key.Description} was ended while not alive");
                        dead.Add(end.Resource);
                        break;
                    case BarrierInstruction barrier:
                        Assert.That(IsAlive(barrier.Resource), Is.True, $"Barrier on {barrier.Resource.Key.Description} outside its lifetime");
                        break;
                    case ExecuteOperationInstruction execute:
                        foreach (var access in execute.Operation.ResourceAccesses)
                        {
                            Assert.That(IsAlive(access.Resource), Is.True, $"{execute.Operation.Id} used {access.Resource.Key.Description} outside its lifetime");
                        }
                        break;
                    case PresentInstruction present:
                        Assert.That(IsAlive(present.Target), Is.True, "Presented a resource that is not alive");
                        break;
                }
            }

            Assert.That(alive, Is.Empty, "Every resource the graph creates must be ended by the end of the frame");
        }
    }
}
