using System;

namespace Streamline.Native
{
    /// <summary>sl::Result (sl_result.h).</summary>
    public enum Result : int
    {
        eOk,
        eErrorIO,
        eErrorDriverOutOfDate,
        eErrorOSOutOfDate,
        eErrorOSDisabledHWS,
        eErrorDeviceNotCreated,
        eErrorNoSupportedAdapterFound,
        eErrorAdapterNotSupported,
        eErrorNoPlugins,
        eErrorVulkanAPI,
        eErrorDXGIAPI,
        eErrorD3DAPI,
        /// <summary>NRD was removed.</summary>
        eErrorNRDAPI,
        eErrorNVAPI,
        eErrorReflexAPI,
        eErrorNGXFailed,
        eErrorJSONParsing,
        eErrorMissingProxy,
        eErrorMissingResourceState,
        eErrorInvalidIntegration,
        eErrorMissingInputParameter,
        eErrorNotInitialized,
        eErrorComputeFailed,
        eErrorInitNotCalled,
        eErrorExceptionHandler,
        eErrorInvalidParameter,
        eErrorMissingConstants,
        eErrorDuplicatedConstants,
        eErrorMissingOrInvalidAPI,
        eErrorCommonConstantsMissing,
        eErrorUnsupportedInterface,
        eErrorFeatureMissing,
        eErrorFeatureNotSupported,
        eErrorFeatureMissingHooks,
        eErrorFeatureFailedToLoad,
        eErrorFeatureWrongPriority,
        eErrorFeatureMissingDependency,
        eErrorFeatureManagerInvalidState,
        eErrorInvalidState,
        eWarnOutOfVRAM,
    }

    /// <summary>sl::Feature (sl_core_types.h).</summary>
    public enum Feature : uint
    {
        /// <summary>Deep Learning Super Sampling</summary>
        kFeatureDLSS = 0,
        /// <summary>Real-Time Denoiser (removed)</summary>
        kFeatureNRD_INVALID = 1,
        /// <summary>NVIDIA Image Scaling</summary>
        kFeatureNIS = 2,
        /// <summary>Reflex</summary>
        kFeatureReflex = 3,
        /// <summary>PC Latency</summary>
        kFeaturePCL = 4,
        /// <summary>DeepDVC</summary>
        kFeatureDeepDVC = 5,
        /// <summary>Latewarp</summary>
        kFeatureLatewarp = 6,
        /// <summary>DLSS Frame Generation</summary>
        kFeatureDLSS_G = 1000,
        /// <summary>DLSS Ray Reconstruction</summary>
        kFeatureDLSS_RR = 1001,
        /// <summary>NvPerf</summary>
        kFeatureNvPerf = 1002,
        /// <summary>DirectSR</summary>
        kFeatureDirectSR = 1003,
        /// <summary>DLSS Neural Reconstruction</summary>
        kFeatureDLSS_NR = 1004,
        /// <summary>ImGUI</summary>
        kFeatureImGUI = 9999,
        /// <summary>Common feature, NOT intended to be used directly</summary>
        kFeatureCommon = uint.MaxValue,
    }

    public enum LogLevel : uint
    {
        /// <summary>No logging</summary>
        eOff,
        /// <summary>Default logging</summary>
        eDefault,
        /// <summary>Verbose logging</summary>
        eVerbose,
        eCount
    }

    public enum LogType : uint
    {
        /// <summary>Controlled by LogLevel, SL can show more information in eLogLevelVerbose mode</summary>
        eInfo,
        /// <summary>Always shown regardless of LogLevel</summary>
        eWarn,
        eError,
        eCount
    }

    public enum ResourceType : byte
    {
        eTex2d,
        eBuffer,
        eCommandQueue,
        eCommandBuffer,
        eCommandPool,
        eFence,
        eSwapchain,
        eHostFence,
        /// <summary>The only thing we know for sure about this resource is that it's castable to IUnknown</summary>
        eUnknown,
        eCount
    }

    /// <summary>Specifies life-cycle for the tagged resource.</summary>
    public enum ResourceLifecycle : int
    {
        /// <summary>Resource can change, get destroyed or reused for other purposes after it is provided to SL. SL makes a copy.</summary>
        eOnlyValidNow,
        /// <summary>Resource does NOT change, get destroyed or reused for other purposes from the moment it is provided to SL until the frame is presented.</summary>
        eValidUntilPresent,
        /// <summary>Resource does NOT change, get destroyed or reused for other purposes from the moment it is provided to SL until the slEvaluateFeature call has returned.</summary>
        eValidUntilEvaluate
    }

    [Flags]
    public enum PreferenceFlags : ulong
    {
        /// <summary>Set by default - Disables command list state tracking - Host application is responsible for restoring CL state correctly after each 'slEvaluateFeature' call</summary>
        eDisableCLStateTracking = 1 << 0,
        /// <summary>Optional - Disables debug text on screen in development builds</summary>
        eDisableDebugText = 1 << 1,
        /// <summary>Optional - IMPORTANT: Only to be used in the advanced integration mode, see the 'manual hooking' programming guide for more details</summary>
        eUseManualHooking = 1 << 2,
        /// <summary>Optional - Enables downloading of Over The Air (OTA) updates for SL and NGX</summary>
        eAllowOTA = 1 << 3,
        /// <summary>Do not check OS version when deciding if feature is supported or not</summary>
        eBypassOSVersionCheck = 1 << 4,
        /// <summary>Optional - If specified SL will create DXGI factory proxy rather than modifying the v-table for the base interface.</summary>
        eUseDXGIFactoryProxy = 1 << 5,
        /// <summary>Optional - Enables loading of plugins downloaded Over The Air (OTA), to be used in conjunction with the eAllowOTA flag.</summary>
        eLoadDownloadedPlugins = 1 << 6,
        /// <summary>Optional - allow tagging of resources for frame (required for slSetTagForFrame).</summary>
        eUseFrameBasedResourceTagging = 1 << 7,
        eAll = eDisableCLStateTracking | eDisableDebugText | eUseManualHooking | eAllowOTA | eBypassOSVersionCheck | eUseDXGIFactoryProxy | eLoadDownloadedPlugins | eUseFrameBasedResourceTagging
    }

    [Flags]
    public enum FeatureRequirementFlags : uint
    {
        eD3D11Supported = 1 << 0,
        eD3D12Supported = 1 << 1,
        eVulkanSupported = 1 << 2,
        eVSyncOffRequired = 1 << 3,
        eHardwareSchedulingRequired = 1 << 4,
        eAll = eD3D11Supported | eD3D12Supported | eVulkanSupported | eVSyncOffRequired | eHardwareSchedulingRequired
    }

    public enum EngineType : uint
    {
        eCustom,
        eUnreal,
        eUnity,
        eCount
    }

    public enum RenderAPI : uint
    {
        eD3D11,
        eD3D12,
        eVulkan,
        eCount
    }

    /// <summary>sl::Boolean. For cases when value has to be provided and we don't have good default.</summary>
    public enum Boolean : byte
    {
        eFalse,
        eTrue,
        eInvalid
    }

    /// <summary>sl::FunctionHookID (sl_hooks.h), used with manual hooking.</summary>
    public enum FunctionHookID : uint
    {
        eIDXGIFactory_CreateSwapChain,
        eIDXGIFactory_CreateSwapChainForHwnd,
        eIDXGIFactory_CreateSwapChainForCoreWindow,
        eIDXGISwapChain_Present,
        eIDXGISwapChain_Present1,
        eIDXGISwapChain_GetBuffer,
        eIDXGISwapChain_GetDesc,
        eIDXGISwapChain_ResizeBuffers,
        eIDXGISwapChain_ResizeBuffers1,
        eIDXGISwapChain_GetCurrentBackBufferIndex,
        eIDXGISwapChain_SetFullscreenState,
        eIDXGISwapChain_Destroyed,
        eID3D12Device_CreateCommandQueue,
        eVulkan_Present,
        eVulkan_CreateSwapchainKHR,
        eVulkan_DestroySwapchainKHR,
        eVulkan_GetSwapchainImagesKHR,
        eVulkan_AcquireNextImageKHR,
        eVulkan_DeviceWaitIdle,
        eVulkan_CreateWin32SurfaceKHR,
        eVulkan_DestroySurfaceKHR,
        eMaxNum
    }
}
