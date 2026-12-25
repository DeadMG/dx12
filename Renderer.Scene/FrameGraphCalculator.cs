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
        private readonly static GraphResourceKey motionVectorsKey = new GraphResourceKey { Description = "Motion vectors", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey specularAlbedoKey = new GraphResourceKey { Description = "Specular albedo", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey specularHitDistanceKey = new GraphResourceKey { Description = "Specular hit distance", Id = Guid.NewGuid() };
        private readonly static GraphResourceKey denoisedColourKey = new GraphResourceKey { Description = "Denoised colour", Id = Guid.NewGuid() };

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
            var raytrace = new RaytraceOperation
            {
                Volume = pass.Volume,
                Camera = pass.Camera,
                OutputAlbedo = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = albedoKey },
                OutputColour = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = raytraceColourKey },
                OutputDepth = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R32_F }, Key = depthKey },
                OutputNormalRoughness = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = normalRoughnessKey },
                OutputMotionVectors = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16_F }, Key = motionVectorsKey },
                OutputSpecularAlbedo = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = specularAlbedoKey },
                OutputSpecularHitDistance = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R32_F }, Key = specularHitDistanceKey },
                Id = "Raytrace objects",
            };

            var denoise = new DenoiseOperation
            {
                Colour = raytrace.OutputColour,
                Depth = raytrace.OutputDepth,
                NormalRoughness = raytrace.OutputNormalRoughness,
                Albedo = raytrace.OutputAlbedo,
                MotionVectors = raytrace.OutputMotionVectors,
                SpecularAlbedo = raytrace.OutputSpecularAlbedo,
                SpecularHitDistance = raytrace.OutputSpecularHitDistance,
                Output = new GraphResource { Type = new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.R16G16B16A16_F }, Key = denoisedColourKey },
            };

            var tonemap = new TonemapOperation
            {
                Source = denoise.Output,
                Destination = target
            };

            return [raytrace, denoise, tonemap];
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
