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
using Renderer.FrameGraph.Definitions;
using Renderer.FrameGraph.Instructions;
using Renderer.Scene;
using Renderer.Scene.UI;
using Simulation;
using Vortice.Direct3D12;
using Vortice.DXGI;

// Throwaway probe: runs the real frame graph on WARP into an offscreen texture, with no window or swap chain.
class UI : IUIDrawer
{
    public void Render(IDraw draw) => draw.FillRect(new ScreenRectangle { Start = new ScreenPosition(0, 0), End = new ScreenPosition(16, 16) }, draw.GetSolidBrush(new RGBA { R = 1, G = 0, B = 1, A = 1 }));
}

class Program
{
    static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] != "")
        {
            NativeLibrary.Load(Path.GetFullPath(args[0]));
        }

        var debugLayer = false;
        try
        {
            using var debug = D3D12.D3D12GetDebugInterface<Vortice.Direct3D12.Debug.ID3D12Debug>();
            debug?.EnableDebugLayer();
            debugLayer = debug != null;
        }
        catch (Exception e) { Console.WriteLine("debug layer: " + e.Message); }
        Console.WriteLine($"debug layer available: {debugLayer}");

        using var factory = DXGI.CreateDXGIFactory2<IDXGIFactory5>(false);
        using var adapter = factory.EnumWarpAdapter<IDXGIAdapter1>();
        Console.WriteLine($"adapter: {adapter.Description1.Description}");
        using var device = D3D12.D3D12CreateDevice<ID3D12Device10>(adapter, Vortice.Direct3D.FeatureLevel.Level_12_0);
        foreach (ProcessModule m in Process.GetCurrentProcess().Modules)
            if (m.ModuleName.ToLower().Contains("warp") || m.ModuleName.ToLower().StartsWith("d3d12"))
                Console.WriteLine($"module: {m.FileName} {m.FileVersionInfo.FileVersion}");

        Console.WriteLine($"raytracing tier: {device.Options5.RaytracingTier}");
        Console.WriteLine($"binding tier: {device.Options.ResourceBindingTier}");
        Console.WriteLine($"native 16 bit: {device.Options4.Native16BitShaderOpsSupported}");
        Console.WriteLine($"enhanced barriers: {device.Options12.EnhancedBarriersSupported}");
        Console.WriteLine($"shader model: {device.CheckHighestShaderModel(ShaderModel.Model6_6)}");
        Console.WriteLine($"cpus: {Environment.ProcessorCount}");

        using var info = debugLayer ? device.QueryInterfaceOrNull<Vortice.Direct3D12.Debug.ID3D12InfoQueue>() : null;
        try { Frame(device); }
        finally
        {
            if (info != null)
            {
                Console.WriteLine($"debug messages: {info.NumStoredMessages}");
                for (ulong i = 0; i < Math.Min(info.NumStoredMessages, 40); i++)
                {
                    var m = info.GetMessage(i);
                    if (m.Severity != Vortice.Direct3D12.Debug.MessageSeverity.Info) Console.WriteLine($"  {m.Severity} {m.Id}: {m.Description}");
                }
            }
        }
        Console.WriteLine("PROBE OK");
    }

    static void Frame(ID3D12Device10 device)
    {
        const ushort size = 128;
        var screen = new ScreenSize(size, size);
        var format = Format.B8G8R8A8_UNorm;
        var time = Stopwatch.StartNew();

        using var queue = device.CreateCommandQueue(new CommandQueueDescription(CommandListType.Direct));
        using var fence = device.CreateFence();
        using var list = device.CreateCommandList1<ID3D12GraphicsCommandList7>(CommandListType.Direct);
        using var pool = new ReadonlyPool(device);
        using var meshes = new MeshResourceCache(device);
        using var rt = new RaytracingVolumeRenderer(device, list, meshes, new MapResourceCache());
        using var ui = new UIRenderer(device, list, format);
        using var tracker = new FrameTracker(queue, fence, device, list, pool);
        var executor = new GraphExecutor(format, queue, null, ui, rt);
        Console.WriteLine($"setup: {time.ElapsedMilliseconds} ms");

        var red = new Material { Colour = new RGB(1, 0, 0), EmissionColour = new RGB(0, 1, 0), EmissionStrength = 1 };
        var map = new Map
        {
            AmbientLightLevel = 0.1f, Dimensions = new Vector3(1000, 1000, 1000),
            Objects = [new PredefinedObject { Geometry = Mesh.Sphere(red), WorldMatrix = Matrix4x4.CreateScale(10) * Matrix4x4.CreateTranslation(0, 0, 40), Name = "Sphere" }],
            StarfieldNoiseCutoff = 0.95f, StarfieldNoiseScale = 500f, StarfieldTemperatureScale = 600f, StarfieldSeed = 1,
            StarCategories = [new StarCategory { Cutoff = 1, Colour = new RGB(1, 1, 1) }],
            Id = Guid.NewGuid(), Name = "Test",
        };
        var camera = new Camera(new CameraData(screen, Vector3.Zero, Quaternion.Identity, 90));

        using var target = device.CreateCommittedResource3<ID3D12Resource>(HeapProperties.DefaultHeapProperties, HeapFlags.None,
            new ResourceDescription1
            {
                SampleDescription = new SampleDescription { Count = 1 }, DepthOrArraySize = 1, Dimension = ResourceDimension.Texture2D,
                Format = format, MipLevels = 1, Width = size, Height = size, Flags = ResourceFlags.AllowRenderTarget,
            }, BarrierLayout.Undefined, null, null, null);
        const uint pitch = 512;
        using var readback = device.CreateCommittedResource<ID3D12Resource>(new HeapProperties(HeapType.Readback), HeapFlags.None, ResourceDescription.Buffer(pitch * size), ResourceStates.CopyDest, null);

        var mapInstruction = typeof(GraphExecutor).GetMethod("MapInstruction", BindingFlags.NonPublic | BindingFlags.Instance);
        for (int frame = 0; frame < 3; frame++)
        {
            time.Restart();
            var analysis = new FrameGraphAnalyzer().Analyze(new FrameGraphCalculator().GetFrameGraph(new FramePasses
            {
                Raytrace = new RaytracePass { Volume = new Volume { Map = map }, Camera = camera },
                DrawUI = new DrawUIPass { Drawer = new UI() },
            }));

            using (var lease = tracker.Get())
            {
                var context = new GraphExecutionContext { Resources = lease.Resources, ScreenSize = screen };
                context.GraphResourceMapping[analysis.BackBuffer] = target;
                foreach (var i in analysis.Instructions.Where(i => i is not PresentInstruction))
                    ((IGraphInstructionExecutor)mapInstruction.Invoke(executor, [analysis, i])).Execute(context);

                list.Barrier(new BarrierGroup([new TextureBarrier
                {
                    Resource = target, SyncBefore = BarrierSync.None, SyncAfter = BarrierSync.Copy,
                    AccessBefore = BarrierAccess.NoAccess, AccessAfter = BarrierAccess.CopySource,
                    LayoutBefore = BarrierLayout.Present, LayoutAfter = BarrierLayout.CopySource,
                }]));
                list.CopyTextureRegion(new TextureCopyLocation(readback, new PlacedSubresourceFootPrint { Footprint = new SubresourceFootPrint(format, size, size, 1, pitch) }), 0, 0, 0, new TextureCopyLocation(target, 0));
                list.Close();
                queue.ExecuteCommandList(list);
            }
            tracker.Wait().AsTask().Wait();
            device.DeviceRemovedReason.CheckError();
            Console.WriteLine($"frame {frame}: {time.ElapsedMilliseconds} ms");
        }

        var px = new byte[pitch * size];
        unsafe
        {
            void* p; readback.Map(0, null, &p).CheckError();
            new Span<byte>(p, px.Length).CopyTo(px);
            readback.Unmap(0);
        }
        string At(int x, int y) { var o = y * (int)pitch + x * 4; return $"R{px[o + 2]} G{px[o + 1]} B{px[o]}"; }
        Console.WriteLine($"centre (sphere): {At(64, 64)}");
        Console.WriteLine($"top left (UI): {At(4, 4)}");
        Console.WriteLine($"right edge (sky): {At(126, 64)}");
    }
}
