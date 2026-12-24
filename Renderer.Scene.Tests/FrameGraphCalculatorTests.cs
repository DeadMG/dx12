using Data.Space;
using NUnit.Framework;
using Renderer.FrameGraph;
using Renderer.Scene.UI;
using Simulation;
using System.Numerics;

namespace Renderer.Scene.Tests
{
    [TestFixture]
    public class FrameGraphCalculatorTests
    {
        private static readonly RaytracePass raytrace = new RaytracePass
        {
            // The graph never looks inside these; they are passed through to the operations.
            Volume = new Volume { Map = null! },
            Camera = new Camera(new CameraData(new ScreenSize(1920, 1080), Vector3.Zero, Quaternion.Identity, 90)),
        };

        private static readonly DrawUIPass drawUI = new DrawUIPass { Drawer = new NullDrawer() };

        // The analyzer throws if the graph isn't valid, such as when a resource is read before it is written
        // or nothing writes the back buffer. What it emits for a valid graph is covered by its own tests.
        [Test]
        public void EveryCombinationOfPasses_ProducesAValidGraph([Values] bool withRaytrace, [Values] bool withUI)
        {
            var graph = new FrameGraphCalculator().GetFrameGraph(new FramePasses
            {
                Raytrace = withRaytrace ? raytrace : null,
                DrawUI = withUI ? drawUI : null,
            });

            Assert.That(() => new FrameGraphAnalyzer().Analyze(graph), Throws.Nothing);
        }

        private class NullDrawer : IUIDrawer
        {
            public void Render(IDraw draw) { }
        }
    }
}
