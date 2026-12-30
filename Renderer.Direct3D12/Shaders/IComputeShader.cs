using System;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.Shaders
{
    internal interface IComputeShader : IDisposable
    {
        ID3D12PipelineState PipelineState { get; }
        ID3D12RootSignature RootSignature { get; }
    }
}
