using System;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
using System.Text;
using Streamline.Native;

namespace Streamline
{
    /// <summary>Managed options for <see cref="StreamlineSession"/>; mirrors <see cref="Preferences"/>.</summary>
    public sealed class StreamlineOptions
    {
        /// <summary>Features to load. If empty, no features are loaded.</summary>
        public IReadOnlyList<Feature> Features { get; init; } = [];

        /// <summary>Absolute paths to search for plugins; first has the highest priority. Defaults to the app directory.</summary>
        public IReadOnlyList<string> PluginPaths { get; init; } = [AppContext.BaseDirectory];

        /// <summary>Absolute path to store logs in, or null to disable logging to a file.</summary>
        public string? LogPath { get; init; }

        public LogLevel LogLevel { get; init; } = LogLevel.eDefault;

        public bool ShowConsole { get; init; }

        public PreferenceFlags Flags { get; init; } = PreferenceFlags.eDisableCLStateTracking | PreferenceFlags.eAllowOTA | PreferenceFlags.eLoadDownloadedPlugins | PreferenceFlags.eUseFrameBasedResourceTagging;

        /// <summary>Id provided by NVIDIA. If 0, <see cref="Engine"/> and <see cref="EngineVersion"/> are used instead.</summary>
        public uint ApplicationId { get; init; }

        public EngineType Engine { get; init; } = EngineType.eCustom;

        public string? EngineVersion { get; init; }

        /// <summary>Project GUID, like 'a0f57b54-1daf-4934-90ae-c4035c19df04'.</summary>
        public string? ProjectId { get; init; }

        public RenderAPI RenderAPI { get; init; } = RenderAPI.eD3D12;

        /// <summary>Receives Streamline's log messages. Called from arbitrary threads.</summary>
        public Action<LogType, string>? Log { get; init; }
    }

    /// <summary>
    /// Owns a Streamline initialisation: calls slInit on construction and slShutdown on dispose, and keeps the
    /// native strings and arrays referenced by <see cref="Preferences"/> alive in between.
    /// Only one session may exist at a time.
    /// </summary>
    public sealed unsafe class StreamlineSession : IDisposable
    {
        private static Action<LogType, string>? s_log;
        private static int s_active;

        private readonly List<IntPtr> allocations = new();
        private bool disposed;

        public StreamlineSession(StreamlineOptions options)
        {
            if (Interlocked.Exchange(ref s_active, 1) != 0)
                throw new InvalidOperationException("Streamline is already initialised.");

            try
            {
                var prefs = new Preferences
                {
                    showConsole = options.ShowConsole,
                    logLevel = options.LogLevel,
                    flags = options.Flags,
                    applicationId = options.ApplicationId,
                    engine = options.Engine,
                    renderAPI = options.RenderAPI,
                    pathToLogsAndData = options.LogPath == null ? null : (char*)AllocUtf16(options.LogPath),
                    engineVersion = options.EngineVersion == null ? null : (byte*)AllocUtf8(options.EngineVersion),
                    projectId = options.ProjectId == null ? null : (byte*)AllocUtf8(options.ProjectId),
                };

                if (options.PluginPaths.Count > 0)
                {
                    var paths = (char**)Alloc(sizeof(char*) * options.PluginPaths.Count);
                    for (int i = 0; i < options.PluginPaths.Count; i++)
                        paths[i] = (char*)AllocUtf16(options.PluginPaths[i]);
                    prefs.pathsToPlugins = paths;
                    prefs.numPathsToPlugins = (uint)options.PluginPaths.Count;
                }

                if (options.Features.Count > 0)
                {
                    var features = (Feature*)Alloc(sizeof(Feature) * options.Features.Count);
                    for (int i = 0; i < options.Features.Count; i++)
                        features[i] = options.Features[i];
                    prefs.featuresToLoad = features;
                    prefs.numFeaturesToLoad = (uint)options.Features.Count;
                }

                if (options.Log != null)
                {
                    s_log = options.Log;
                    prefs.logMessageCallback = &OnLogMessage;
                }

                SL.slInit(&prefs).ThrowIfFailed(nameof(SL.slInit));
            }
            catch
            {
                Release();
                throw;
            }
        }

        /// <summary>Tells Streamline which D3D12 device to use. Call immediately after creating the device.</summary>
        public void SetD3DDevice(IntPtr device) => SL.slSetD3DDevice((void*)device).ThrowIfFailed(nameof(SL.slSetD3DDevice));

        /// <summary>
        /// Checks if a feature is supported on the adapter with the given LUID (DXGI_ADAPTER_DESC.AdapterLuid),
        /// or in general if no LUID is given.
        /// </summary>
        public static Result IsFeatureSupported(Feature feature, long? adapterLuid = null)
        {
            var info = new AdapterInfo();
            if (adapterLuid is long luid)
            {
                info.deviceLUID = (byte*)&luid;
                info.deviceLUIDSizeInBytes = sizeof(long);
            }
            return SL.slIsFeatureSupported(feature, &info);
        }

        public static FeatureVersion GetFeatureVersion(Feature feature)
        {
            var version = new FeatureVersion();
            SL.slGetFeatureVersion(feature, &version).ThrowIfFailed(nameof(SL.slGetFeatureVersion));
            return version;
        }

        public static FeatureRequirements GetFeatureRequirements(Feature feature)
        {
            var requirements = new FeatureRequirements();
            SL.slGetFeatureRequirements(feature, &requirements).ThrowIfFailed(nameof(SL.slGetFeatureRequirements));
            return requirements;
        }

        /// <summary>Gets the frame token for a frame. Pass the frame index to keep SL's frame numbering in sync with yours.</summary>
        public static FrameToken* GetNewFrameToken(uint? frameIndex = null)
        {
            FrameToken* token = null;
            uint index = frameIndex ?? 0;
            SL.slGetNewFrameToken(&token, frameIndex.HasValue ? &index : null).ThrowIfFailed(nameof(SL.slGetNewFrameToken));
            return token;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            SL.slShutdown();
            Release();
        }

        private void Release()
        {
            s_log = null;
            foreach (var allocation in allocations)
                Marshal.FreeHGlobal(allocation);
            allocations.Clear();
            Volatile.Write(ref s_active, 0);
        }

        private IntPtr Alloc(int bytes)
        {
            var ptr = Marshal.AllocHGlobal(bytes);
            allocations.Add(ptr);
            return ptr;
        }

        private IntPtr AllocUtf16(string value)
        {
            var ptr = Marshal.StringToHGlobalUni(value);
            allocations.Add(ptr);
            return ptr;
        }

        private IntPtr AllocUtf8(string value)
        {
            var length = Encoding.UTF8.GetByteCount(value);
            var ptr = Alloc(length + 1);
            var span = new Span<byte>((void*)ptr, length + 1);
            Encoding.UTF8.GetBytes(value, span);
            span[length] = 0;
            return ptr;
        }

        [UnmanagedCallersOnly]
        private static void OnLogMessage(LogType type, byte* message)
        {
            try
            {
                s_log?.Invoke(type, Marshal.PtrToStringUTF8((IntPtr)message) ?? string.Empty);
            }
            catch
            {
                // Exceptions must not propagate into native code.
            }
        }
    }
}
