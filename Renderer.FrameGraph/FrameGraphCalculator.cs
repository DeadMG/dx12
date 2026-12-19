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

        public Graph GetFrameGraph(FramePasses passes)
        {
            var accumulator = new GraphResource { Key = accumulatorKey, Type = new RenderTargetResourceType { Format = TextureFormat.BackBufferFormat, Dimensions = new BackBufferDimension() } };

            var presentDependencies = new List<IGraphOperation>();

            if (passes.Raytrace != null)
            {
                presentDependencies.AddRange(RaytracePass(accumulator, passes.Raytrace));
            }

            if (passes.DrawUI != null)
            {
                presentDependencies.Add(DrawUIPass(accumulator, passes.DrawUI));
            }

            return new Graph
            {
                Operations = presentDependencies.ToArray(),
                Output = accumulator,
            };
        }

        private IEnumerable<IGraphOperation> RaytracePass(IGraphResource target, RaytracePass pass)
        {
            var tlas = new PrepareTLASOperation
            {
                TLAS = new GraphResource { Type = new ASGraphResourceType { }, Key = tlasKey },
            };

            var raytrace = new RaytraceOperation
            {
                TLAS = tlas.TLAS,
                OutputAlbedo = new GraphResource { Type = new UAVGraphResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.B8G8R8A8_UNorm }, Key = albedoKey },
                OutputColour = new GraphResource { Type = new UAVGraphResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.BackBufferFormat }, Key = raytraceColourKey },
                OutputDepthNormal = new GraphResource { Type = new UAVGraphResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R32G32_Uint }, Key = depthNormalKey },
            };

            var copy = new CopyOperation { Source = raytrace.OutputColour, Destination = target };

            return [tlas, raytrace, copy];
        }

        private IGraphOperation DrawUIPass(IGraphResource target, DrawUIPass pass)
        {
            return new RasterOperation
            {
                RenderTarget = target
            };
        }
    }
}
