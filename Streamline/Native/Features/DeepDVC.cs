using System;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum DeepDVCMode : uint
    {
        eOff,
        eOn,
        eCount
    }

    /// <summary>sl::DeepDVCOptions (sl_deepdvc.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DeepDVCOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x23288aad, 0x7e7e, 0xbe2a, 0x91, 0x67, 0x27, 0xda, 0x30, 0xa3, 0x04, 0x6b);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Specifies which mode should be used</summary>
        public DeepDVCMode mode = DeepDVCMode.eOff;
        /// <summary>Specifies intensity level in range [0,1]</summary>
        public float intensity = 0.5f;
        /// <summary>Specifies saturation boost in range [0,1]</summary>
        public float saturationBoost = 0.25f;

        public DeepDVCOptions() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DeepDVCState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x934fd3d3, 0xb34c, 0x70a7, 0xa1, 0x39, 0xf1, 0x9f, 0xe0, 0x4d, 0x91, 0xd3);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public ulong estimatedVRAMUsageInBytes;

        public DeepDVCState() { Base = new(StructType, StructVersion); }
    }

    /// <summary>DeepDVC feature functions (sl_deepdvc.h).</summary>
    public static unsafe class DeepDVC
    {
        private static void* s_setOptions;
        private static void* s_getState;

        public static Result slDeepDVCSetOptions(ViewportHandle* viewport, DeepDVCOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDeepDVC, "slDeepDVCSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DeepDVCOptions*, Result>)s_setOptions)(viewport, options);
        }

        public static Result slDeepDVCGetState(ViewportHandle* viewport, DeepDVCState* state)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDeepDVC, "slDeepDVCGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DeepDVCState*, Result>)s_getState)(viewport, state);
        }
    }
}
