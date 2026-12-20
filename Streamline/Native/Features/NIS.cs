using System;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum NISMode : uint
    {
        eOff,
        eScaler,
        eSharpen,
        eCount
    }

    public enum NISHDR : uint
    {
        eNone,
        eLinear,
        ePQ,
        eCount
    }

    /// <summary>sl::NISOptions (sl_nis.h): NVIDIA Image Scaling options.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct NISOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x676610e5, 0x9674, 0x4d3a, 0x9c, 0x8a, 0xf4, 0x95, 0xd0, 0x1b, 0x36, 0xf3);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Specifies which mode should be used</summary>
        public NISMode mode = NISMode.eScaler;
        /// <summary>Specifies which hdr mode should be used</summary>
        public NISHDR hdrMode = NISHDR.eNone;
        /// <summary>Specifies sharpening level in range [0,1]</summary>
        public float sharpness = 0.0f;

        public NISOptions() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct NISState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x71ab4fd0, 0xd959, 0x4c2a, 0xaf, 0x69, 0xed, 0x48, 0x50, 0xbd, 0x4e, 0x3d);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public ulong estimatedVRAMUsageInBytes;

        public NISState() { Base = new(StructType, StructVersion); }
    }

    /// <summary>NVIDIA Image Scaling feature functions (sl_nis.h).</summary>
    public static unsafe class NIS
    {
        private static void* s_setOptions;
        private static void* s_getState;

        public static Result slNISSetOptions(ViewportHandle* viewport, NISOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureNIS, "slNISSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, NISOptions*, Result>)s_setOptions)(viewport, options);
        }

        public static Result slNISGetState(ViewportHandle* viewport, NISState* state)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureNIS, "slNISGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, NISState*, Result>)s_getState)(viewport, state);
        }
    }
}
