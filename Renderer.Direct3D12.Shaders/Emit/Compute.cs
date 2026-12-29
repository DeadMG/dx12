using System;
using System.Collections.Generic;
using System.Linq;

namespace Renderer.Direct3D12.Shaders.Emit
{
    internal class Compute
    {
        public string GenerateShader(CompilationResult result, Dictionary<string, string> typeLookup)
        {
            var constant = result.Inputs.SingleOrDefault(x => x.BindType == BindType.ConstantBuffer);
            var location = String.Join(".", result.Components);
            var name = result.PrimaryName.ToIdentifier();

            return @$"using System.Collections.Generic;
using Util;
using System.Runtime.InteropServices;
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.{location} {{
    internal class {name} : IComputeShader {{
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly ID3D12PipelineState pipelineState;
        private readonly ID3D12RootSignature signature;

        public {name}(ID3D12Device device) 
        {{
            var parameters = new List<RootParameter1>();
            {ConstantParameter(constant, typeLookup)}

            signature = disposeTracker.Track(device.CreateRootSignature(new RootSignatureDescription1(RootSignatureFlags.ConstantBufferViewShaderResourceViewUnorderedAccessViewHeapDirectlyIndexed, parameters.ToArray()))).Name(""{location}.{name} signature"");
            pipelineState = disposeTracker.Track(device.CreateComputePipelineState(new ComputePipelineStateDescription
            {{
                ComputeShader = dxil,
                RootSignature = signature,
                Flags = PipelineStateFlags.None,
                NodeMask = 0
            }}));
        }}

        public ID3D12PipelineState PipelineState => pipelineState;
        public ID3D12RootSignature RootSignature => signature;

        public void Dispose()
        {{
            disposeTracker.Dispose();
        }}

        private static readonly byte[] dxil = [{String.Join(",", result.DXIL.Select(s => s.ToString("0")))}];
    }}
}}";
        }

        private string ConstantParameter(BoundInput? constant, Dictionary<string, string> typeLookup)
        {
            if (constant == null) return "// no constant parameter";
            return $"parameters.Add(new RootParameter1(new RootConstants(0, 0, (uint)Marshal.SizeOf<Shaders.Data.{typeLookup[constant.Type.Name]}>() / 4), ShaderVisibility.All));";
        }
    }
}
