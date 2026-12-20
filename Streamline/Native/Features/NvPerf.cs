using System;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum NvPerfMode : uint
    {
        eOff,
        eOn,
        eCount
    }

    /// <summary>sl::NvPerfConstants (sl_nvperf.h), passed to slEvaluateFeature(kFeatureNvPerf, ...).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct NvPerfConstants : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x29df7fe0, 0x273a, 0x4d72, 0xb4, 0x81, 0x2d, 0xc8, 0x23, 0xd5, 0xb1, 0xad);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public NvPerfMode mode = NvPerfMode.eOff;

        public NvPerfConstants() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct NvPerfSettings : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x39df7fe0, 0x283a, 0x4d72, 0xb4, 0x81, 0x2d, 0xc8, 0x23, 0xd5, 0xb1, 0xad);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;

        public NvPerfSettings() { Base = new(StructType, StructVersion); }
    }
}
