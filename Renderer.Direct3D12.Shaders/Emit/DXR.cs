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
using Vortice.Direct3D12;

namespace Renderer.Direct3D12.{path} 
{{
    internal class {result.PrimaryName.ToIdentifier()} : ILibrary 
    {{
        private readonly DisposeTracker disposeTracker = new DisposeTracker();
        private readonly ID3D12RootSignature signature;

        public {result.PrimaryName}(ID3D12Device device) 
        {{
            var parameters = new List<RootParameter1>();
            {ConstantParameter(constant, typeLookup)}

            var flags = RootSignatureFlags.LocalRootSignature;
            signature = disposeTracker.Track(device.CreateRootSignature(new RootSignatureDescription1(flags, parameters.ToArray()))).Name(""{path}.{result.PrimaryName} signature"");
        }}

        public StateSubObject[] CreateStateObjects()
        {{
            var signatureSubobject = new StateSubObject(new LocalRootSignature(signature));

            return [
                new StateSubObject(new DxilLibraryDescription(dxil,
                     new ExportDescription(""{result.PrimaryName}""))),
                signatureSubobject,
                new StateSubObject(new SubObjectToExportsAssociation(signatureSubobject, ""{result.PrimaryName}"")),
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
            return $"parameters.Add(new RootParameter1(new RootConstants(0, 0, (uint)Marshal.SizeOf<Shaders.Data.{typeLookup[constant.Type!.Name]}>() / 4), ShaderVisibility.All));";
        }
    }
}
