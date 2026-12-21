using Data.Space;
using NUnit.Framework;
using Renderer.FrameGraph;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Tests;
using Renderer.Scene.UI;
using Simulation;
using System.Numerics;
using static Renderer.FrameGraph.Tests.InstructionText;

namespace Renderer.Scene.Tests
{
    /// <summary>
    /// End-to-end checks of the instruction streams for the graphs the renderer actually builds.
    /// </summary>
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

        private static Graph Build(RaytracePass? raytracePass, DrawUIPass? drawUIPass) =>
            new FrameGraphCalculator().GetFrameGraph(new FramePasses { Raytrace = raytracePass, DrawUI = drawUIPass });

        [Test]
        public void NoPasses_ClearsAndPresents()
        {
            var instructions = new FrameGraphAnalyzer().Analyze(Build(null, null)).Instructions;

            Assert.That(Describe(instructions), Is.EqualTo(new[]
            {
                "Begin Back buffer texture as RenderTarget",
                "Execute Clear backbuffer",
                "Barrier Back buffer texture: RenderTarget[RenderTarget] -> Present[Present]",
                "Present Back buffer texture",
                "End Back buffer texture",
            }));
        }

        [Test]
        public void UIOnly_ClearsThenDrawsUI()
        {
            var instructions = new FrameGraphAnalyzer().Analyze(Build(null, drawUI)).Instructions;

            Assert.That(Describe(instructions), Is.EqualTo(new[]
            {
                "Begin Back buffer texture as RenderTarget",
                "Execute Clear backbuffer",
                "Barrier Back buffer texture: RenderTarget[RenderTarget] -> RenderTarget[RenderTarget]",
                "Execute Raster UI",
                "Barrier Back buffer texture: RenderTarget[RenderTarget] -> Present[Present]",
                "Present Back buffer texture",
                "End Back buffer texture",
            }));
        }

        [Test]
        public void RaytraceOnly_CopiesRaytraceOutputToBackBuffer()
        {
            var instructions = new FrameGraphAnalyzer().Analyze(Build(raytrace, null)).Instructions;

            Assert.That(Describe(instructions), Is.EqualTo(new[]
            {
                "Begin TLAS as RaytracingAccelerationStructure",
                "Execute Build main TLAS",
                "Barrier TLAS: RaytracingAccelerationStructure[BuildAS] -> RaytracingAccelerationStructure[Raytrace]",
                "Begin Raytrace colour as UnorderedAccessView",
                "Begin Depth normal as UnorderedAccessView",
                "Begin Raytrace albedo as UnorderedAccessView",
                "Execute Raytrace objects",
                "End TLAS",
                "End Depth normal",
                "End Raytrace albedo",
                "Begin Back buffer texture as CopyDestination",
                "Barrier Raytrace colour: UnorderedAccessView[Raytrace] -> CopySource[Copy]",
                "Execute Copy raytrace output",
                "End Raytrace colour",
                "Barrier Back buffer texture: CopyDestination[Copy] -> Present[Present]",
                "Present Back buffer texture",
                "End Back buffer texture",
            }));
        }

        [Test]
        public void RaytraceAndUI_DrawsUIOverCopiedRaytraceOutput()
        {
            var instructions = new FrameGraphAnalyzer().Analyze(Build(raytrace, drawUI)).Instructions;

            Assert.That(Describe(instructions), Is.EqualTo(new[]
            {
                "Begin TLAS as RaytracingAccelerationStructure",
                "Execute Build main TLAS",
                "Barrier TLAS: RaytracingAccelerationStructure[BuildAS] -> RaytracingAccelerationStructure[Raytrace]",
                "Begin Raytrace colour as UnorderedAccessView",
                "Begin Depth normal as UnorderedAccessView",
                "Begin Raytrace albedo as UnorderedAccessView",
                "Execute Raytrace objects",
                "End TLAS",
                "End Depth normal",
                "End Raytrace albedo",
                "Begin Back buffer texture as CopyDestination",
                "Barrier Raytrace colour: UnorderedAccessView[Raytrace] -> CopySource[Copy]",
                "Execute Copy raytrace output",
                "End Raytrace colour",
                "Barrier Back buffer texture: CopyDestination[Copy] -> RenderTarget[RenderTarget]",
                "Execute Raster UI",
                "Barrier Back buffer texture: RenderTarget[RenderTarget] -> Present[Present]",
                "Present Back buffer texture",
                "End Back buffer texture",
            }));
        }

        [TestCase(false, false)]
        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void EveryResourceIsOnlyUsedWhileAlive(bool withRaytrace, bool withUI)
        {
            var instructions = new FrameGraphAnalyzer().Analyze(Build(withRaytrace ? raytrace : null, withUI ? drawUI : null)).Instructions;

            LifetimeAssert.ResourcesAreOnlyUsedWhileAlive(instructions);
        }

        private class NullDrawer : IUIDrawer
        {
            public void Render(IDraw draw) { }
        }
    }
}
