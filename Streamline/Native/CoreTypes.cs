using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Streamline.Native
{
    /// <summary>sl::Version (sl_version.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Version
    {
        public uint major;
        public uint minor;
        public uint build;

        public Version(uint major, uint minor, uint build)
        {
            this.major = major;
            this.minor = minor;
            this.build = build;
        }

        public override readonly string ToString() => $"{major}.{minor}.{build}";
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct uint2
    {
        public uint x;
        public uint y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct uint3
    {
        public uint x;
        public uint y;
        public uint z;
    }

    /// <summary>sl::Extent (sl_consts.h).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Extent
    {
        public uint top;
        public uint left;
        public uint width;
        public uint height;

        public Extent(uint top, uint left, uint width, uint height)
        {
            this.top = top;
            this.left = left;
            this.width = width;
            this.height = height;
        }

        public readonly bool IsSet => width != 0 && height != 0;
    }

    /// <summary>sl::ResourceAllocationDesc, passed to <see cref="Preferences.allocateCallback"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct ResourceAllocationDesc : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xbb57e5, 0x49a2, 0x4c23, 0xa5, 0x19, 0xab, 0x92, 0x86, 0xe7, 0x40, 0x14);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Indicates the type of resource</summary>
        public ResourceType type = ResourceType.eTex2d;
        /// <summary>D3D12_RESOURCE_DESC/VkImageCreateInfo/VkBufferCreateInfo</summary>
        public void* desc;
        /// <summary>Initial state as D3D12_RESOURCE_STATES or VkMemoryPropertyFlags</summary>
        public uint state;
        /// <summary>CD3DX12_HEAP_PROPERTIES or nullptr</summary>
        public void* heap;

        public ResourceAllocationDesc() { Base = new(StructType, StructVersion); }
    }

    /// <summary>sl::SubresourceRange (Vulkan only).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct SubresourceRange : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x8d4c316c, 0xd402, 0x4524, 0x89, 0xa7, 0x14, 0xe7, 0x9e, 0x63, 0x8e, 0x3a);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public uint aspectMask;
        public uint baseMipLevel;
        public uint levelCount;
        public uint baseArrayLayer;
        public uint layerCount;

        public SubresourceRange() { Base = new(StructType, StructVersion); }
    }

    /// <summary>sl::Resource: a D3D/Vulkan resource handed to Streamline.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Resource : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x3a9d70cf, 0x2418, 0x4b72, 0x83, 0x91, 0x13, 0xf8, 0x72, 0x1c, 0x72, 0x61);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Indicates the type of resource</summary>
        public ResourceType type = ResourceType.eTex2d;
        /// <summary>ID3D11Resource/ID3D12Resource/VkBuffer/VkImage</summary>
        public void* native;
        /// <summary>vkDeviceMemory or nullptr</summary>
        public void* memory;
        /// <summary>VkImageView/VkBufferView or nullptr</summary>
        public void* view;
        /// <summary>State as D3D12_RESOURCE_STATES or VkImageLayout. IMPORTANT: State is MANDATORY and needs to be correct when tagged resources are actually used.</summary>
        public uint state = uint.MaxValue;
        /// <summary>Width in pixels</summary>
        public uint width;
        /// <summary>Height in pixels</summary>
        public uint height;
        /// <summary>Native format</summary>
        public uint nativeFormat;
        /// <summary>Number of mip-map levels</summary>
        public uint mipLevels;
        /// <summary>Number of arrays</summary>
        public uint arrayLayers;
        /// <summary>Virtual address on GPU (if applicable)</summary>
        public ulong gpuVirtualAddress;
        /// <summary>VkImageCreateFlags</summary>
        public uint flags;
        /// <summary>VkImageUsageFlags</summary>
        public uint usage;
        /// <summary>Reserved for internal use</summary>
        public ushort internalFlags;
        /// <summary>Reserved for internal use</summary>
        public ushort reserved;

        public Resource() { Base = new(StructType, StructVersion); }

        public Resource(ResourceType type, void* native, uint state = uint.MaxValue) : this()
        {
            this.type = type;
            this.native = native;
            this.state = state;
        }

        public Resource(ResourceType type, void* native, void* memory, void* view, uint state = uint.MaxValue) : this(type, native, state)
        {
            this.memory = memory;
            this.view = view;
        }
    }

    /// <summary>sl::ResourceTag: associates a <see cref="Resource"/> with a <see cref="BufferType"/>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct ResourceTag : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x4c6a5aad, 0xb445, 0x496c, 0x87, 0xff, 0x1a, 0xf3, 0x84, 0x5b, 0xe6, 0x53);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Resource description (null removes the tag)</summary>
        public Resource* resource;
        /// <summary>Type of the tagged buffer, one of the <see cref="BufferType"/> constants</summary>
        public uint type;
        /// <summary>The life-cycle for the tag, if resource is volatile a valid command buffer must be specified</summary>
        public ResourceLifecycle lifecycle;
        /// <summary>The area of the tagged resource to use (if using the entire resource leave as null)</summary>
        public Extent extent;

        public ResourceTag() { Base = new(StructType, StructVersion); }

        public ResourceTag(Resource* resource, uint type, ResourceLifecycle lifecycle, Extent extent = default) : this()
        {
            this.resource = resource;
            this.type = type;
            this.lifecycle = lifecycle;
            this.extent = extent;
        }
    }

    /// <summary>sl::PrecisionInfo: optional extension chained to a <see cref="ResourceTag"/> describing how to decode low precision data.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct PrecisionInfo : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x98f6e9ba, 0x8d16, 0x4831, 0xa8, 0x2, 0x4d, 0x3b, 0x52, 0xff, 0x26, 0xbf);
        public static uint StructVersion => Consts.kStructVersion1;

        public enum PrecisionFormula : uint
        {
            /// <summary>hi = lo, essentially no conversion is done</summary>
            eNoTransform = 0,
            /// <summary>hi = lo * scale + bias</summary>
            eLinearTransform,
        }

        public BaseStructure Base;
        public PrecisionFormula conversionFormula = PrecisionFormula.eNoTransform;
        public float bias = 0.0f;
        public float scale = 1.0f;

        public PrecisionInfo() { Base = new(StructType, StructVersion); }

        public PrecisionInfo(PrecisionFormula formula, float bias, float scale) : this()
        {
            conversionFormula = formula;
            this.bias = bias;
            this.scale = scale;
        }
    }

    /// <summary>sl::APIError, passed to <see cref="DLSSGOptions.onErrorCallback"/>. Holds an HRESULT (D3D) or VkResult.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct APIError
    {
        public int hres;
        public readonly int vkRes => hres;
    }

    /// <summary>sl::Preferences, passed to slInit. See <see cref="StreamlineSession"/> for a managed wrapper that owns the strings.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct Preferences : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x1ca10965, 0xbf8e, 0x432b, 0x8d, 0xa1, 0x67, 0x16, 0xd8, 0x79, 0xfb, 0x14);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Optional - In non-production builds it is useful to enable debugging console window</summary>
        public bool showConsole = false;
        /// <summary>Optional - Various logging levels</summary>
        public LogLevel logLevel = LogLevel.eDefault;
        /// <summary>Optional - Absolute paths (wchar_t*) to locations where to look for plugins, first path in the list has the highest priority</summary>
        public char** pathsToPlugins;
        /// <summary>Optional - Number of paths to search</summary>
        public uint numPathsToPlugins;
        /// <summary>Optional - Absolute path (wchar_t*) to location where logs and other data should be stored. Null disables logging to a file.</summary>
        public char* pathToLogsAndData;
        /// <summary>Optional - Allows resource allocation tracking on the host side</summary>
        public delegate* unmanaged<ResourceAllocationDesc*, void*, Resource> allocateCallback;
        /// <summary>Optional - Allows resource deallocation tracking on the host side</summary>
        public delegate* unmanaged<Resource*, void*, void> releaseCallback;
        /// <summary>Optional - Allows log message tracking including critical errors if they occur. Message is a UTF-8 const char*.</summary>
        public delegate* unmanaged<LogType, byte*, void> logMessageCallback;
        /// <summary>Optional - Flags used to enable or disable advanced options</summary>
        public PreferenceFlags flags = PreferenceFlags.eDisableCLStateTracking | PreferenceFlags.eAllowOTA | PreferenceFlags.eLoadDownloadedPlugins;
        /// <summary>Required - Features to load (assuming appropriate plugins are found), if not specified NO features will be loaded by default</summary>
        public Feature* featuresToLoad;
        /// <summary>Required - Number of features to load, only used when list is not a null pointer</summary>
        public uint numFeaturesToLoad;
        /// <summary>Optional - Id provided by NVIDIA, if not specified then engine type and version are required</summary>
        public uint applicationId;
        /// <summary>Optional - Type of the rendering engine used, if not specified then applicationId is required</summary>
        public EngineType engine = EngineType.eCustom;
        /// <summary>Optional - Version of the rendering engine used (UTF-8 const char*)</summary>
        public byte* engineVersion;
        /// <summary>Optional - GUID (like for example 'a0f57b54-1daf-4934-90ae-c4035c19df04') as UTF-8 const char*</summary>
        public byte* projectId;
        /// <summary>Optional - Which rendering API host is planning to use</summary>
        public RenderAPI renderAPI = RenderAPI.eD3D12;

        public Preferences() { Base = new(StructType, StructVersion); }
    }

    /// <summary>
    /// sl::FrameToken. Opaque: Streamline owns these and hands out pointers from slGetNewFrameToken, which are then
    /// passed back by pointer. Never construct or copy one.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FrameToken
    {
        public static Guid StructType { get; } = new(0x830a0f35, 0xdb84, 0x4171, 0xa8, 0x4, 0x59, 0xb2, 0x6, 0x49, 0x9b, 0x18);
    }

    /// <summary>sl::ViewportHandle: unique id (can be viewport id | instance id etc.).</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct ViewportHandle : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x171b6435, 0x9b3c, 0x4fc8, 0x99, 0x94, 0xfb, 0xe5, 0x25, 0x69, 0xaa, 0xa4);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        public uint value = uint.MaxValue;

        public ViewportHandle() { Base = new(StructType, StructVersion); }
        public ViewportHandle(uint value) : this() { this.value = value; }

        public static implicit operator uint(ViewportHandle handle) => handle.value;
    }

    /// <summary>sl::FeatureRequirements, filled in by slGetFeatureRequirements.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct FeatureRequirements : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x66714097, 0xac6d, 0x4bc6, 0x89, 0x15, 0x1e, 0xf, 0x55, 0xa6, 0xb6, 0x1f);
        public static uint StructVersion => Consts.kStructVersion2;

        public BaseStructure Base;
        /// <summary>Various Flags</summary>
        public FeatureRequirementFlags flags;
        /// <summary>Feature will create this many CPU threads</summary>
        public uint maxNumCPUThreads;
        /// <summary>Feature supports only this many viewports</summary>
        public uint maxNumViewports;
        /// <summary>Required buffer tags</summary>
        public uint numRequiredTags;
        /// <summary>Required buffer tags (<see cref="BufferType"/> values)</summary>
        public uint* requiredTags;
        /// <summary>OS and optional driver versions</summary>
        public Version osVersionDetected;
        public Version osVersionRequired;
        public Version driverVersionDetected;
        public Version driverVersionRequired;
        /// <summary>Vulkan specific bits</summary>
        public uint vkNumComputeQueuesRequired;
        public uint vkNumGraphicsQueuesRequired;
        public uint vkNumDeviceExtensions;
        public byte** vkDeviceExtensions;
        public uint vkNumInstanceExtensions;
        public byte** vkInstanceExtensions;
        public uint vkNumFeatures12;
        public byte** vkFeatures12;
        public uint vkNumFeatures13;
        public byte** vkFeatures13;
        /// <summary>Version 2 members</summary>
        public uint vkNumOpticalFlowQueuesRequired;

        public FeatureRequirements() { Base = new(StructType, StructVersion); }

        public readonly ReadOnlySpan<uint> RequiredTags => new(requiredTags, (int)numRequiredTags);
    }

    /// <summary>sl::FeatureVersion, filled in by slGetFeatureVersion.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct FeatureVersion : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x6d5b51f0, 0x76b, 0x486d, 0x99, 0x95, 0x5a, 0x56, 0x10, 0x43, 0xf5, 0xc1);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>SL version</summary>
        public Version versionSL;
        /// <summary>NGX version (if feature is using NGX, null otherwise)</summary>
        public Version versionNGX;

        public FeatureVersion() { Base = new(StructType, StructVersion); }
    }

    /// <summary>sl::AdapterInfo: identifies the adapter to check in slIsFeatureSupported.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct AdapterInfo : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0x677315f, 0xa746, 0x4492, 0x9f, 0x42, 0xcb, 0x61, 0x42, 0xc9, 0xc3, 0xd4);
        public static uint StructVersion => Consts.kStructVersion1;

        public BaseStructure Base;
        /// <summary>Adapter LUID (DXGI_ADAPTER_DESC::AdapterLuid)</summary>
        public byte* deviceLUID;
        public uint deviceLUIDSizeInBytes;
        /// <summary>Vulkan Specific, if specified LUID will be ignored</summary>
        public void* vkPhysicalDevice;

        public AdapterInfo() { Base = new(StructType, StructVersion); }
    }

    /// <summary>
    /// sl::Constants: common per-frame constants. All matrices are row major (System.Numerics layout) and must NOT
    /// contain TAA jitter; the jitter goes in <see cref="jitterOffset"/>.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Constants : IStreamlineStruct
    {
        public static Guid StructType { get; } = new(0xdcd35ad7, 0x4e4a, 0x4bad, 0xa9, 0xc, 0xe0, 0xc4, 0x9e, 0xb2, 0x3a, 0xfe);
        public static uint StructVersion => Consts.kStructVersion2;

        private static readonly Vector2 InvalidFloat2 = new(Consts.INVALID_FLOAT);
        private static readonly Vector3 InvalidFloat3 = new(Consts.INVALID_FLOAT);

        public BaseStructure Base;
        /// <summary>Specifies matrix transformation from the camera view to the clip space.</summary>
        public Matrix4x4 cameraViewToClip;
        /// <summary>Specifies matrix transformation from the clip space to the camera view space.</summary>
        public Matrix4x4 clipToCameraView;
        /// <summary>Optional - Specifies matrix transformation describing lens distortion in clip space.</summary>
        public Matrix4x4 clipToLensClip;
        /// <summary>Specifies matrix transformation from the current clip to the previous clip space.</summary>
        public Matrix4x4 clipToPrevClip;
        /// <summary>Specifies matrix transformation from the previous clip to the current clip space.</summary>
        public Matrix4x4 prevClipToClip;
        /// <summary>Specifies pixel space jitter offset</summary>
        public Vector2 jitterOffset = InvalidFloat2;
        /// <summary>Specifies scale factors used to normalize motion vectors (so the values are in [-1,1] range)</summary>
        public Vector2 mvecScale = InvalidFloat2;
        /// <summary>Optional - Specifies camera pinhole offset if used.</summary>
        public Vector2 cameraPinholeOffset = InvalidFloat2;
        /// <summary>Specifies camera position in world space.</summary>
        public Vector3 cameraPos = InvalidFloat3;
        /// <summary>Specifies camera up vector in world space.</summary>
        public Vector3 cameraUp = InvalidFloat3;
        /// <summary>Specifies camera right vector in world space.</summary>
        public Vector3 cameraRight = InvalidFloat3;
        /// <summary>Specifies camera forward vector in world space.</summary>
        public Vector3 cameraFwd = InvalidFloat3;
        /// <summary>Specifies camera near view plane distance.</summary>
        public float cameraNear = Consts.INVALID_FLOAT;
        /// <summary>Specifies camera far view plane distance.</summary>
        public float cameraFar = Consts.INVALID_FLOAT;
        /// <summary>Specifies camera field of view in radians.</summary>
        public float cameraFOV = Consts.INVALID_FLOAT;
        /// <summary>Specifies camera aspect ratio defined as view space width divided by height.</summary>
        public float cameraAspectRatio = Consts.INVALID_FLOAT;
        /// <summary>Specifies which value represents an invalid (un-initialized) value in the motion vectors buffer</summary>
        public float motionVectorsInvalidValue = Consts.INVALID_FLOAT;
        /// <summary>Specifies if depth values are inverted (value closer to the camera is higher) or not.</summary>
        public Boolean depthInverted = Boolean.eInvalid;
        /// <summary>Specifies if camera motion is included in the MVec buffer.</summary>
        public Boolean cameraMotionIncluded = Boolean.eInvalid;
        /// <summary>Specifies if motion vectors are 3D or not.</summary>
        public Boolean motionVectors3D = Boolean.eInvalid;
        /// <summary>Specifies if previous frame has no connection to the current one (i.e. motion vectors are invalid)</summary>
        public Boolean reset = Boolean.eInvalid;
        /// <summary>Specifies if orthographic projection is used or not.</summary>
        public Boolean orthographicProjection = Boolean.eFalse;
        /// <summary>Specifies if motion vectors are already dilated or not.</summary>
        public Boolean motionVectorsDilated = Boolean.eFalse;
        /// <summary>Specifies if motion vectors are jittered or not.</summary>
        public Boolean motionVectorsJittered = Boolean.eFalse;
        /// <summary>Version 2: minimum depth difference between two objects in screen-space, in linear depth units.</summary>
        public float minRelativeLinearDepthObjectSeparation = 40.0f;

        public Constants() { Base = new(StructType, StructVersion); }
    }
}
