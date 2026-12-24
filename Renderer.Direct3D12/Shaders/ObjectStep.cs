using System;
using System.Collections.Generic;
using System.Linq;
using Data.Mesh;
using Simulation;
using System.Numerics;
using System.Security.Cryptography;
using Util;

namespace Renderer.Direct3D12.Shaders
{
    internal class ObjectStep : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly uint maxRays;
        private readonly Raytrace.Hit.ObjectRadiance objectRadiance;
        private readonly RandomNumberGenerator rng;
        private readonly MeshResourceCache meshResourceCache;

        private readonly string objectHitGroup = "ObjectHitGroup";

        public ObjectStep(MeshResourceCache meshResourceCache, uint maxRays, Raytrace.Hit.ObjectRadiance objectRadiance)
        {
            this.meshResourceCache = meshResourceCache;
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

        public IEnumerable<Vortice.Direct3D12.RaytracingInstanceDescription> PrepareRaytracing(Camera camera, Volume volume, Camera previousCamera, Volume previousVolume, uint tlasIndex, FrameResources resources, ShaderBindingTable table, RaytraceOutputs outputs)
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
                    HitGroup = PrepareMeshHitGroup(camera, previousCamera, u.WorldMatrix, PreviousWorldMatrix(u, previousVolume), table, lightIndex, tlasIndex, outputs, volume.Map.AmbientLightLevel, u.Blueprint.Mesh, resources),
                    Transform = u.WorldMatrix
                });

            var predefined = volume.Map.Objects
                .Select(o => new InstanceDescription
                {
                    BLAS = GetBLAS(o.Name, o.Geometry, resources),
                    HitGroup = PrepareMeshHitGroup(camera, previousCamera, o.WorldMatrix, o.WorldMatrix, table, lightIndex, tlasIndex, outputs, volume.Map.AmbientLightLevel, o.Geometry, resources),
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

        // A unit that wasn't there last frame is treated as if it hasn't moved.
        private static Matrix4x4 PreviousWorldMatrix(Unit unit, Volume previousVolume)
        {
            return (previousVolume.Find([unit.Id]).FirstOrDefault() ?? unit).WorldMatrix;
        }

        private int PrepareMeshHitGroup(Camera camera, Camera previousCamera, Matrix4x4 worldMatrix, Matrix4x4 previousWorldMatrix, ShaderBindingTable shaderTable, uint lightIndex, uint tlasIndex, RaytraceOutputs outputs, float ambientLight, Mesh mesh, FrameResources resources)
        {
            var meshData = meshResourceCache.Load(mesh, resources);

            var parameters = new Data.ObjectRadianceParameters
            {
                AmbientLight = ambientLight,
                MaxBounces = maxRays,
                Seed = rng.GetRandom<uint>(),
                LightsIndex = lightIndex,
                TLASIndex = tlasIndex,
                TrianglesIndex = resources.HeapAccumulator.AddStructuredBuffer(meshData.Triangles),
                AlbedoTextureIndex = outputs.AlbedoIndex,
                OutputTextureIndex = outputs.ColourIndex,
                DepthTextureIndex = outputs.DepthIndex,
                NormalRoughnessTextureIndex = outputs.NormalRoughnessIndex,
                MotionVectorsTextureIndex = outputs.MotionVectorsIndex,
                SpecularAlbedoTextureIndex = outputs.SpecularAlbedoIndex,
                SpecularHitDistanceTextureIndex = outputs.SpecularHitDistanceIndex,
                CameraForwards = camera.TargetDirection,
                ObjectToClip = worldMatrix * camera.ViewProjection,
                PreviousObjectToClip = previousWorldMatrix * previousCamera.ViewProjection,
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
            return meshResourceCache.Load(mesh, resources).BLAS;
        }

        private struct InstanceDescription
        {
            public required BufferView BLAS { get; init; }
            public required Matrix4x4 Transform { get; init; }
            public required int HitGroup { get; init; }
        }
    }
}
