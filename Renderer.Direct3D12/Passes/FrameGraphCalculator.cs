using Platform.Contracts;
using Renderer.Direct3D12.Passes.Operations;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Definitions.Operations;
using System.Numerics;

namespace Renderer.Direct3D12.Passes
{
    /// <summary>
    /// Translates the game-facing <see cref="FramePasses"/> into a backend-neutral <see cref="Graph"/>.
    /// Lives here, not in Renderer.FrameGraph, so the graph library never sees game types; the concrete operations
    /// carry the payload (camera, volume, UI drawer) the executor needs to record each one.
    /// </summary>
    public class FrameGraphCalculator
    {
        private readonly GraphResourceKey tlasKey = new GraphResourceKey { Description = "TLAS", Key = Guid.NewGuid() };
        private readonly GraphResourceKey albedoKey = new GraphResourceKey { Description = "Raytrace albedo", Key = Guid.NewGuid() };
        private readonly GraphResourceKey raytraceColourKey = new GraphResourceKey { Description = "Raytrace colour", Key = Guid.NewGuid() };
        private readonly GraphResourceKey depthNormalKey = new GraphResourceKey { Description = "Depth normal", Key = Guid.NewGuid() };
        private readonly GraphResourceKey accumulatorKey = new GraphResourceKey { Description = "Accumulator texture", Key = Guid.NewGuid() };

        public Graph GetFrameGraph(FramePasses passes)
        {
            var accumulator = new GraphResource { Key = accumulatorKey, Type = new TextureResourceType { Format = TextureFormat.BackBufferFormat, Dimensions = new BackBufferDimension() } };

            var operations = new List<IGraphOperation>();

            if (passes.Raytrace != null)
            {
                operations.AddRange(RaytracePass(accumulator, passes.Raytrace));
            }
            else
            {
                operations.Add(new ClearOperation { Target = accumulator, ClearColour = new Vector4(0, 0, 0, 1) });
            }

            if (passes.DrawUI != null)
            {
                operations.Add(DrawUIPass(accumulator, passes.DrawUI));
            }

            return new Graph
            {
                Operations = operations.ToArray(),
                Output = accumulator,
            };
        }

        private IEnumerable<IGraphOperation> RaytracePass(IGraphResource target, RaytracePass pass)
        {
            var tlas = new PrepareTLASOperation
            {
                Volume = pass.Volume,
                TLAS = new GraphResource { Type = new ASGraphResourceType { }, Key = tlasKey },
            };

            var raytrace = new RaytraceOperation
            {
                Volume = pass.Volume,
                Camera = pass.Camera,
                TLAS = tlas.TLAS,
                OutputAlbedo = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R8G8B8A8_UNorm }, Key = albedoKey },
                OutputColour = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.BackBufferFormat }, Key = raytraceColourKey },
                OutputDepthNormal = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R32G32_Uint }, Key = depthNormalKey },
            };

            var copy = new CopyOperation { Source = raytrace.OutputColour, Destination = target };

            return [tlas, raytrace, copy];
        }

        private IGraphOperation DrawUIPass(IGraphResource target, DrawUIPass pass)
        {
            return new DrawUIOperation
            {
                Drawer = pass.Drawer,
                RenderTarget = target,
            };
        }
    }
}
