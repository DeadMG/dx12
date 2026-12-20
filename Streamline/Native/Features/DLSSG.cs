using System;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum DLSSGMode : uint
    {
        eOff,
        eOn,
        eAuto,
        eDynamic,
        eCount
    }

    [Flags]
    public enum DLSSGFlags : uint
    {
        eShowOnlyInterpolatedFrame = 1 << 0,
        eDynamicResolutionEnabled = 1 << 1,
        eRequestVRAMEstimate = 1 << 2,
        eRetainResourcesWhenOff = 1 << 3,
        eEnableFullscreenMenuDetection = 1 << 4,
        eAll = eShowOnlyInterpolatedFrame | eDynamicResolutionEnabled | eRequestVRAMEstimate | eRetainResourcesWhenOff | eEnableFullscreenMenuDetection
    }

    public enum DLSSGQueueParallelismMode : uint
    {
        /// <summary>Default: the presenting client queue is blocked until frame generation work is done</summary>
        eBlockPresentingClientQueue,
        /// <summary>No client queue is blocked; the host must wait on DLSSGState.inputsProcessingCompletionFence</summary>
        eBlockNoClientQueues,
        eCount
    }

    /// <summary>sl::DLSSGOptions (sl_dlss_g.h): DLSS Frame Generation options.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DLSSGOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xfac5f1cb, 0x2dfd, 0x4f36, 0xa1, 0xe6, 0x3a, 0x9e, 0x86, 0x52, 0x56, 0xc5);
        public static uint StructVersion => Consts.kStructVersion5;

        public BaseStructure Base;
        /// <summary>Specifies which mode should be used</summary>
        public DLSSGMode mode = DLSSGMode.eOff;
        /// <summary>Number of frames to generate between rendered frames</summary>
        public uint numFramesToGenerate = 1;
        /// <summary>Optional - Flags used to enable or disable certain functionality</summary>
        public DLSSGFlags flags;
        /// <summary>Optional - Dynamic resolution optimal width (used only if eDynamicResolutionEnabled is set)</summary>
        public uint dynamicResWidth;
        /// <summary>Optional - Dynamic resolution optimal height (used only if eDynamicResolutionEnabled is set)</summary>
        public uint dynamicResHeight;
        /// <summary>Optional - Expected number of buffers in the swap-chain</summary>
        public uint numBackBuffers;
        /// <summary>Optional - Expected width/height of the input render targets (depth, motion-vector buffers etc)</summary>
        public uint mvecDepthWidth;
        public uint mvecDepthHeight;
        /// <summary>Optional - Expected width/height of the back buffers in the swap-chain</summary>
        public uint colorWidth;
        public uint colorHeight;
        /// <summary>Optional - Indicates native formats (DXGI_FORMAT/VkFormat) of the tagged buffers</summary>
        public uint colorBufferFormat;
        public uint mvecBufferFormat;
        public uint depthBufferFormat;
        public uint hudLessBufferFormat;
        public uint uiBufferFormat;
        /// <summary>Optional - if specified DLSSG will return any errors which occur when calling underlying API (DXGI or Vulkan)</summary>
        public delegate* unmanaged<APIError*, void> onErrorCallback;
        /// <summary>Reserved</summary>
        public Boolean bReserved15 = Boolean.eInvalid;
        /// <summary>Optional - Controls how DLSS-G synchronises with the client queues</summary>
        public DLSSGQueueParallelismMode queueParallelismMode;
        /// <summary>Optional - Enables user interface recomposition</summary>
        public Boolean enableUserInterfaceRecomposition = Boolean.eFalse;
        /// <summary>Optional - Target frame rate for eDynamic mode</summary>
        public float dynamicTargetFrameRate;

        public DLSSGOptions() { Base = new(StructType, StructVersion); }
    }

    [Flags]
    public enum DLSSGStatus : uint
    {
        eOk = 0,
        eFailResolutionTooLow = 1 << 0,
        eFailReflexNotDetectedAtRuntime = 1 << 1,
        eFailHDRFormatNotSupported = 1 << 2,
        eFailCommonConstantsInvalid = 1 << 3,
        eFailGetCurrentBackBufferIndexNotCalled = 1 << 4,
        eReserved5 = 1 << 5,
        eAll = eFailResolutionTooLow | eFailReflexNotDetectedAtRuntime | eFailHDRFormatNotSupported | eFailCommonConstantsInvalid | eFailGetCurrentBackBufferIndexNotCalled | eReserved5
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DLSSGState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xcc8ac8e1, 0xa179, 0x44f5, 0x97, 0xfa, 0xe7, 0x41, 0x12, 0xf9, 0xbc, 0x61);
        public static uint StructVersion => Consts.kStructVersion4;

        public BaseStructure Base;
        /// <summary>Specifies the amount of memory expected to be used (requires eRequestVRAMEstimate)</summary>
        public ulong estimatedVRAMUsageInBytes;
        /// <summary>Specifies current status of DLSS-G</summary>
        public DLSSGStatus status;
        /// <summary>Specifies minimum supported dimension</summary>
        public uint minWidthOrHeight;
        /// <summary>Number of frames presented since the last slDLSSGGetState call</summary>
        public uint numFramesActuallyPresented;
        /// <summary>Maximum supported value for DLSSGOptions.numFramesToGenerate</summary>
        public uint numFramesToGenerateMax;
        public Boolean bReserved4;
        /// <summary>Whether DLSS-G supports VSync on this system</summary>
        public Boolean bIsVsyncSupportAvailable;
        /// <summary>ID3D12Fence/VkSemaphore signalled when DLSS-G has finished processing inputs (eBlockNoClientQueues)</summary>
        public void* inputsProcessingCompletionFence;
        public ulong lastPresentInputsProcessingCompletionFenceValue;
        /// <summary>Whether dynamic multi-frame generation is supported</summary>
        public Boolean bIsDynamicMFGSupported;

        public DLSSGState() { Base = new(StructType, StructVersion); }
    }

    /// <summary>DLSS Frame Generation feature functions (sl_dlss_g.h).</summary>
    public static unsafe class DLSSG
    {
        private static void* s_getState;
        private static void* s_setOptions;

        /// <param name="options">Optional, used to compute the VRAM estimate when eRequestVRAMEstimate is set.</param>
        public static Result slDLSSGGetState(ViewportHandle* viewport, DLSSGState* state, DLSSGOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS_G, "slDLSSGGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DLSSGState*, DLSSGOptions*, Result>)s_getState)(viewport, state, options);
        }

        public static Result slDLSSGSetOptions(ViewportHandle* viewport, DLSSGOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS_G, "slDLSSGSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DLSSGOptions*, Result>)s_setOptions)(viewport, options);
        }
    }
}
