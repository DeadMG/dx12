using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Streamline.Native.Features
{
    public enum DirectSROptimizationType : uint
    {
        eBalanced,
        eHighQuality,
        eMaxQuality,
        eHighPerformance,
        eMaxPerformance,
        ePowerSaving,
        eMaxPowerSaving,
        eCount
    }

    [Flags]
    public enum DirectSRVariantFlags : uint
    {
        eNone = 0x0,
        eSupportsExposureScaleTexture = 0x1,
        eSupportsIgnoreHistoryMask = 0x2,
        eNative = 0x4,
        eSupportsReactiveMask = 0x8,
        eSupportsSharpness = 0x10,
        eDisallowsRegionOffsets = 0x20,
        eAll = eSupportsExposureScaleTexture | eSupportsIgnoreHistoryMask | eNative | eSupportsReactiveMask | eSupportsSharpness | eDisallowsRegionOffsets
    }

    /// <summary>sl::DirectSROptions (sl_directsr.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DirectSROptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x1ad87504, 0x774e, 0x4bf3, 0x96, 0x33, 0xa4, 0x4d, 0x1f, 0x7f, 0x9c, 0xb8);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Index of the DirectSR variant to use (see slDirectSRGetVariantInfo)</summary>
        public uint variantIndex;
        /// <summary>ID3D12CommandQueue*</summary>
        public void* pCommandQueue;
        public DirectSROptimizationType optType;
        public uint outputWidth = Consts.INVALID_UINT;
        public uint outputHeight = Consts.INVALID_UINT;
        public float sharpness = 0.0f;
        public float preExposure = 1.0f;
        public float exposureScale = 1.0f;
        public Boolean colorBuffersHDR = Boolean.eTrue;

        public DirectSROptions() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DirectSROptimalSettings : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x1bd0c637, 0xa28f, 0x41f2, 0xbc, 0x91, 0xb4, 0x21, 0xfa, 0xee, 0x8e, 0x1e);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public uint optimalRenderWidth;
        public uint optimalRenderHeight;
        public uint renderWidthMin;
        public uint renderHeightMin;
        public uint renderWidthMax;
        public uint renderHeightMax;
        /// <summary>DXGI_FORMAT</summary>
        public uint optimalColorFormat;
        /// <summary>DXGI_FORMAT</summary>
        public uint optimalDepthFormat;

        public DirectSROptimalSettings() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct DirectSRVariantInfo : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x38216184, 0x79ba, 0x48cb, 0x93, 0xf5, 0x7a, 0x8a, 0x59, 0x38, 0x2f, 0xdf);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Null-terminated variant name</summary>
        public fixed byte name[128];
        public DirectSRVariantFlags flags;
        /// <summary><see cref="DirectSROptimizationType"/> values</summary>
        public fixed uint optimizationRankings[7];
        /// <summary>DXGI_FORMAT</summary>
        public uint optimalTargetFormat;

        public DirectSRVariantInfo() { Base = new(StructType, StructVersion); }

        public readonly string Name
        {
            get
            {
                fixed (byte* p = name)
                {
                    var span = new ReadOnlySpan<byte>(p, 128);
                    var length = span.IndexOf((byte)0);
                    return Encoding.UTF8.GetString(length < 0 ? span : span[..length]);
                }
            }
        }
    }

    /// <summary>DirectSR feature functions (sl_directsr.h).</summary>
    public static unsafe class DirectSR
    {
        private static void* s_getOptimalSettings;
        private static void* s_getVariantInfo;
        private static void* s_setOptions;

        public static Result slDirectSRGetOptimalSettings(DirectSROptions* options, DirectSROptimalSettings* settings)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDirectSR, "slDirectSRGetOptimalSettings"u8, ref s_getOptimalSettings);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<DirectSROptions*, DirectSROptimalSettings*, Result>)s_getOptimalSettings)(options, settings);
        }

        /// <summary>Call with variantInfo null to get the count, then again with an array of that many entries.</summary>
        public static Result slDirectSRGetVariantInfo(uint* numVariants, DirectSRVariantInfo* variantInfo)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDirectSR, "slDirectSRGetVariantInfo"u8, ref s_getVariantInfo);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<uint*, DirectSRVariantInfo*, Result>)s_getVariantInfo)(numVariants, variantInfo);
        }

        public static Result slDirectSRSetOptions(ViewportHandle* viewport, DirectSROptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDirectSR, "slDirectSRSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DirectSROptions*, Result>)s_setOptions)(viewport, options);
        }
    }
}
