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
