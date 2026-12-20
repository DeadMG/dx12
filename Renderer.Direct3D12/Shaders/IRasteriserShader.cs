using System;

namespace Renderer.Direct3D12.Shaders
{
    internal interface IRasteriserShader : IDisposable
    {
        Vortice.Direct3D12.ID3D12RootSignature RootSignature { get; }
        byte[] DXIL { get; }
    }
}
