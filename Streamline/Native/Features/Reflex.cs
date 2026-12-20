using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum ReflexMode : int
    {
        eOff,
        eLowLatency,
        eLowLatencyWithBoost,
        ReflexMode_eCount
    }

    /// <summary>sl::ReflexOptions (sl_reflex.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xf03af81a, 0x6d0b, 0x4902, 0xa6, 0x51, 0xc4, 0x96, 0x5e, 0x21, 0x54, 0x34);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Specifies which mode should be used</summary>
        public ReflexMode mode = ReflexMode.eOff;
        /// <summary>Specifies if frame limiting (FPS cap) is enabled (0 to disable, microseconds otherwise)</summary>
        public uint frameLimitUs;
        /// <summary>Specifies if markers can be used for optimization or not</summary>
        public bool useMarkersToOptimize;
        /// <summary>Deprecated, use PCLOptions</summary>
        public ushort virtualKey;
        /// <summary>Deprecated, use PCLOptions</summary>
        public uint idThread;

        public ReflexOptions() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexReport : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xd569b37, 0xa1c8, 0x4453, 0xbe, 0x4d, 0x40, 0xf4, 0xde, 0x57, 0x95, 0x2b);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public ulong frameID;
        public ulong inputSampleTime;
        public ulong simStartTime;
        public ulong simEndTime;
        public ulong renderSubmitStartTime;
        public ulong renderSubmitEndTime;
        public ulong presentStartTime;
        public ulong presentEndTime;
        public ulong driverStartTime;
        public ulong driverEndTime;
        public ulong osRenderQueueStartTime;
        public ulong osRenderQueueEndTime;
        public ulong gpuRenderStartTime;
        public ulong gpuRenderEndTime;
        public uint gpuActiveRenderTimeUs;
        public uint gpuFrameTimeUs;

        public ReflexReport() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexReport2 : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x68bb0632, 0x5e1c, 0x402b, 0x89, 0x9d, 0xb4, 0x9f, 0x63, 0x3c, 0x56, 0xc2);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public ulong cameraConstructedTime;
        public uint crossAdapterCopyTimeUs;

        public ReflexReport2() { Base = new(StructType, StructVersion); }
    }

    [InlineArray(Consts.kReflexFrameReportCount)]
    public struct ReflexReportArray
    {
        private ReflexReport _element0;
    }

    [InlineArray(Consts.kReflexFrameReportCount)]
    public struct ReflexReport2Array
    {
        private ReflexReport2 _element0;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xf0bb5985, 0xdaf9, 0x4728, 0xb2, 0xfd, 0xae, 0x80, 0xa2, 0xbd, 0x79, 0x89);
        public static uint StructVersion => Consts.kStructVersion2;

        public BaseStructure Base;
        /// <summary>Specifies if low-latency mode is available or not</summary>
        public bool lowLatencyAvailable;
        /// <summary>Specifies if the frameReport below contains valid data or not</summary>
        public bool latencyReportAvailable;
        /// <summary>Deprecated, use PCLState</summary>
        public uint statsWindowMessage;
        /// <summary>Latency report per frame</summary>
        public ReflexReportArray frameReport;
        /// <summary>Specifies if the flash indicator is controlled by the driver</summary>
        public bool flashIndicatorDriverControlled;
        /// <summary>Version 2: additional latency report per frame</summary>
        public ReflexReport2Array frameReport2;

        public ReflexState() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexCameraData : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xc83cbb02, 0xb4e2, 0x4260, 0x9c, 0xa2, 0xd0, 0xc3, 0xde, 0x3a, 0x96, 0x84);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public Matrix4x4 worldToViewMatrix;
        public Matrix4x4 viewToClipMatrix;
        public Matrix4x4 prevRenderedWorldToViewMatrix;
        public Matrix4x4 prevRenderedViewToClipMatrix;

        public ReflexCameraData() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexPredictedCameraData : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x8b960090, 0xa807, 0x4c85, 0xb0, 0x2f, 0x10, 0x69, 0x95, 0x0d, 0x06, 0x6c);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public Matrix4x4 predictedWorldToViewMatrix;
        public Matrix4x4 predictedViewToClipMatrix;

        public ReflexPredictedCameraData() { Base = new(StructType, StructVersion); }
    }

    /// <summary>sl::ReflexHelper: passed as an input to slEvaluateFeature(kFeatureReflex, ...).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ReflexHelper : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xe268b3dc, 0xf963, 0x4c37, 0x97, 0x76, 0xaf, 0x4, 0x8e, 0x13, 0x26, 0x21);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public uint marker;

        public ReflexHelper() { Base = new(StructType, StructVersion); }
        public ReflexHelper(PCLMarker marker) : this() { this.marker = (uint)marker; }
    }

    /// <summary>Reflex feature functions (sl_reflex.h).</summary>
    public static unsafe class Reflex
    {
        private static void* s_getState;
        private static void* s_sleep;
        private static void* s_setOptions;
        private static void* s_setCameraData;
        private static void* s_getPredictedCameraData;

        public static Result slReflexGetState(ReflexState* state)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureReflex, "slReflexGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ReflexState*, Result>)s_getState)(state);
        }

        public static Result slReflexSleep(FrameToken* frame)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureReflex, "slReflexSleep"u8, ref s_sleep);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<FrameToken*, Result>)s_sleep)(frame);
        }

        public static Result slReflexSetOptions(ReflexOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureReflex, "slReflexSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ReflexOptions*, Result>)s_setOptions)(options);
        }

        public static Result slReflexSetCameraData(ViewportHandle* viewport, FrameToken* frame, ReflexCameraData* inCameraData)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureReflex, "slReflexSetCameraData"u8, ref s_setCameraData);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, FrameToken*, ReflexCameraData*, Result>)s_setCameraData)(viewport, frame, inCameraData);
        }

        public static Result slReflexGetPredictedCameraData(ViewportHandle* viewport, FrameToken* frame, ReflexPredictedCameraData* outCameraData)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureReflex, "slReflexGetPredictedCameraData"u8, ref s_getPredictedCameraData);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, FrameToken*, ReflexPredictedCameraData*, Result>)s_getPredictedCameraData)(viewport, frame, outCameraData);
        }
    }
}
