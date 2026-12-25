using Data.Space;
using Renderer.Direct3D12.Graph;
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Definitions.Operations;
using Streamline;
using Streamline.Native;
using Streamline.Native.Features;
using System;
using System.Diagnostics;
using System.Numerics;
using Boolean = Streamline.Native.Boolean;

namespace Renderer.Direct3D12
{
    /// <summary>
    /// Denoises with DLSS Ray Reconstruction, through Streamline. Runs at native resolution (DLAA).
    /// </summary>
    /// <remarks>
    /// This uses Streamline's "manual hooking" mode: the renderer creates everything with the normal D3D12 and
    /// DXGI functions, and then <see cref="UpgradeSwapChain"/> lets Streamline see each present.
    /// </remarks>
    internal sealed unsafe class RayReconstruction : IDisposable
    {
        // DLSS can't be created for anything smaller, and a minimised window is 1x1.
        private const int minimumSize = 32;

        private readonly StreamlineSession session;

        private RayReconstruction(StreamlineSession session)
        {
            this.session = session;
        }

        /// <summary>Returns null if the device doesn't support Ray Reconstruction. The debug output says why.</summary>
        public static RayReconstruction? TryCreate(Vortice.Direct3D12.ID3D12Device device)
        {
            StreamlineSession session;

            try
            {
                session = new StreamlineSession(new StreamlineOptions
                {
                    Features = [Feature.kFeatureDLSS_RR],
                    // Without the over-the-air flags, so that it always runs the version that the bindings are for.
                    Flags = PreferenceFlags.eUseManualHooking | PreferenceFlags.eDisableCLStateTracking | PreferenceFlags.eUseFrameBasedResourceTagging,
                    // NVIDIA identifies the application by these. The id only has to be unique to this project.
                    ProjectId = "8a2204c1-a2e0-4efe-a916-72b8eef5d42f",
                    EngineVersion = "1.0",
                    Log = (type, message) => Trace.WriteLine($"Streamline {type}: {message.TrimEnd()}"),
                });
            }
            catch (StreamlineException ex)
            {
                Trace.WriteLine($"DLSS Ray Reconstruction is off: {ex.Message}");
                return null;
            }

            try
            {
                var supported = StreamlineSession.IsFeatureSupported(Feature.kFeatureDLSS_RR, device.AdapterLuid);

                if (supported != Result.eOk)
                {
                    Trace.WriteLine($"DLSS Ray Reconstruction is off: {supported}");
                    session.Dispose();
                    return null;
                }

                session.SetD3DDevice(device.NativePointer);
                return new RayReconstruction(session);
            }
            catch
            {
                session.Dispose();
                throw;
            }
        }

        public static bool SupportsSize(ScreenSize size) => size.Width >= minimumSize && size.Height >= minimumSize;

        /// <summary>
        /// Wraps the swap chain so that Streamline sees each present, which it needs to free its per-frame resources.
        /// The wrapper has its own reference, so dispose both.
        /// </summary>
        public Vortice.DXGI.IDXGISwapChain3 UpgradeSwapChain(Vortice.DXGI.IDXGISwapChain3 swapChain)
        {
            var pointer = (void*)swapChain.NativePointer;
            SL.slUpgradeInterface(&pointer).ThrowIfFailed(nameof(SL.slUpgradeInterface));
            return new Vortice.DXGI.IDXGISwapChain3((IntPtr)pointer);
        }

        /// <summary>
        /// Records the denoise. Afterwards, the command list's descriptor heaps, root signatures and pipeline state
        /// are whatever DLSS left there, so the next pass has to set its own.
        /// </summary>
        public void Evaluate(GraphExecutionContext context, DenoiseOperation operation, RaytraceView view)
        {
            var commandList = (void*)context.Resources.CommandList.NativePointer;
            var frame = StreamlineSession.GetNewFrameToken();
            var viewport = new ViewportHandle(0);

            var options = Options(context.ScreenSize, view);
            DLSSD.slDLSSDSetOptions(&viewport, &options).ThrowIfFailed(nameof(DLSSD.slDLSSDSetOptions));

            var constants = Constants(context.ScreenSize, view);
            SL.slSetConstants(&constants, frame, &viewport).ThrowIfFailed(nameof(SL.slSetConstants));

            TagResources(context, operation, frame, &viewport, commandList);

            var inputs = stackalloc BaseStructure*[] { (BaseStructure*)&viewport };
            var result = SL.slEvaluateFeature(Feature.kFeatureDLSS_RR, frame, inputs, 1, commandList);

            // The warning means that it worked, but that video memory is over budget.
            if (result != Result.eWarnOutOfVRAM) result.ThrowIfFailed(nameof(SL.slEvaluateFeature));
        }

        private static DLSSDOptions Options(ScreenSize size, RaytraceView view) => new DLSSDOptions
        {
            mode = DLSSMode.eDLAA,
            outputWidth = (uint)size.Width,
            outputHeight = (uint)size.Height,
            colorBuffersHDR = Boolean.eTrue,
            normalRoughnessMode = DLSSDNormalRoughnessMode.ePacked,
            worldToCameraView = view.Camera.View,
            cameraViewToWorld = view.Camera.InverseView,
        };

        private static Constants Constants(ScreenSize size, RaytraceView view)
        {
            var camera = view.Camera;
            var previous = view.PreviousCamera;

            // Going from view to view first, rather than through world space with the projections included, keeps
            // more precision.
            var viewToPreviousView = camera.InverseView * previous.View;
            var previousViewToView = previous.InverseView * camera.View;

            return new Constants
            {
                cameraViewToClip = camera.Projection,
                clipToCameraView = camera.InverseProjection,
                clipToLensClip = Matrix4x4.Identity,
                clipToPrevClip = camera.InverseProjection * viewToPreviousView * previous.Projection,
                prevClipToClip = previous.InverseProjection * previousViewToView * camera.Projection,

                // DLSS wants how far the image moved, which is the opposite way to the rays.
                jitterOffset = -view.Jitter,
                // The motion vectors are in pixels.
                mvecScale = new Vector2(1.0f / size.Width, 1.0f / size.Height),
                cameraPinholeOffset = Vector2.Zero,

                cameraPos = camera.Position,
                cameraRight = Vector3.TransformNormal(Vector3.UnitX, camera.InverseView),
                cameraUp = Vector3.TransformNormal(Vector3.UnitY, camera.InverseView),
                cameraFwd = camera.TargetDirection,

                cameraNear = camera.NearPlane,
                cameraFar = camera.FarPlane,
                cameraFOV = camera.Fov.ToRadians(),
                cameraAspectRatio = (float)size.Width / size.Height,

                depthInverted = Boolean.eFalse,
                cameraMotionIncluded = Boolean.eTrue,
                motionVectors3D = Boolean.eFalse,
                motionVectorsJittered = Boolean.eFalse,
                reset = view.HasPreviousFrame ? Boolean.eFalse : Boolean.eTrue,
            };
        }

        private static void TagResources(GraphExecutionContext context, DenoiseOperation operation, FrameToken* frame, ViewportHandle* viewport, void* commandList)
        {
            ReadOnlySpan<(uint Type, IGraphResource Resource)> buffers = [
                (BufferType.kBufferTypeScalingInputColor, operation.Colour),
                (BufferType.kBufferTypeLinearDepth, operation.Depth),
                (BufferType.kBufferTypeNormalRoughness, operation.NormalRoughness),
                (BufferType.kBufferTypeAlbedo, operation.Albedo),
                (BufferType.kBufferTypeMotionVectors, operation.MotionVectors),
                (BufferType.kBufferTypeSpecularAlbedo, operation.SpecularAlbedo),
                (BufferType.kBufferTypeSpecularHitDistance, operation.SpecularHitDistance),
                (BufferType.kBufferTypeScalingOutputColor, operation.Output),
            ];

            var resources = stackalloc Resource[buffers.Length];
            var tags = stackalloc ResourceTag[buffers.Length];

            for (int i = 0; i < buffers.Length; i++)
            {
                var native = (void*)context.GraphResourceMapping[buffers[i].Resource].NativePointer;

                // Streamline uses legacy barriers, which may only follow enhanced ones from the common state.
                resources[i] = new Resource(ResourceType.eTex2d, native, (uint)Vortice.Direct3D12.ResourceStates.Common);
                tags[i] = new ResourceTag(&resources[i], buffers[i].Type, ResourceLifecycle.eValidUntilEvaluate);
            }

            SL.slSetTagForFrame(frame, viewport, tags, (uint)buffers.Length, commandList).ThrowIfFailed(nameof(SL.slSetTagForFrame));
        }

        /// <summary>The GPU must have finished with every frame first. Dispose this before the swap chain and device.</summary>
        public void Dispose() => session.Dispose();
    }
}
