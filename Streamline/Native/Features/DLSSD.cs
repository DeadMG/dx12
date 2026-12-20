using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Streamline.Native.Features
{
    public enum DLSSDPreset : uint
    {
        /// <summary>Default behavior, may or may not change after OTA</summary>
        eDefault,
        ePresetD = 4,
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

    public enum DLSSDNormalRoughnessMode : uint
    {
        /// <summary>Normal and roughness in separate textures (kBufferTypeNormals and kBufferTypeRoughness)</summary>
        eUnpacked,
        /// <summary>Normal and roughness packed into one texture (kBufferTypeNormalRoughness, roughness in alpha)</summary>
        ePacked,
        eCount
    }

    /// <summary>sl::DLSSDOptions (sl_dlss_d.h): DLSS Ray Reconstruction options.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct DLSSDOptions : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x0ad87504, 0x774e, 0x4bf3, 0x96, 0x33, 0xa4, 0x4d, 0x1f, 0x7f, 0x9c, 0xb8);
        public static uint StructVersion => Consts.kStructVersion3;

        public BaseStructure Base;
        /// <summary>Specifies which mode should be used</summary>
        public DLSSMode mode = DLSSMode.eOff;
        /// <summary>Specifies output (final) target width</summary>
        public uint outputWidth = Consts.INVALID_UINT;
        /// <summary>Specifies output (final) target height</summary>
        public uint outputHeight = Consts.INVALID_UINT;
        /// <summary>Specifies sharpening level in range [0,1]</summary>
        public float sharpness = 0.0f;
        /// <summary>Specifies pre-exposure value</summary>
        public float preExposure = 1.0f;
        /// <summary>Specifies exposure scale value</summary>
        public float exposureScale = 1.0f;
        /// <summary>Specifies if tagged color buffers are full HDR or not</summary>
        public Boolean colorBuffersHDR = Boolean.eTrue;
        /// <summary>Specifies if indicator on screen should invert axis</summary>
        public Boolean indicatorInvertAxisX = Boolean.eFalse;
        public Boolean indicatorInvertAxisY = Boolean.eFalse;
        /// <summary>Specifies which way normal and roughness are provided</summary>
        public DLSSDNormalRoughnessMode normalRoughnessMode = DLSSDNormalRoughnessMode.eUnpacked;
        /// <summary>Row major matrix from world space to camera view space (needed for normals in world space)</summary>
        public Matrix4x4 worldToCameraView;
        /// <summary>Row major matrix from camera view space to world space</summary>
        public Matrix4x4 cameraViewToWorld;
        /// <summary>Specifies whether to enable alpha upscaling</summary>
        public Boolean alphaUpscalingEnabled = Boolean.eFalse;
        /// <summary>Presets for each mode</summary>
        public DLSSDPreset dlaaPreset = DLSSDPreset.eDefault;
        public DLSSDPreset qualityPreset = DLSSDPreset.eDefault;
        public DLSSDPreset balancedPreset = DLSSDPreset.eDefault;
        public DLSSDPreset performancePreset = DLSSDPreset.eDefault;
        public DLSSDPreset ultraPerformancePreset = DLSSDPreset.eDefault;
        public DLSSDPreset ultraQualityPreset = DLSSDPreset.eDefault;

        public DLSSDOptions() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DLSSDOptimalSettings : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xfbd0c637, 0xa28f, 0x41f2, 0xbc, 0x91, 0xb4, 0x21, 0xfa, 0xee, 0x8e, 0x1e);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public uint optimalRenderWidth;
        public uint optimalRenderHeight;
        public float optimalSharpness;
        public uint renderWidthMin;
        public uint renderHeightMin;
        public uint renderWidthMax;
        public uint renderHeightMax;

        public DLSSDOptimalSettings() { Base = new(StructType, StructVersion); }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DLSSDState : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x71873c14, 0xf8ca, 0x4767, 0x9e, 0xaf, 0x3b, 0x43, 0x93, 0xea, 0x98, 0xfa);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public ulong estimatedVRAMUsageInBytes;

        public DLSSDState() { Base = new(StructType, StructVersion); }
    }

    /// <summary>DLSS Ray Reconstruction feature functions (sl_dlss_d.h), for <see cref="Feature.kFeatureDLSS_RR"/>.</summary>
    public static unsafe class DLSSD
    {
        private static void* s_getOptimalSettings;
        private static void* s_getState;
        private static void* s_setOptions;

        public static Result slDLSSDGetOptimalSettings(DLSSDOptions* options, DLSSDOptimalSettings* settings)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS_RR, "slDLSSDGetOptimalSettings"u8, ref s_getOptimalSettings);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<DLSSDOptions*, DLSSDOptimalSettings*, Result>)s_getOptimalSettings)(options, settings);
        }

        public static Result slDLSSDGetState(ViewportHandle* viewport, DLSSDState* state)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS_RR, "slDLSSDGetState"u8, ref s_getState);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DLSSDState*, Result>)s_getState)(viewport, state);
        }

        public static Result slDLSSDSetOptions(ViewportHandle* viewport, DLSSDOptions* options)
        {
            var r = FeatureFunction.Resolve(Feature.kFeatureDLSS_RR, "slDLSSDSetOptions"u8, ref s_setOptions);
            if (r != Result.eOk) return r;
            return ((delegate* unmanaged<ViewportHandle*, DLSSDOptions*, Result>)s_setOptions)(viewport, options);
        }
    }
}
