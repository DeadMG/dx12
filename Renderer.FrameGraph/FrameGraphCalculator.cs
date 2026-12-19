using Data.Space;
using Platform.Contracts;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Definitions.Operations;

namespace Renderer.FrameGraph
{
    public class FrameGraphCalculator
    {
        private readonly GraphResourceKey tlasKey = new GraphResourceKey { Description = "TLAS", Key = Guid.NewGuid() };
        private readonly GraphResourceKey albedoKey = new GraphResourceKey { Description = "Raytrace albedo", Key = Guid.NewGuid() };
        private readonly GraphResourceKey raytraceColourKey = new GraphResourceKey { Description = "Raytrace colour", Key = Guid.NewGuid() };
        private readonly GraphResourceKey depthNormalKey = new GraphResourceKey { Description = "Depth normal", Key = Guid.NewGuid() };
        private readonly GraphResourceKey accumulatorKey = new GraphResourceKey { Description = "Accumulator texture", Key = Guid.NewGuid() };

        public PresentOperation GetFrameGraph(ScreenSize screenSize, TextureFormat backBufferFormat, FramePasses passes)
        {
            var accumulator = new GraphResource { Key = accumulatorKey, Type = new BackBufferCompatibleResourceType { } };

            var presentDependencies = new List<IGraphOperation>();

            if (passes.Raytrace != null)
            {
                presentDependencies.Add(RaytracePass(screenSize, accumulator, passes.Raytrace));
            }

            if (passes.DrawUI != null)
            {
                presentDependencies.Add(DrawUIPass(screenSize, accumulator, presentDependencies, passes.DrawUI));
            }

            return new PresentOperation { SourceTexture = accumulator, Dependencies = presentDependencies.ToArray() };
        }

        private IGraphOperation RaytracePass(ScreenSize screenSize, IGraphResource target, RaytracePass pass)
        {
            var tlas = new PrepareTLASOperation
            {
                TLAS = new GraphResource { Type = new ASGraphResourceType { }, Key = tlasKey },
                Dependencies = [],
            };

            var raytrace = new RaytraceOperation
            {
                TLAS = tlas.TLAS,
                OutputAlbedo = new GraphResource { Type = new UAVGraphResourceType { Height = screenSize.Height, Width = screenSize.Width, Format = TextureFormat.A8B8G8R8_UNorm }, Key = albedoKey },
                OutputColour = new GraphResource { Type = new UAVGraphResourceType { Height = screenSize.Height, Width = screenSize.Width, Format = TextureFormat.A8B8G8R8_UNorm }, Key = raytraceColourKey },
                OutputDepthNormal = new GraphResource { Type = new UAVGraphResourceType { Height = screenSize.Height, Width = screenSize.Width, Format = TextureFormat.R32G32_Uint }, Key = depthNormalKey },
                Dependencies = [tlas],
            };

            return new CopyOperation { Dependencies = [raytrace], Source = raytrace.OutputColour, Dest = target };
        }

        private IGraphOperation DrawUIPass(ScreenSize screenSize, IGraphResource target, IEnumerable<IGraphOperation> existingDependencies, DrawUIPass pass)
        {
            return new RasterOperation
            {
                RenderTarget = target,
                Dependencies = existingDependencies.ToArray(),
            };
        }
    }
}
