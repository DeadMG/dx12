using System;
using System.Collections.Generic;
using System.Linq;
using Data.Mesh;
using Simulation;
using System.Numerics;
using System.Security.Cryptography;
using Util;
using static Renderer.Direct3D12.ScreenSizeRaytraceResources;

namespace Renderer.Direct3D12.Shaders
{
    internal class ObjectStep : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly uint maxRays;
        private readonly Raytrace.Hit.ObjectRadiance objectRadiance;
        private readonly RandomNumberGenerator rng;

        private readonly string objectHitGroup = "ObjectHitGroup";

        public ObjectStep(uint maxRays, Raytrace.Hit.ObjectRadiance objectRadiance)
        {
            this.maxRays = maxRays;
            this.objectRadiance = objectRadiance;
            this.rng = disposeTracker.Track(RandomNumberGenerator.Create());
        }

        public Vortice.Direct3D12.StateSubObject[] CreateStateObjects()
        {
            return [
                new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.HitGroupDescription
                {
                    Type = Vortice.Direct3D12.HitGroupType.Triangles,
                    HitGroupExport = objectHitGroup,
                    ClosestHitShaderImport = objectRadiance.Export,
                })
            ];
        }

        public void Dispose()
        {
            disposeTracker.Dispose();
        }

        public IEnumerable<Vortice.Direct3D12.RaytracingInstanceDescription> PrepareRaytracing(Camera camera, Volume volume, uint tlasIndex, FrameResources resources, ShaderBindingTable table, ResourcePool.ResourceLifetime<OutputTextureKey> outputTexture, ResourcePool.ResourceLifetime<DepthNormalDataTextureKey> depthNormal, ResourcePool.ResourceLifetime<AlbedoTextureKey> albedo)
        {
            var lights = volume.Units.Select(u => LightSource(u.Blueprint.Mesh, u.WorldMatrix, resources))
                .Concat(volume.Map.Objects.Select(o => LightSource(o.Geometry, o.WorldMatrix, resources)))
                .OfType<Shaders.Data.LightSource>()
                .Where(s => s.Power > 0)
                .ToArray();

            var lightBuffer = resources.TransferToUpload(lights);
            var lightIndex = resources.HeapAccumulator.AddStructuredBuffer(lightBuffer);

            var unitInstances = volume.Units
                .Select(u => new InstanceDescription
                {
                    BLAS = GetBLAS(u.Blueprint.Name, u.Blueprint.Mesh, resources),
                    HitGroup = PrepareMeshHitGroup(camera, table, lightIndex, tlasIndex, albedo, depthNormal, outputTexture, volume.Map.AmbientLightLevel, u.Blueprint.Mesh, resources),
                    Transform = u.WorldMatrix
                });

            var predefined = volume.Map.Objects
                .Select(o => new InstanceDescription
                {
                    BLAS = GetBLAS(o.Name, o.Geometry, resources),
                    HitGroup = PrepareMeshHitGroup(camera, table, lightIndex, tlasIndex, albedo, depthNormal, outputTexture, volume.Map.AmbientLightLevel, o.Geometry, resources),
                    Transform = o.WorldMatrix
                });

            return unitInstances
                .Concat(predefined)
                .Select(i => new Vortice.Direct3D12.RaytracingInstanceDescription
                {
                    AccelerationStructure = i.BLAS.GPUVirtualAddress,
                    InstanceID = new Vortice.UInt24(0),
                    Flags = Vortice.Direct3D12.RaytracingInstanceFlags.ForceOpaque,
                    Transform = i.Transform.AsAffine(),
                    InstanceMask = 0xFF,
                    InstanceContributionToHitGroupIndex = new Vortice.UInt24((uint)i.HitGroup)
                });
        }

        private int PrepareMeshHitGroup(Camera camera, ShaderBindingTable shaderTable, uint lightIndex, uint tlasIndex, ResourcePool.ResourceLifetime<AlbedoTextureKey> albedo, ResourcePool.ResourceLifetime<DepthNormalDataTextureKey> depthNormal, ResourcePool.ResourceLifetime<OutputTextureKey> output, float ambientLight, Mesh mesh, FrameResources resources)
        {
            var meshData = resources.Permanent.MeshResourceCache.Load(mesh, resources);

            var parameters = new Data.ObjectRadianceParameters
            {
                AmbientLight = ambientLight,
                MaxBounces = maxRays,
                Seed = rng.GetRandom<uint>(),
                LightsIndex = lightIndex,
                TLASIndex = tlasIndex,
                TrianglesIndex = resources.HeapAccumulator.AddStructuredBuffer(meshData.Triangles),
                AlbedoTextureIndex = resources.HeapAccumulator.AddUAV(albedo.Resource, albedo.Key.UAV),
                OutputTextureIndex = resources.HeapAccumulator.AddUAV(output.Resource, output.Key.UAV),
                DepthNormalDataTextureIndex = resources.HeapAccumulator.AddUAV(depthNormal.Resource, depthNormal.Key.UAV),
                CameraForwards = camera.TargetDirection,
            }.GetBytes();

            return shaderTable.AddHit(objectHitGroup, parameters);
        }

        private Shaders.Data.LightSource? LightSource(Mesh mesh, Matrix4x4 worldMatrix, FrameResources resources)
        {
            if (mesh.Lighting is SphericalLighting sphere) return SphereLightSource(sphere.EmissionStrength, worldMatrix);
                    
            return null;
        }

        private Shaders.Data.LightSource SphereLightSource(float emissionStrength, Matrix4x4 worldMatrix)
        {
            var size = Vector3.TransformNormal(new Vector3(1, 0, 0), worldMatrix).Length();
            var pos = Vector3.Transform(new Vector3(0, 0, 0), worldMatrix);
            return new Data.LightSource
            {
                Size = size,
                Position = pos,
                Power = emissionStrength,
            };
        }

        private BufferView GetBLAS(string name, Mesh mesh, FrameResources resources)
        {
            return resources.Permanent.MeshResourceCache.Load(mesh, resources).BLAS;
        }

        private struct InstanceDescription
        {
            public required BufferView BLAS { get; init; }
            public required Matrix4x4 Transform { get; init; }
            public required int HitGroup { get; init; }
        }
    }
}
