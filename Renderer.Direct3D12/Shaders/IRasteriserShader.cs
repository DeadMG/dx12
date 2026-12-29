using System;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.Shaders
{
    internal interface IRasteriserShader : IDisposable
    {
        ID3D12RootSignature RootSignature { get; }
        byte[] DXIL { get; }
    }
}
