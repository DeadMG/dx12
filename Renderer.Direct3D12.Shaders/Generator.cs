using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;
using System.Text.RegularExpressions;
using Vortice.Direct3D;
using Vortice.Direct3D12.Shader;
using Vortice.Dxc;

namespace Renderer.Direct3D12.Shaders
{
    internal class Generator
    {
        private const string model = "6_6";
        private readonly IDxcCompiler compiler;
        private readonly IDxcUtils utils;

        public Generator()
        {
            compiler = Dxc.CreateDxcCompiler<IDxcCompiler>();
            utils = Dxc.CreateDxcUtils();
        }

        public IEnumerable<CompilationResult> TryLoad(string filename)
        {
            var text = File.ReadAllText(filename);
            if (text.Contains("[numthreads("))
            {
                yield return LoadShader(filename, text, EmitType.Compute, "compute");
                yield break;
            }

            var matches = Regex.Matches(text, "\\[shader\\(\"(?<type>.*)\"\\)\\]\\s+.*\\s+(?<name>.*)\\(");
            if (matches.Count > 0)
            {
                foreach (Match match in matches)
                {
                    var type = match.Groups["type"].Value;
                    var name = match.Groups["name"].Value;

                    if (type == "raygeneration" || type == "miss" || type == "closesthit" || type == "intersection")
                    {
                        yield return LoadDxil(filename, text);
                    }

                    if (type == "vertex")
                    {
                        yield return LoadShader(filename, text, EmitType.Vertex, name);
                    }

                    if (type == "pixel")
                    {
                        yield return LoadShader(filename, text, EmitType.Pixel, name);
                    }
                }

                yield break;
            }

            if (filename.EndsWith("Structured.hlsl"))
            {
                // With bindless we can no longer reflect directly on structured buffers. Instead, we will horribly fake it.
                var structNames = text.Split("\r\n", StringSplitOptions.TrimEntries).Where(s => s.StartsWith("struct ")).Select(s => s.Replace("struct ", "")).ToArray();
                var fakeText = $@"#include ""Structured.hlsl""

{string.Join("\r\n", structNames.Select((s, index) => $"StructuredBuffer<{s}> {s}buffer : register(t{index});"))}

[shader(""closesthit"")]
void ClosestHit(inout RadiancePayload payload, TriangleAttributes attrib) {{
{string.Join("\r\n", structNames.Select(s => $"fakeUse(payload, {s}buffer[0]);"))}
}}
";

                var result = LoadDxil(Path.Combine(Path.GetDirectoryName(filename)!, "fake.hlsl"), fakeText);
                yield return result with { Type = EmitType.None };
                yield break;
            }
        }

        private CompilationResult LoadShader(string filename, string text, EmitType type, string export)
        {
            var model = type == EmitType.Compute ? "cs" : type == EmitType.Pixel ? "ps" : "vs";
            using (var result = compiler.Compile(text, Arguments(model, filename, export), utils.CreateDefaultIncludeHandler()))
            {
                if (!result.GetStatus().Success)
                {
                    throw new InvalidOperationException(result.GetErrors());
                }

                using (var output = result.GetOutput(DxcOutKind.Reflection))
                using (var reflection = utils.CreateReflection<ID3D12ShaderReflection>(output))
                {
                    return new CompilationResult
                    {
                        DXIL = result.GetResult().AsBytes(),
                        Inputs = URange(0, reflection.Description.BoundResources).Select(bi => Map(new ShaderReflectionContext(reflection), reflection.GetResourceBindingDescription(bi))).ToArray(),
                        PrimaryName = export,
                        Components = Path.GetDirectoryName(filename).Split(Path.DirectorySeparatorChar).Concat([Path.GetFileNameWithoutExtension(filename)]).ToArray(),
                        Type = type,
                    };
                }
            }
        }

        private IEnumerable<uint> URange(uint start, uint count)
        {
            return Enumerable.Range((int)start, (int)count).Select(x => (uint)x);
        }

        private CompilationResult LoadDxil(string filename, string text)
        {
            using (var result = compiler.Compile(text, Arguments("lib", filename, null), utils.CreateDefaultIncludeHandler()))
            {
                if (!result.GetStatus().Success)
                {
                    throw new InvalidOperationException(result.GetErrors());
                }

                using (var output = result.GetOutput(DxcOutKind.Reflection))
                using (var reflection = utils.CreateReflection<ID3D12LibraryReflection>(output))
                {
                    var functions = URange(0, reflection.Description.FunctionCount).Select(x => reflection.GetFunctionByIndex((int)x)).Where(s => !s.Description.Name.StartsWith("_GLOBAL")).ToArray();
                    if (functions.Length != 1) throw new InvalidOperationException($"Found {reflection.Description.FunctionCount} entry points in {filename}: {string.Join(", ", functions.Select(s => s.Description.Name))}");

                    var function = functions[0];
                    return new CompilationResult
                    {
                        DXIL = result.GetResult().AsBytes(),
                        Inputs = URange(0, reflection.Description.FunctionCount).Select(f => reflection.GetFunctionByIndex((int)f)).SelectMany(function => URange(0, function.Description.BoundResources).Select(bi => Map(new FunctionReflectionContext(function), function.GetResourceBindingDescription(bi)))).ToArray(),
                        PrimaryName = UnmangleName(function.Description.Name),
                        Components = Path.GetDirectoryName(filename).Split(Path.DirectorySeparatorChar),
                        Type = EmitType.DXR,
                    };
                }
            }
        }

        private string UnmangleName(string name)
        {
            return new Regex("\\w+").Matches(name)[0].Value;
        }

        private BoundInput Map(IReflectionContext context, InputBindingDescription desc)
        {
            if (desc.Type == ShaderInputType.ConstantBuffer)
            {
                var variable = context.GetVariableByName(desc.Name);
                return new BoundInput
                {
                    ItemSize = variable.Description.Size,
                    RegisterSpace = desc.Space,
                    Name = desc.Name,
                    RegisterValue = desc.BindPoint,
                    BindType = BindType.ConstantBuffer,
                    Type = Map(variable.VariableType, variable.Description.Size)
                };
            }

            if (desc.Type == ShaderInputType.Structured)
            {
                var buffer = context.GetConstantBufferByName(desc.Name);
                var variable = buffer.GetVariableByIndex(0);
                return new BoundInput
                {
                    ItemSize = desc.NumSamples,
                    RegisterSpace = desc.Space,
                    Name = desc.Name,
                    RegisterValue = desc.BindPoint,
                    BindType = BindType.StructuredBuffer,
                    Type = Map(variable.VariableType, variable.Description.Size)
                };
            }

            if (desc.Type == ShaderInputType.Rtaccelerationstructure)
            {
                return new BoundInput
                {
                    ItemSize = 0,
                    RegisterSpace = desc.Space,
                    Name = desc.Name,
                    RegisterValue = desc.BindPoint,
                    BindType = BindType.RtAccelerationStructure,
                    Type = null
                };
            }

            if (desc.Type == ShaderInputType.UnorderedAccessViewRWTyped)
            {
                return new BoundInput
                {
                    ItemSize = 0,
                    RegisterSpace = desc.Space,
                    Name = desc.Name,
                    RegisterValue = desc.BindPoint,
                    BindType = BindType.RWUnorderedAccess,
                    Type = null
                };
            }

            if (desc.Type == ShaderInputType.Texture)
            {
                return new BoundInput
                {
                    ItemSize = 0,
                    RegisterSpace = desc.Space,
                    Name = desc.Name,
                    RegisterValue = desc.BindPoint,
                    BindType = BindType.Texture,
                    Type = null
                };
            }

            throw new InvalidOperationException();
        }

        private IHlslType Map(ID3D12ShaderReflectionType type, uint? size)
        {
            var name = type.Description.Name;

            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.UInt) return PrimitiveHlslType.Uint;
            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.Float) return PrimitiveHlslType.Float;
            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.Int) return PrimitiveHlslType.Int;
            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.Bool) return PrimitiveHlslType.Bool;
            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.Float16) return PrimitiveHlslType.Half;
            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.Void) return PrimitiveHlslType.Uint;
            if (type.Description.Class == ShaderVariableClass.Scalar && type.Description.Type == ShaderVariableType.UInt16) return PrimitiveHlslType.Ushort;

            if (type.Description.Class == ShaderVariableClass.MatrixColumns && type.Description.Type == ShaderVariableType.Float)
            {
                return new MatrixHlslType { Columns = type.Description.ColumnCount, Rows = type.Description.RowCount, Underlying = PrimitiveHlslType.Float };
            }
            if (type.Description.Class == ShaderVariableClass.Vector && type.Description.Type == ShaderVariableType.Float)
            {
                return new VectorHlslType
                {
                    Underlying = PrimitiveHlslType.Float,
                    Elements = type.Description.ColumnCount
                };
            }
            if (type.Description.Class == ShaderVariableClass.Vector && type.Description.Type == ShaderVariableType.Float16)
            {
                return new VectorHlslType
                {
                    Underlying = PrimitiveHlslType.Half,
                    Elements = type.Description.ColumnCount
                };
            }

            if (type.Description.Class == ShaderVariableClass.Struct)
            {
                return new StructHlslType
                {
                    Name = type.Description.Name,
                    Size = size!.Value,
                    Members = URange(0, type.Description.MemberCount)
                        .Select(x => new StructMember
                        {
                            Type = Map(type.GetMemberTypeByIndex(x), MemberSize(type, size.Value, x)),
                            Name = type.GetMemberTypeName(x),
                            Offset = type.GetMemberTypeByIndex(x).Description.Offset,
                        })
                        .ToArray()
                };
            }

            throw new InvalidOperationException($"Could not load type {type.Description.Name}");
        }

        private uint MemberSize(ID3D12ShaderReflectionType type, uint parentSize, uint memberIndex)
        {
            if (type.Description.MemberCount == memberIndex + 1)
            {
                return parentSize - type.GetMemberTypeByIndex(memberIndex).Description.Offset;
            }

            return type.GetMemberTypeByIndex(memberIndex + 1).Description.Offset - type.GetMemberTypeByIndex(memberIndex).Description.Offset;
        }

        private string[] Arguments(string type, string filename, string? entryPoint)
        {
            var args = new List<string> { filename };
#if DEBUG
            args.Add("-Zi");
            args.Add("-Qembed_debug");
            args.Add("-Od");
#endif
            //args.Add("-Zpr"); // Row-major matrices
            args.Add($"-T {type}_{model}");
            if (entryPoint != null)
            {
                args.Add($"-E {entryPoint}");
            }
            args.Add("-enable-16bit-types");

            return args.ToArray();
        }

        private interface IReflectionContext
        {
            ID3D12ShaderReflectionVariable GetVariableByName(string name);
            ID3D12ShaderReflectionConstantBuffer GetConstantBufferByName(string name);
        }

        private class ShaderReflectionContext : IReflectionContext
        {
            private readonly ID3D12ShaderReflection shader;

            public ShaderReflectionContext(ID3D12ShaderReflection shader)
            {
                this.shader = shader;
            }

            public ID3D12ShaderReflectionConstantBuffer GetConstantBufferByName(string name)
                => shader.GetConstantBufferByName(name);
            public ID3D12ShaderReflectionVariable GetVariableByName(string name)
                => shader.GetVariableByName(name);
        }

        private class FunctionReflectionContext : IReflectionContext
        {
            private readonly ID3D12FunctionReflection func;

            public FunctionReflectionContext(ID3D12FunctionReflection func)
            {
                this.func = func;
            }

            public ID3D12ShaderReflectionConstantBuffer GetConstantBufferByName(string name)
                => func.GetConstantBufferByName(name);
            public ID3D12ShaderReflectionVariable GetVariableByName(string name)
                => func.GetVariableByName(name);
        }
    }

    public class BoundInput
    {
        public required uint RegisterValue { get; init; }
        public required uint RegisterSpace { get; init; }
        public required BindType BindType { get; init; }
        public required IHlslType? Type { get; init; }
        public required string Name { get; init; }
        public required uint ItemSize { get; init; }
    }

    public enum BindType
    {
        StructuredBuffer,
        ConstantBuffer,
        RtAccelerationStructure,
        RWUnorderedAccess,
        Texture,
    }

    public record class CompilationResult
    {
        public required BoundInput[] Inputs { get; init; }
        public required byte[] DXIL { get; init; }
        public required string PrimaryName { get; init; }
        public required string[] Components { get; init; }
        public required EmitType Type { get; init; }
    }

    public enum EmitType
    {
        DXR,
        Compute,
        Pixel,
        Vertex,
        None,
    }
}
