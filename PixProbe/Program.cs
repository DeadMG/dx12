using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Data.Mesh;
using Data.Space;
using Renderer.Direct3D12;
using Renderer.Direct3D12.Graph;
using Renderer.Direct3D12.UIDraw;
using Renderer.FrameGraph;
using Renderer.FrameGraph.Instructions;
using Renderer.Scene;
using Renderer.Scene.UI;
using Simulation;
using Vortice.Direct3D12;
using Vortice.DXGI;

class UI : IUIDrawer
{
    public void Render(IDraw draw) => draw.FillRect(new ScreenRectangle { Start = new ScreenPosition(0, 0), End = new ScreenPosition(16, 16) }, draw.GetSolidBrush(new SRGBA { R = 1, G = 0, B = 1, A = 1 }));
}
class Program
{
    static int Main(string[] args)
    {
        NativeLibrary.Load(Path.GetFullPath(args[0]));
        using (var debug = D3D12.D3D12GetDebugInterface<Vortice.Direct3D12.Debug.ID3D12Debug>()) debug.EnableDebugLayer();
        using var factory = DXGI.CreateDXGIFactory2<IDXGIFactory5>(false);
        using var adapter = factory.EnumWarpAdapter<IDXGIAdapter1>();
        using var device = D3D12.D3D12CreateDevice<ID3D12Device10>(adapter, Vortice.Direct3D.FeatureLevel.Level_12_0);
        using var info = device.QueryInterface<Vortice.Direct3D12.Debug.ID3D12InfoQueue>();
        const ushort size = 128;
        var screen = new ScreenSize(size, size);
        var format = Format.R8G8B8A8_UNorm;
        using var queue = device.CreateCommandQueue(new CommandQueueDescription(CommandListType.Direct));
        using var fence = device.CreateFence();
        using var list = device.CreateCommandList1<ID3D12GraphicsCommandList7>(CommandListType.Direct);
        using var pool = new ReadonlyPool(device);
        using var meshes = new MeshResourceCache(device);
        using var rt = new RaytracingVolumeRenderer(device, list, meshes, new MapResourceCache());
        using var ui = new UIRenderer(device, list, format);
        using var tracker = new FrameTracker(queue, fence, device, list, pool);
        using var ps = new Renderer.Direct3D12.Shaders.Rasteriser.Tonemap.RasterPixel(device);
        using var vs = new Renderer.Direct3D12.Shaders.Rasteriser.Tonemap.FullscreenQuad(device);
        var blend = new BlendDescription();
        blend.RenderTarget.e0.RenderTargetWriteMask = ColorWriteEnable.All;
        using var pso = device.CreateGraphicsPipelineState(new GraphicsPipelineStateDescription
        {
            VertexShader = vs.DXIL, PixelShader = ps.DXIL, RootSignature = ps.RootSignature, RenderTargetFormats = [Format.R8G8B8A8_UNorm_SRgb],
            SampleMask = 0xFFFFFFFF, SampleDescription = SampleDescription.Default, PrimitiveTopologyType = PrimitiveTopologyType.Triangle,
            RasterizerState = new RasterizerDescription { FillMode = FillMode.Solid, CullMode = CullMode.None },
            DepthStencilState = new DepthStencilDescription { DepthEnable = false }, BlendState = blend,
        });
        var executor = new GraphExecutor(format, queue, null, ui, rt, ps, pso, null);
        var mat = new Material { Colour = new SRGB(0, 0, 0), EmissionColour = new LinearRGB(0, 1, 0), EmissionStrength = 1 };
        var map = new Map
        {
            AmbientLightLevel = 0.1f, Dimensions = new Vector3(1000, 1000, 1000),
            Objects = [new PredefinedObject { Geometry = Mesh.Sphere(mat), WorldMatrix = Matrix4x4.CreateScale(10) * Matrix4x4.CreateTranslation(0, 0, 40), Name = "Sphere" }],
            StarfieldNoiseCutoff = 0.95f, StarfieldNoiseScale = 500f, StarfieldTemperatureScale = 600f, StarfieldSeed = 1,
            StarCategories = [new StarCategory { Cutoff = 1, Colour = new SRGB(1, 1, 1) }], Id = Guid.NewGuid(), Name = "Test",
        };
        var volume = new Volume(map, []);
        var camera = new Camera(new CameraData(screen, Vector3.Zero, Quaternion.Identity, 90));
        using var target = device.CreateCommittedResource3<ID3D12Resource>(HeapProperties.DefaultHeapProperties, HeapFlags.None,
            new ResourceDescription1 { SampleDescription = new SampleDescription { Count = 1 }, DepthOrArraySize = 1, Dimension = ResourceDimension.Texture2D,
                Format = format, MipLevels = 1, Width = size, Height = size, Flags = ResourceFlags.AllowRenderTarget }, BarrierLayout.Undefined, null, null, null);
        var mapInstruction = typeof(GraphExecutor).GetMethod("MapInstruction", BindingFlags.NonPublic | BindingFlags.Instance);
        var name = typeof(PixEventExecutor).GetField("name", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int frame = 0; frame < 3; frame++)
        {
            var analysis = new FrameGraphAnalyzer().Analyze(new FrameGraphCalculator().GetFrameGraph(new FramePasses
            { Raytrace = new RaytracePass { Volume = volume, Camera = camera }, DrawUI = new DrawUIPass { Drawer = new UI() } }));
            using (var lease = tracker.Get())
            {
                var context = new GraphExecutionContext { Resources = lease.Resources, ScreenSize = screen };
                context.GraphResourceMapping[analysis.BackBuffer] = target;
                foreach (var i in analysis.Instructions.Where(i => i is not PresentInstruction))
                {
                    var e = (IGraphInstructionExecutor)mapInstruction.Invoke(executor, [analysis, i]);
                    if (frame == 0 && e is PixEventExecutor) Console.WriteLine("event: " + name.GetValue(e));
                    e.Execute(context);
                }
                list.Close();
                queue.ExecuteCommandList(list);
            }
            tracker.Wait().AsTask().Wait();
            device.DeviceRemovedReason.CheckError();
        }
        foreach (ProcessModule m in Process.GetCurrentProcess().Modules) if (m.ModuleName.Contains("Pix", StringComparison.OrdinalIgnoreCase)) Console.WriteLine("module: " + m.FileName);
        int bad = 0;
        for (ulong i = 0; i < info.NumStoredMessages; i++)
        {
            var m = info.GetMessage(i);
            if (m.Severity == Vortice.Direct3D12.Debug.MessageSeverity.Info) continue;
            bad++; Console.WriteLine($"{m.Severity} {m.Id}: {m.Description}");
        }
        Console.WriteLine($"PROBE DONE, {bad} debug layer messages");
        return bad;
    }
}
