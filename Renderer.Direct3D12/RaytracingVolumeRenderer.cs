using System;
using System.Linq;
using System.Numerics;
using Data.Space;
using Renderer.Direct3D12.Graph;
using Renderer.Scene.Operations;
using Simulation;
using Simulation.Physics;
using Util;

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
        private readonly Shaders.Raytrace.RayGen.Camera cameraShader;
        private readonly Shaders.Raytrace.Miss.RadianceMiss radianceMiss;

        private readonly Shaders.ObjectStep objectStep;

        private int frameCount = 0;
        private Camera? previousCamera = null;

        public RaytracingVolumeRenderer(PermanentResources permanentResources, ScreenSize screenSize, Vortice.DXGI.Format renderTargetFormat)
        {
            objectRadiance = disposeTracker.Track(new Shaders.Raytrace.Hit.ObjectRadiance(permanentResources.Device));
            cameraShader = disposeTracker.Track(new Shaders.Raytrace.RayGen.Camera(permanentResources.Device));
            radianceMiss = disposeTracker.Track(new Shaders.Raytrace.Miss.RadianceMiss(permanentResources.Device));

            objectStep = disposeTracker.Track(new Shaders.ObjectStep(maxRays, objectRadiance));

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
        }

        private Shaders.ILibrary[] RaytracingShaders => [objectRadiance, radianceMiss, cameraShader];

        public void Render(GraphExecutionContext context, RaytraceOperation operation)
        {
            var albedo = context.GraphResourceMapping[operation.OutputAlbedo];
            var output = context.GraphResourceMapping[operation.OutputColour];
            var depthNormal = context.GraphResourceMapping[operation.OutputDepthNormal];

            var shaderTable = new ShaderBindingTable(stateObjectProperties);
            var commandList = context.Resources.Permanent.CommandList;

            var tlasReservation = context.Resources.HeapAccumulator.ReserveRaytracingStructure();
                
            AddRayGen(shaderTable, operation.Camera, tlasReservation.Offset);
            AddMissShader(operation.Volume, operation.Camera, shaderTable, albedo, output, depthNormal, context.Resources);
            var instanceDescriptions = objectStep.PrepareRaytracing(operation.Camera, operation.Volume, tlasReservation.Offset, context.Resources, shaderTable, output, depthNormal, albedo).ToArray();
            
            tlasReservation.Commit(CreateTLAS(context.Resources, instanceDescriptions));
            
            commandList.SetDescriptorHeaps(context.Resources.HeapAccumulator.GetHeaps());
            commandList.SetComputeRootSignature(emptyGlobalSignature);
            commandList.SetPipelineState1(state);
            
            var dispatchDesc = shaderTable.Create(context.Resources);
            dispatchDesc.Depth = 1;
            dispatchDesc.Width = context.ScreenSize.Width;
            dispatchDesc.Height = context.ScreenSize.Height;
            commandList.DispatchRays(dispatchDesc);

            frameCount++;
            previousCamera = operation.Camera;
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

        private void AddMissShader(Volume volume, Camera camera, ShaderBindingTable shaderTable, Vortice.Direct3D12.ID3D12Resource albedo, Vortice.Direct3D12.ID3D12Resource outputTexture, Vortice.Direct3D12.ID3D12Resource depthNormal, FrameResources resources)
        {
            var mapData = resources.Permanent.MapResourceCache.Get(volume.Map, resources);

            var parameters = new Shaders.Data.StarfieldParameters
            {
                AlbedoTextureIndex = resources.HeapAccumulator.Add2DUAV(albedo),
                OutputTextureIndex = resources.HeapAccumulator.Add2DUAV(outputTexture),
                NoiseScale = volume.Map.StarfieldNoiseScale,
                NoiseCutoff = volume.Map.StarfieldNoiseCutoff,
                TemperatureScale = volume.Map.StarfieldTemperatureScale,
                StarCategories = (uint)volume.Map.StarCategories.Length,
                Seed = mapData.Seed,
                AmbientLight = volume.Map.AmbientLightLevel,
                CategoryIndex = resources.HeapAccumulator.AddStructuredBuffer(mapData.Categories),
                DepthNormalDataTextureIndex = resources.HeapAccumulator.Add2DUAV(depthNormal),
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
