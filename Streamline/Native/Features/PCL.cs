using System;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum PCLHotKey : short
    {
        eUsePingMessage = 0,
        eVK_F13 = 0x7C,
        eVK_F14 = 0x7D,
        eVK_F15 = 0x7E,
    }

    /// <summary>sl::PCLOptions (sl_pcl.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PCLOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xcfa32f9b, 0x023c, 0x420e, 0x90, 0x56, 0x68, 0x32, 0xb7, 0x4f, 0x89, 0xb4);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Specifies the hot-key which should be used instead of custom message for PC latency marker</summary>
        public PCLHotKey virtualKey = PCLHotKey.eUsePingMessage;
        /// <summary>Used to specify thread for processing keyboard events (0 means the thread calling slPCLSetOptions)</summary>
        public uint idThread;

        public PCLOptions() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PCLState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xcfa32f9b, 0x023c, 0x420e, 0x90, 0x56, 0x68, 0x32, 0xb7, 0x4f, 0x89, 0xb5);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Specifies PCL Windows message id (if PCLOptions.virtualKey is 0)</summary>
        public uint statsWindowMessage;

        public PCLState() { Base = new(StructType, StructVersion); }
    }

    public enum PCLMarker : uint
    {
        eSimulationStart = 0,
        eSimulationEnd = 1,
        eRenderSubmitStart = 2,
        eRenderSubmitEnd = 3,
        ePresentStart = 4,
        ePresentEnd = 5,
        eTriggerFlash = 7,
        ePCLatencyPing = 8,
        eOutOfBandRenderSubmitStart = 9,
        eOutOfBandRenderSubmitEnd = 10,
        eOutOfBandPresentStart = 11,
        eOutOfBandPresentEnd = 12,
        eControllerInputSample = 13,
        eDeltaTCalculation = 14,
        eLateWarpPresentStart = 15,
        eLateWarpPresentEnd = 16,
        eCameraConstructed = 17,
        eLateWarpRenderSubmitStart = 18,
        eLateWarpRenderSubmitEnd = 19,
        eVendorInternalAsyncPresentStart = 20,
        eVendorInternalAsyncPresentEnd = 21,
        eNumPresentsInBatch = 22,
        eMaximum
    }

    /// <summary>sl::PCLHelper: passed as an input to slEvaluateFeature(kFeaturePCL, ...).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PCLHelper : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xcfa32f9b, 0x023c, 0x420e, 0x90, 0x56, 0x68, 0x32, 0xb7, 0x4f, 0x89, 0xb6);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public PCLMarker marker;

        public PCLHelper() { Base = new(StructType, StructVersion); }
        public PCLHelper(PCLMarker marker) : this() { this.marker = marker; }
    }

    /// <summary>PC Latency feature functions (sl_pcl.h).</summary>
    public static unsafe class PCL
    {
        private static void* s_getState;
        private static void* s_setMarker;
        private static void* s_setOptions;

        public static Result slPCLGetState(PCLState* state)
        {
            var r = FeatureFunction.Resolve(Feature.kFeaturePCL, "slPCLGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<PCLState*, Result>)s_getState)(state);
        }

        public static Result slPCLSetMarker(PCLMarker marker, FrameToken* frame)
        {
            var r = FeatureFunction.Resolve(Feature.kFeaturePCL, "slPCLSetMarker"u8, ref s_setMarker);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<PCLMarker, FrameToken*, Result>)s_setMarker)(marker, frame);
        }

        public static Result slPCLSetOptions(PCLOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeaturePCL, "slPCLSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<PCLOptions*, Result>)s_setOptions)(options);
        }
    }
}
