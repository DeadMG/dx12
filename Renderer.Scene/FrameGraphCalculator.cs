using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Definitions.Operations;
using Renderer.Scene.Operations;
using System;
using System.Collections.Generic;

namespace Renderer.Scene
{
    public class FrameGraphCalculator
    {
        private readonly static GraphResourceKey tlasKey = new GraphResourceKey { Description = "TLAS", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey albedoKey = new GraphResourceKey { Description = "Raytrace albedo", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey raytraceColourKey = new GraphResourceKey { Description = "Raytrace colour", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey depthNormalKey = new GraphResourceKey { Description = "Depth normal", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey backBufferKey = new GraphResourceKey { Description = "Back buffer texture", Id = Guid.NewGuid() };

        public Graph GetFrameGraph(FramePasses passes)
        {
            var backBuffer = new GraphResource { Key = backBufferKey, Type = new TextureResourceType { Format = TextureFormat.BackBufferFormat, Dimensions = new BackBufferDimension() } };

            var presentDependencies = new List<IGraphOperation>();

            if (passes.Raytrace != null)
            {
                presentDependencies.AddRange(RaytracePass(backBuffer, passes.Raytrace));
            } 
            else
            {
                presentDependencies.Add(new ClearOperation { Id = "Clear backbuffer", Target = backBuffer, ClearColour = new Data.Space.RGBA { A = 1, G = 0, B = 0, R = 0 } });
            }

            if (passes.DrawUI != null)
            {
                presentDependencies.Add(DrawUIPass(backBuffer, passes.DrawUI));
            }

            return new Graph
            {
                Operations = presentDependencies.ToArray(),
                Output = backBuffer,
            };
        }

        private IEnumerable<IGraphOperation> RaytracePass(IGraphResource target, RaytracePass pass)
        {
            var tlas = new PrepareTLASOperation
            {
                TLAS = new GraphResource { Type = new ASGraphResourceType { }, Key = tlasKey },
                Id = "Build main TLAS",
                Volume = pass.Volume,
                Camera = pass.Camera,
            };

            var raytrace = new RaytraceOperation
            {
                TLAS = tlas.TLAS,
                OutputAlbedo = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R8G8B8A8_UNorm }, Key = albedoKey },
                OutputColour = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.BackBufferFormat }, Key = raytraceColourKey },
                OutputDepthNormal = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R32G32_Uint }, Key = depthNormalKey },
                Id = "Raytrace objects",
            };

            var copy = new CopyOperation { Source = raytrace.OutputColour, Destination = target, Id = "Copy raytrace output" };

            return [tlas, raytrace, copy];
        }

        private IGraphOperation DrawUIPass(IGraphResource target, DrawUIPass pass)
        {
            return new RasterOperation
            {
                RenderTarget = target,
                Drawer = pass.Drawer,
                Id = "Raster UI",
            };
        }
    }
}
