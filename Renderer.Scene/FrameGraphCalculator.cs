using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Definitions.Operations;
using Renderer.Scene.Operations;
using System;
using System.Collections.Generic;

namespace Renderer.Scene
{
    public class FrameGraphCalculator
    {
        private readonly static GraphResourceKey albedoKey = new GraphResourceKey { Description = "Raytrace albedo", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey raytraceColourKey = new GraphResourceKey { Description = "Raytrace colour", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey depthKey = new GraphResourceKey { Description = "Depth", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey normalRoughnessKey = new GraphResourceKey { Description = "R16G16B16 Normal A16 Roughness", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey tonemapKey = new GraphResourceKey { Description = "Tonemap temp texture", Id = Guid.NewGuid() };

        public FrameGraphDefinition GetFrameGraph(FramePasses passes)
        {
            var backBuffer = new BackBufferResource();

            var presentDependencies = new List<IGraphOperation>();

            if (passes.Raytrace != null)
            {
                presentDependencies.AddRange(RaytracePass(backBuffer, passes.Raytrace));
            } 
            else
            {
                presentDependencies.Add(new ClearOperation { Id = "Clear backbuffer", Target = backBuffer, ClearColour = new Data.Space.SRGBA { A = 1, G = 0, B = 0, R = 0 } });
            }

            if (passes.DrawUI != null)
            {
                presentDependencies.Add(DrawUIPass(backBuffer, passes.DrawUI));
            }

            return new FrameGraphDefinition
            {
                Operations = presentDependencies.ToArray(),
                Output = backBuffer,
            };
        }

        private IEnumerable<IGraphOperation> RaytracePass(IGraphResource target, RaytracePass pass)
        {
            var tonemapTarget = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.BackBufferFormat }, Key = tonemapKey };

            var raytrace = new RaytraceOperation
            {
                Volume = pass.Volume,
                Camera = pass.Camera,
                OutputAlbedo = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = albedoKey },
                OutputColour = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = raytraceColourKey },
                OutputDepth = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R32_F }, Key = depthKey },
                OutputNormalRoughness = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = normalRoughnessKey },
                Id = "Raytrace objects",
            };

            var tonemap = new TonemapOperation 
            {
                Source = raytrace.OutputColour,
                Destination = tonemapTarget
            };

            var copy = new CopyOperation { Source = tonemapTarget, Destination = target, Id = "Copy raytrace output" };

            return [raytrace, tonemap, copy];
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
