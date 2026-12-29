using System;
using System.Linq;
using System.Numerics;
using Data.Space;
using Renderer.Direct3D12.Graph;
using Renderer.Scene.Operations;
using Simulation;
using Simulation.Physics;
using Util;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class RaytracingVolumeRenderer : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private const int maxRays = 3;

        private readonly ID3D12RootSignature emptyGlobalSignature;
        private readonly ID3D12StateObject state;
        private readonly StateObjectProperties stateObjectProperties;

        private readonly Shaders.Raytrace.Hit.ObjectRadiance objectRadiance;
        private readonly Shaders.Raytrace.RayGen.Camera cameraShader;
        private readonly Shaders.Raytrace.Miss.RadianceMiss radianceMiss;

        private readonly Shaders.ObjectStep objectStep;
        private readonly ID3D12GraphicsCommandList commandList;
        private readonly MapResourceCache mapResourceCache;

        private int frameCount = 0;
        private RaytraceOperation? lastOperation;

        public RaytracingVolumeRenderer(ID3D12Device device, ID3D12GraphicsCommandList commandList, MeshResourceCache meshResourceCache, MapResourceCache mapResourceCache)
        {
            this.commandList = commandList;
            this.mapResourceCache = mapResourceCache;

            objectRadiance = disposeTracker.Track(new Shaders.Raytrace.Hit.ObjectRadiance(device));
            cameraShader = disposeTracker.Track(new Shaders.Raytrace.RayGen.Camera(device));
            radianceMiss = disposeTracker.Track(new Shaders.Raytrace.Miss.RadianceMiss(device));

            objectStep = disposeTracker.Track(new Shaders.ObjectStep(meshResourceCache, maxRays, objectRadiance));

            emptyGlobalSignature = disposeTracker.Track(device.CreateRootSignature(new RootSignatureDescription1(RootSignatureFlags.ConstantBufferViewShaderResourceViewUnorderedAccessViewHeapDirectlyIndexed))).Name("Empty global signature");

            var shaderConfigSubobject = new StateSubObject(new RaytracingShaderConfig { MaxAttributeSizeInBytes = 8, MaxPayloadSizeInBytes = 8 });
            var globalSignatureSubobject = new StateSubObject(new GlobalRootSignature(emptyGlobalSignature));

            StateSubObject[] fixedSubobjects = [
                globalSignatureSubobject,
                shaderConfigSubobject,
                new StateSubObject(new RaytracingPipelineConfig(maxRays))
            ];

            state = disposeTracker.Track(device.CreateStateObject(new StateObjectDescription(StateObjectType.RaytracingPipeline,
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
            var heap = context.Resources.HeapAccumulator;
            var outputs = new RaytraceOutputs
            {
                AlbedoIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputAlbedo]),
                ColourIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputColour]),
                DepthIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputDepth]),
                NormalRoughnessIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputNormalRoughness]),
                MotionVectorsIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputMotionVectors]),
                SpecularAlbedoIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputSpecularAlbedo]),
                SpecularHitDistanceIndex = heap.Add2DUAV(context.GraphResourceMapping[operation.OutputSpecularHitDistance]),
            };

            var previous = PreviousFrame(operation);
            var jitter = Jitter();

            var shaderTable = new ShaderBindingTable(stateObjectProperties);

            var tlasReservation = heap.ReserveRaytracingStructure();
                
            AddRayGen(shaderTable, operation.Camera, jitter, tlasReservation.Offset);
            AddMissShader(operation.Volume, operation.Camera, previous.Camera, shaderTable, outputs, context.Resources);
            var instanceDescriptions = objectStep.PrepareRaytracing(operation.Camera, operation.Volume, previous.Camera, previous.Volume, tlasReservation.Offset, context.Resources, shaderTable, outputs).ToArray();
            
            tlasReservation.Commit(CreateTLAS(context.Resources, instanceDescriptions));
            
            commandList.SetDescriptorHeaps(heap.GetHeaps());
            commandList.SetComputeRootSignature(emptyGlobalSignature);
            commandList.SetPipelineState1(state);
            
            var dispatchDesc = shaderTable.Create(context.Resources);
            dispatchDesc.Depth = 1;
            dispatchDesc.Width = context.RenderSize.Width;
            dispatchDesc.Height = context.RenderSize.Height;
            commandList.DispatchRays(dispatchDesc);

            context.RaytraceView = new RaytraceView
            {
                Camera = operation.Camera,
                PreviousCamera = previous.Camera,
                HasPreviousFrame = previous != operation,
                Jitter = jitter,
            };

            frameCount++;
            lastOperation = operation;
        }

        // The first frame, a resize and a change of volume have no usable previous frame. They use the
        // current one instead, so nothing appears to have moved.
        private RaytraceOperation PreviousFrame(RaytraceOperation current)
        {
            if (lastOperation == null) return current;
            if (lastOperation.Volume.Id != current.Volume.Id) return current;
            if (lastOperation.Camera.ScreenSize != current.Camera.ScreenSize) return current;

            return lastOperation;
        }

        private void AddRayGen(ShaderBindingTable shaderTable, Camera camera, Vector2 jitter, uint tlas)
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
                Jitter = jitter,
            }.GetBytes());
        }

        private void AddMissShader(Volume volume, Camera camera, Camera previousCamera, ShaderBindingTable shaderTable, RaytraceOutputs outputs, FrameResources resources)
        {
            var mapData = mapResourceCache.Get(volume.Map, resources);

            var parameters = new Shaders.Data.StarfieldParameters
            {
                AlbedoTextureIndex = outputs.AlbedoIndex,
                OutputTextureIndex = outputs.ColourIndex,
                NoiseScale = volume.Map.StarfieldNoiseScale,
                NoiseCutoff = volume.Map.StarfieldNoiseCutoff,
                TemperatureScale = volume.Map.StarfieldTemperatureScale,
                StarCategories = (uint)volume.Map.StarCategories.Length,
                Seed = mapData.Seed,
                AmbientLight = volume.Map.AmbientLightLevel,
                CategoryIndex = resources.HeapAccumulator.AddStructuredBuffer(mapData.Categories),
                DepthTextureIndex = outputs.DepthIndex,
                NormalRoughnessTextureIndex = outputs.NormalRoughnessIndex,
                MotionVectorsTextureIndex = outputs.MotionVectorsIndex,
                SpecularAlbedoTextureIndex = outputs.SpecularAlbedoIndex,
                SpecularHitDistanceTextureIndex = outputs.SpecularHitDistanceIndex,
                MaxDepth = camera.FarPlane,
                WorldToClip = camera.ViewProjection,
                PreviousWorldToClip = previousCamera.ViewProjection,
            };

            shaderTable.AddMiss(radianceMiss.Export, parameters.GetBytes());
        }

        private BufferView CreateTLAS(FrameResources frameResources, RaytracingInstanceDescription[] descriptions)
        {
            return frameResources.BuildAS(frameResources.FrameTLASPool, new BuildRaytracingAccelerationStructureInputs
            {
                DescriptorsCount = (uint)descriptions.Length,
                Flags = RaytracingAccelerationStructureBuildFlags.PreferFastTrace,
                Layout = ElementsLayout.Array,
                Type = RaytracingAccelerationStructureType.TopLevel,
                InstanceDescriptions = frameResources.TransferToUnorderedAccess(descriptions).GPUVirtualAddress,
            });
        }

        private Vector2 Jitter()
        {
            // per frame. NVIDIA recommends at least 32 positions for Ray Reconstruction.
            int i = (frameCount % 32) + 1;   // start at 1, since index 0 gives (0,0)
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
