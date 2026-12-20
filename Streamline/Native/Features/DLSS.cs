using System;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum DLSSMode : uint
    {
        eOff,
        eMaxPerformance,
        eBalanced,
        eMaxQuality,
        eUltraPerformance,
        eUltraQuality,
        eDLAA,
        eCount,
    }

    public enum DLSSPreset : uint
    {
        /// <summary>Default behavior, may or may not change after OTA</summary>
        eDefault,
        ePresetE = 5,
        ePresetF = 6,
        ePresetG = 7,
        ePresetH = 8,
        ePresetI = 9,
        ePresetJ = 10,
        ePresetK = 11,
        ePresetL = 12,
        ePresetM = 13,
        ePresetN = 14,
        ePresetO = 15,
        eCount
    }

    /// <summary>sl::DLSSOptions (sl_dlss.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DLSSOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x6ac826e4, 0x4c61, 0x4101, 0xa9, 0x2d, 0x63, 0x8d, 0x42, 0x10, 0x57, 0xb8);
        public static uint StructVersion => Consts.kStructVersion3;

        public BaseStructure Base;
        /// <summary>Specifies which mode should be used</summary>
        public DLSSMode mode = DLSSMode.eOff;
        /// <summary>Specifies output (final) target width</summary>
        public uint outputWidth = Consts.INVALID_UINT;
        /// <summary>Specifies output (final) target height</summary>
        public uint outputHeight = Consts.INVALID_UINT;
        /// <summary>Deprecated: sharpening is not supported</summary>
        public float sharpness = 0.0f;
        /// <summary>Specifies pre-exposure value</summary>
        public float preExposure = 1.0f;
        /// <summary>Specifies exposure scale value</summary>
        public float exposureScale = 1.0f;
        /// <summary>Specifies if tagged color buffers are full HDR or not (DLSS in HDR pipeline is strongly recommended)</summary>
        public Boolean colorBuffersHDR = Boolean.eTrue;
        /// <summary>Specifies if indicator on screen should invert axis</summary>
        public Boolean indicatorInvertAxisX = Boolean.eFalse;
        public Boolean indicatorInvertAxisY = Boolean.eFalse;
        /// <summary>Presets for each mode</summary>
        public DLSSPreset dlaaPreset = DLSSPreset.eDefault;
        public DLSSPreset qualityPreset = DLSSPreset.eDefault;
        public DLSSPreset balancedPreset = DLSSPreset.eDefault;
        public DLSSPreset performancePreset = DLSSPreset.eDefault;
        public DLSSPreset ultraPerformancePreset = DLSSPreset.eDefault;
        public DLSSPreset ultraQualityPreset = DLSSPreset.eDefault;
        /// <summary>Specifies if the setting for AutoExposure is enabled</summary>
        public Boolean useAutoExposure = Boolean.eFalse;
        /// <summary>Specifies whether to enable alpha upscaling</summary>
        public Boolean alphaUpscalingEnabled = Boolean.eFalse;

        public DLSSOptions() { Base = new(StructType, StructVersion); }
    }

    /// <summary>sl::DLSSOptimalSettings: optimal render resolution for a given <see cref="DLSSOptions"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DLSSOptimalSettings : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xef1d0957, 0xfd58, 0x4df7, 0xb5, 0x4, 0x8b, 0x69, 0xd8, 0xaa, 0x6b, 0x76);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public uint optimalRenderWidth;
        public uint optimalRenderHeight;
        public float optimalSharpness;
        public uint renderWidthMin;
        public uint renderHeightMin;
        public uint renderWidthMax;
        public uint renderHeightMax;

        public DLSSOptimalSettings() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DLSSState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x9366b056, 0x8c01, 0x463c, 0xbb, 0x91, 0xe6, 0x87, 0x82, 0x63, 0x6c, 0xe9);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public ulong estimatedVRAMUsageInBytes;

        public DLSSState() { Base = new(StructType, StructVersion); }
    }

    /// <summary>DLSS Super Resolution feature functions (sl_dlss.h).</summary>
    public static unsafe class DLSS
    {
        private static void* s_getOptimalSettings;
        private static void* s_getState;
        private static void* s_setOptions;

        public static Result slDLSSGetOptimalSettings(DLSSOptions* options, DLSSOptimalSettings* settings)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS, "slDLSSGetOptimalSettings"u8, ref s_getOptimalSettings);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<DLSSOptions*, DLSSOptimalSettings*, Result>)s_getOptimalSettings)(options, settings);
        }

        public static Result slDLSSGetState(ViewportHandle* viewport, DLSSState* state)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS, "slDLSSGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DLSSState*, Result>)s_getState)(viewport, state);
        }

        public static Result slDLSSSetOptions(ViewportHandle* viewport, DLSSOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS, "slDLSSSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DLSSOptions*, Result>)s_setOptions)(viewport, options);
        }
    }
}
