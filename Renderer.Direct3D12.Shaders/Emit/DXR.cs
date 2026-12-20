using System;
using System.Collections.Generic;
using System.Linq;

namespace Renderer.Direct3D12.Shaders.Emit
{
    public class DXR
    {
        public string GenerateLibrary(CompilationResult result, Dictionary<string, string> typeLookup)
        {
            var constant = result.Inputs.SingleOrDefault(x => x.BindType == BindType.ConstantBuffer);
            var path = String.Join(".", result.Components);

            return $@"using System.Collections.Generic;
using Util;
using System.Runtime.InteropServices;

namespace Renderer.Direct3D12.{path} 
{{
    internal class {result.PrimaryName.ToIdentifier()} : ILibrary 
    {{
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly Vortice.Direct3D12.ID3D12RootSignature signature;

        public {result.PrimaryName}(Vortice.Direct3D12.ID3D12Device10 device) 
        {{
            var parameters = new List<Vortice.Direct3D12.RootParameter1>();
            {ConstantParameter(constant, typeLookup)}

            var flags = Vortice.Direct3D12.RootSignatureFlags.LocalRootSignature;
            signature = disposeTracker.Track(device.CreateRootSignature(new Vortice.Direct3D12.RootSignatureDescription1(flags, parameters.ToArray()))).Name(""{path}.{result.PrimaryName} signature"");
        }}

        public Vortice.Direct3D12.StateSubObject[] CreateStateObjects()
        {{
            var signatureSubobject = new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.LocalRootSignature(signature));

            return [
                new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.DxilLibraryDescription(dxil,
                     new Vortice.Direct3D12.ExportDescription(""{result.PrimaryName}""))),
                signatureSubobject,
                new Vortice.Direct3D12.StateSubObject(new Vortice.Direct3D12.SubObjectToExportsAssociation(signatureSubobject, ""{result.PrimaryName}"")),
            ];
        }}

        public string Export => ""{result.PrimaryName}"";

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
            return $"parameters.Add(new Vortice.Direct3D12.RootParameter1(new Vortice.Direct3D12.RootConstants(0, 0, (uint)Marshal.SizeOf<Shaders.Data.{typeLookup[constant.Type!.Name]}>() / 4), Vortice.Direct3D12.ShaderVisibility.All));";
        }
    }
}
