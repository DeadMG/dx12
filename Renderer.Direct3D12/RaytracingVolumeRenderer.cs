using System;
using System.Linq;
using System.Numerics;
using Data.Space;
using Simulation;
using Simulation.Physics;
using Util;
using static Renderer.Direct3D12.ScreenSizeRaytraceResources;

namespace Renderer.Direct3D12
{
    internal class RaytracingVolumeRenderer : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private const int maxRays = 3;

        private readonly Vortice.Direct3D12.ID3D12RootSignature emptyGlobalSignature;
        private readonly Vortice.Direct3D12.ID3D12StateObject state;
        private readonly StateObjectProperties stateObjectProperties;

        private readonly Shaders.Raytrace.Hit.ObjectRadiance objectRadiance;
        private readonly Shaders.Raytrace.Hit.SphereIntersection sphereIntersection;
        private readonly Shaders.Raytrace.Hit.SphereRadiance sphereRadiance;
        private readonly Shaders.Raytrace.RayGen.Camera cameraShader;
        private readonly Shaders.Raytrace.Miss.RadianceMiss radianceMiss;

        private readonly Shaders.ObjectStep objectStep;
        private readonly ScreenSizeDependent<ScreenSizeRaytraceResources> screenRaytraceResources;

        private int frameCount = 0;
        private Camera previousCamera = null;

        public RaytracingVolumeRenderer(PermanentResources permanentResources, ScreenSize screenSize, Vortice.DXGI.Format renderTargetFormat)
        {
            objectRadiance = disposeTracker.Track(new Shaders.Raytrace.Hit.ObjectRadiance(permanentResources.Device));
            sphereIntersection = disposeTracker.Track(new Shaders.Raytrace.Hit.SphereIntersection(permanentResources.Device));
            sphereRadiance = disposeTracker.Track(new Shaders.Raytrace.Hit.SphereRadiance(permanentResources.Device));
            cameraShader = disposeTracker.Track(new Shaders.Raytrace.RayGen.Camera(permanentResources.Device));
            radianceMiss = disposeTracker.Track(new Shaders.Raytrace.Miss.RadianceMiss(permanentResources.Device));

            objectStep = disposeTracker.Track(new Shaders.ObjectStep(maxRays, objectRadiance, sphereRadiance, sphereIntersection));

            emptyGlobalSignature = disposeTracker.Track(permanentResources.Device.CreateRootSignature(new Vortice.Direct3D12.RootSignatureDescription1(Vortice.Direct3D12.RootSignatureFlags.ConstantBufferViewShaderResourceViewUnorderedAccessViewHeapDirectlyIndexed))).Name("Empty global signature");

            var shaderConfigSubobject = new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.RaytracingShaderConfig { MaxAttributeSizeInBytes = 8, MaxPayloadSizeInBytes = 4 });
            var globalSignatureSubobject = new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.GlobalRootSignature(emptyGlobalSignature));

            Vortice.Direct3D12.StateSubObject[] fixedSubobjects = [
                globalSignatureSubobject,
                shaderConfigSubobject,
                new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.RaytracingPipelineConfig(maxRays))
            ];

            state = disposeTracker.Track(permanentResources.Device.CreateStateObject(new Vortice.Direct3D12.StateObjectDescription(Vortice.Direct3D12.StateObjectType.RaytracingPipeline,
                RaytracingShaders.SelectMany(s => s.CreateStateObjects())
                    .Concat(fixedSubobjects)
                    .Concat(objectStep.CreateStateObjects())
                    .ToArray()))
                .Name("Raytrace state object"));

            stateObjectProperties = disposeTracker.Track(new StateObjectProperties(state));
            screenRaytraceResources = disposeTracker.Track(new ScreenSizeDependent<ScreenSizeRaytraceResources>(screenSize, size => new ScreenSizeRaytraceResources(permanentResources.Device, size, renderTargetFormat)));
        }

        private Shaders.ILibrary[] RaytracingShaders => [objectRadiance, sphereIntersection, sphereRadiance, radianceMiss, cameraShader];

        public void Render(FrameResources resources, Vortice.Direct3D12.ID3D12Resource renderTarget, Volume volume, Camera camera)
        {
            if (volume == null) return;

            var frameData = screenRaytraceResources.GetFor(camera.ScreenSize);
            var shaderTable = new ShaderBindingTable(stateObjectProperties);
            var commandList = resources.Permanent.CommandList;

            using (var albedoLease = frameData.ResourcePool.LeaseResource(frameData.AlbedoKey, $"Frame {frameCount} albedo texture"))
            using (var depthNormalLease = frameData.ResourcePool.LeaseResource(frameData.DepthNormalTextureKey, $"Frame {frameCount} depth/normal buffer"))
            using (var outputTextureLease = frameData.ResourcePool.LeaseResource(frameData.FrameTextureKey, $"Frame {frameCount} raytrace output texture"))
            {
                var tlasReservation = resources.HeapAccumulator.ReserveRaytracingStructure();
                
                AddRayGen(shaderTable, camera, tlasReservation.Offset);
                AddMissShader(volume, camera, shaderTable, outputTextureLease, depthNormalLease, albedoLease, resources);
                var instanceDescriptions = objectStep.PrepareRaytracing(camera, volume, tlasReservation.Offset, resources, shaderTable, outputTextureLease, depthNormalLease, albedoLease).ToArray();
                
                tlasReservation.Commit(CreateTLAS(resources, instanceDescriptions));
                
                commandList.SetDescriptorHeaps(resources.HeapAccumulator.GetHeaps());
                commandList.SetComputeRootSignature(emptyGlobalSignature);
                commandList.SetPipelineState1(state);
                
                var dispatchDesc = shaderTable.Create(resources);
                dispatchDesc.Depth = 1;
                dispatchDesc.Width = camera.ScreenSize.Width;
                dispatchDesc.Height = camera.ScreenSize.Height;
                commandList.DispatchRays(dispatchDesc);
                
                CopyToRenderTarget(commandList, outputTextureLease, renderTarget);
            }

            frameCount++;
            previousCamera = camera;
        }

        private static void CopyToRenderTarget(Vortice.Direct3D12.ID3D12GraphicsCommandList7 commandList, ResourcePool.ResourceLifetime<OutputTextureKey> output, Vortice.Direct3D12.ID3D12Resource renderTarget)
        {
            commandList.Barrier(new Vortice.Direct3D12.BarrierGroup([
                new Vortice.Direct3D12.TextureBarrier {
                    Resource = output.Resource,
                    SyncBefore = Vortice.Direct3D12.BarrierSync.Raytracing,
                    SyncAfter = Vortice.Direct3D12.BarrierSync.Copy,
                    AccessBefore = Vortice.Direct3D12.BarrierAccess.UnorderedAccess,
                    AccessAfter = Vortice.Direct3D12.BarrierAccess.CopySource,
                    LayoutBefore = Vortice.Direct3D12.BarrierLayout.UnorderedAccess,
                    LayoutAfter = Vortice.Direct3D12.BarrierLayout.CopySource,
                }
            ]));

            commandList.CopyResource(renderTarget, output.Resource);

            // The pool hands the texture out again in the layout it was created with.
            commandList.Barrier(new Vortice.Direct3D12.BarrierGroup([
                new Vortice.Direct3D12.TextureBarrier {
                    Resource = output.Resource,
                    SyncBefore = Vortice.Direct3D12.BarrierSync.Copy,
                    SyncAfter = Vortice.Direct3D12.BarrierSync.Raytracing,
                    AccessBefore = Vortice.Direct3D12.BarrierAccess.CopySource,
                    AccessAfter = Vortice.Direct3D12.BarrierAccess.UnorderedAccess,
                    LayoutBefore = Vortice.Direct3D12.BarrierLayout.CopySource,
                    LayoutAfter = Vortice.Direct3D12.BarrierLayout.UnorderedAccess,
                }
            ]));
        }

        private void AddRayGen(ShaderBindingTable shaderTable, Camera camera, uint tlas)
        {
            var frustum = Frustum.FromScreen(new ScreenRectangle { Start = new ScreenPosition(0, 0), End = new ScreenPosition((int)camera.ScreenSize.Width, (int)camera.ScreenSize.Height) }, camera.ScreenSize, camera.InverseViewProjection);

            shaderTable.AddRayGeneration(cameraShader.Export, new Shaders.Data.CameraMatrices
            {
                WorldBottomLeft = frustum.Points[0],
                WorldTopLeft = frustum.Points[1],
                WorldTopRight = frustum.Points[2],
                Origin = camera.Position,
                SceneBVHIndex = tlas,
                MaxDepth = camera.FarPlane,
                Jitter = Jitter(),
            }.GetBytes());
        }

        private void AddMissShader(Volume volume, Camera camera, ShaderBindingTable shaderTable, ResourcePool.ResourceLifetime<OutputTextureKey> outputTexture, ResourcePool.ResourceLifetime<DepthNormalDataTextureKey> depthNormal, ResourcePool.ResourceLifetime<AlbedoTextureKey> albedo, FrameResources resources)
        {
            var mapData = resources.Permanent.MapResourceCache.Get(volume.Map, resources);

            var parameters = new Shaders.Data.StarfieldParameters
            {
                AlbedoTextureIndex = resources.HeapAccumulator.AddUAV(albedo.Resource, albedo.Key.UAV),
                OutputTextureIndex = resources.HeapAccumulator.AddUAV(outputTexture.Resource, outputTexture.Key.UAV),
                NoiseScale = volume.Map.StarfieldNoiseScale,
                NoiseCutoff = volume.Map.StarfieldNoiseCutoff,
                TemperatureScale = volume.Map.StarfieldTemperatureScale,
                StarCategories = (uint)volume.Map.StarCategories.Length,
                Seed = mapData.Seed,
                AmbientLight = volume.Map.AmbientLightLevel,
                CategoryIndex = resources.HeapAccumulator.AddStructuredBuffer(mapData.Categories),
                DepthNormalDataTextureIndex = resources.HeapAccumulator.AddUAV(depthNormal.Resource, depthNormal.Key.UAV),
                MaxDepth = camera.FarPlane,
            };

            shaderTable.AddMiss(radianceMiss.Export, parameters.GetBytes());
        }

        private BufferView CreateTLAS(FrameResources frameResources, Vortice.Direct3D12.RaytracingInstanceDescription[] descriptions)
        {
            return frameResources.BuildAS(frameResources.FrameTLASPool, new Vortice.Direct3D12.BuildRaytracingAccelerationStructureInputs
            {
                DescriptorsCount = (uint)descriptions.Length,
                Flags = Vortice.Direct3D12.RaytracingAccelerationStructureBuildFlags.PreferFastTrace,
                Layout = Vortice.Direct3D12.ElementsLayout.Array,
                Type = Vortice.Direct3D12.RaytracingAccelerationStructureType.TopLevel,
                InstanceDescriptions = frameResources.TransferToUnorderedAccess(descriptions).GPUVirtualAddress,
            });
        }

        private Vector2 Jitter()
        {
            // per frame:
            int i = (frameCount % 8) + 1;   // start at 1, since index 0 gives (0,0)
            return new Vector2(Halton(i, 2) - 0.5f, Halton(i, 3) - 0.5f);
        }

        static float Halton(int index, int b)
        {
            float f = 1, r = 0;
            while (index > 0) { f /= b; r += f * (index % b); index /= b; }
            return r;
        }

        public void Dispose()
        {
            disposeTracker.Dispose();
        }
    }
}
