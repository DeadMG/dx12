using System;
using System.Runtime.InteropServices;

namespace Streamline.Native
{
    /// <summary>
    /// The Streamline core API exported by sl.interposer.dll (sl_core_api.h). Feature-specific functions are
    /// obtained through <see cref="slGetFeatureFunction"/>; see the classes in Streamline.Native.Features.
    /// </summary>
    public static unsafe partial class SL
    {
        public const string Library = "sl.interposer.dll";

        /// <summary>
        /// Initializes the SL module. Call this method when the game is initializing.
        /// SL keeps a copy of the preferences. This method is NOT thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slInit(Preferences* pref, ulong sdkVersion = Consts.kSDKVersion);

        /// <summary>Shuts down the SL module. This method is NOT thread safe.</summary>
        [LibraryImport(Library)]
        public static partial Result slShutdown();

        /// <summary>
        /// Checks if a specific feature is supported or not.
        /// If adapter info is null SL will return general feature compatibility with the OS, installed drivers or any
        /// other requirements not directly related to the adapter. This method is NOT thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slIsFeatureSupported(Feature feature, AdapterInfo* adapterInfo);

        /// <summary>
        /// Checks if specified feature is loaded or not. All requested features are loaded by default and have to be
        /// unloaded explicitly if needed. NOT thread safe; requires the device to be created first.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slIsFeatureLoaded(Feature feature, bool* loaded);

        /// <summary>
        /// Sets the specified feature to either loaded or unloaded state. No other DXGI/D3D APIs should be invoked in
        /// parallel, so flush the pipeline first. NOT thread safe; requires the device to be created first.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slSetFeatureLoaded(Feature feature, [MarshalAs(UnmanagedType.U1)] bool loaded);

        /// <summary>
        /// Tags resources for a frame. Requires <see cref="PreferenceFlags.eUseFrameBasedResourceTagging"/>.
        /// Pass null tags to remove them. cmdBuffer is optional if all tags are null or eValidUntilPresent.
        /// GPU work producing the tagged content must be submitted before cmdBuffer executes. Thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slSetTagForFrame(FrameToken* frame, ViewportHandle* viewport, ResourceTag* resources, uint numResources, void* cmdBuffer);

        /// <summary>Deprecated in favour of <see cref="slSetTagForFrame"/>. Tags resources globally.</summary>
        [Obsolete("Use slSetTagForFrame and set PreferenceFlags.eUseFrameBasedResourceTagging.")]
        [LibraryImport(Library)]
        public static partial Result slSetTag(ViewportHandle* viewport, ResourceTag* tags, uint numTags, void* cmdBuffer);

        /// <summary>Sets common constants (SL keeps a copy). Thread safe; requires the device to be created first.</summary>
        [LibraryImport(Library)]
        public static partial Result slSetConstants(Constants* values, FrameToken* frame, ViewportHandle* viewport);

        /// <summary>Returns a feature's requirements. Must be called after init. NOT thread safe.</summary>
        [LibraryImport(Library)]
        public static partial Result slGetFeatureRequirements(Feature feature, FeatureRequirements* requirements);

        /// <summary>Returns a feature's version. Must be called after init. Thread safe.</summary>
        [LibraryImport(Library)]
        public static partial Result slGetFeatureVersion(Feature feature, FeatureVersion* version);

        /// <summary>
        /// Explicitly allocates resources for an instance of the specified feature. cmdBuffer can be null if not needed.
        /// NOT thread safe; requires the device to be created first.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slAllocateResources(void* cmdBuffer, Feature feature, ViewportHandle* viewport);

        /// <summary>
        /// Frees resources for an instance of the specified feature. If slEvaluateFeature is pending on a command list,
        /// that command list must be flushed first. NOT thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slFreeResources(Feature feature, ViewportHandle* viewport);

        /// <summary>
        /// Evaluates a feature: marks where in the pipeline it is injected. inputs are the chained structures
        /// (viewport, tags, constants etc). Frame and viewport must match whatever was used to set options and
        /// constants. NOT thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slEvaluateFeature(Feature feature, FrameToken* frame, BaseStructure** inputs, uint numInputs, void* cmdBuffer);

        /// <summary>
        /// Upgrades a basic D3D or DXGI interface to an SL proxy, in place. Only for manual hooking or 3rd party SDKs
        /// which bypass SL. Call IMMEDIATELY after the base interface is created.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slUpgradeInterface(void** baseInterface);

        /// <summary>Obtains the underlying D3D or DXGI interface from an SL proxy.</summary>
        [LibraryImport(Library)]
        public static partial Result slGetNativeInterface(void* proxyInterface, void** baseInterface);

        /// <summary>
        /// Gets a feature's function by name (see sl_$feature.h). Must be called AFTER the device is set with
        /// slSetD3DDevice. Thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slGetFeatureFunction(Feature feature, byte* functionName, void** function);

        /// <summary>
        /// Gets a unique frame token. frameIndex is optional; if null SL's internal frame counting is used.
        /// Thread safe.
        /// </summary>
        [LibraryImport(Library)]
        public static partial Result slGetNewFrameToken(FrameToken** token, uint* frameIndex);

        /// <summary>Specifies which D3D device should be used. Call IMMEDIATELY after the main device is created.</summary>
        [LibraryImport(Library)]
        public static partial Result slSetD3DDevice(void* d3dDevice);
    }
}
