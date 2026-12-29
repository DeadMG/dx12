using System;
using System.Collections.Generic;
using Util;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12
{
    internal class StateObjectProperties : IDisposable
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly Dictionary<string, byte[]> shaderIdCache = new Dictionary<string, byte[]>();
        private readonly ID3D12StateObjectProperties properties;

        public StateObjectProperties(ID3D12StateObject obj)
        {
            properties = disposeTracker.Track(obj.QueryInterface<ID3D12StateObjectProperties>());
        }

        public unsafe byte[] Get(string exportName)
        {
            if (!shaderIdCache.ContainsKey(exportName))
            {
                shaderIdCache[exportName] = new Span<byte>((void*)properties.GetShaderIdentifier(exportName), IdentifierSize).ToArray(); ;
            }

            return shaderIdCache[exportName];
        }

        public const int IdentifierSize = 32; // D3D12_RAYTRACING_SHADER_IDENTIFIER_SIZE_IN_BYTES

        public void Dispose()
        {
            disposeTracker.Dispose();
        }
    }
}
