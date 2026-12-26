using System;
using System.IO;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using Data.Mesh;
using Data.Space;
using Platform.Contracts;
using Platform.Windows;
using Renderer.Direct3D12;
using Renderer.Scene;
using Renderer.Scene.UI;
using Simulation;

class UI : IUIDrawer
{
    public void Render(IDraw draw) => draw.FillRect(new ScreenRectangle { Start = new ScreenPosition(0, 0), End = new ScreenPosition(16, 16) }, draw.GetSolidBrush(new SRGBA { R = 1, G = 0, B = 1, A = 1 }));
}
class Program
{
    static StreamWriter log;
    static bool inspectResize;
    static void Say(string s) { log.WriteLine(s); log.Flush(); }
    static int Main(string[] args)
    {
        log = new StreamWriter(args[1]);
        try { NativeLibrary.Load(Path.GetFullPath(args[0])); inspectResize = args[2] == "resize"; Run(); Say("PROBE DONE"); return 0; }
        catch (Exception e) { Say("FAILED " + e); return 1; }
    }
    static Vortice.Direct3D12.Debug.ID3D12InfoQueue info;
    static ulong read = 0;
    static void Messages(string stage)
    {
        int bad = 0;
        for (; read < info.NumStoredMessages; read++)
        {
            var m = info.GetMessage(read);
            if (m.Severity == Vortice.Direct3D12.Debug.MessageSeverity.Info) continue;
            if (bad++ < 4) Say($"  {m.Severity} {m.Id}: {m.Description}");
        }
        Say($"{stage}: {bad} debug layer messages");
    }
    static object Get(object o, string f) => o.GetType().GetField(f, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o);
    static unsafe void Inspect(Direct3D12Renderer renderer, Vortice.Direct3D12.ID3D12Device10 device)
    {
        var queue = (Vortice.Direct3D12.ID3D12CommandQueue)Get(renderer, "directCommandQueue");
        var context = Get(Get(renderer, "graphExecutor"), "previousFrameContext");
        var map = (System.Collections.Generic.Dictionary<Renderer.FrameGraph.Definitions.IGraphResource, Vortice.Direct3D12.ID3D12Resource>)context.GetType().GetProperty("GraphResourceMapping").GetValue(context);
        foreach (var pair in map)
        {
            if (pair.Key is Renderer.FrameGraph.Definitions.BackBufferResource) continue;
            var d = pair.Value.Description;
            var name = pair.Key.Key.Description;
            Say($"  {name}: {d.Width}x{d.Height}");
            if (name != "Depth" && name != "Motion vectors") continue;
            var pitch = ((uint)d.Width * 4 + 255) & ~255u;
            using var allocator = device.CreateCommandAllocator(Vortice.Direct3D12.CommandListType.Direct);
            using var list = device.CreateCommandList<Vortice.Direct3D12.ID3D12GraphicsCommandList>(0, Vortice.Direct3D12.CommandListType.Direct, allocator, null);
            using var read = device.CreateCommittedResource<Vortice.Direct3D12.ID3D12Resource>(new Vortice.Direct3D12.HeapProperties(Vortice.Direct3D12.HeapType.Readback), Vortice.Direct3D12.HeapFlags.None, Vortice.Direct3D12.ResourceDescription.Buffer(pitch * d.Height), Vortice.Direct3D12.ResourceStates.CopyDest);
            list.CopyTextureRegion(new Vortice.Direct3D12.TextureCopyLocation(read, new Vortice.Direct3D12.PlacedSubresourceFootPrint { Footprint = new Vortice.Direct3D12.SubresourceFootPrint(d.Format, (uint)d.Width, d.Height, 1, pitch) }), 0, 0, 0, new Vortice.Direct3D12.TextureCopyLocation(pair.Value, 0));
            Say("    recorded"); list.Close();
            queue.ExecuteCommandList(list);
            using var fence = device.CreateFence();
            queue.Signal(fence, 1); fence.SetEventOnCompletion(1);
            Say("    copied"); var data = read.Map<byte>(0, (int)(pitch * d.Height));
            Say("    mapped"); fixed (byte* start = data)
            {
                if (name == "Depth")
                {
                    int hit = 0;
                    for (uint y = 0; y < d.Height; y++) for (uint x = 0; x < d.Width; x++) if (((float*)(start + y * pitch))[x] < 60000) hit++;
                    Say($"    sphere covers {hit / (double)(d.Width * d.Height):P3}");
                }
                else
                {
                    var row = (Half*)(start + d.Height / 2 * pitch); var i = d.Width / 2;
                    Say($"    centre moved {(float)row[i * 2]:F4}, {(float)row[i * 2 + 1]:F4} px, as a share of the width {(float)row[i * 2] / d.Width:F6}");
                }
            }
            read.Unmap(0);
        }
    }
    static void Run()
    {
        var window = new Window();
        var hwnd = window.HWND.Result;
        var size = new ScreenSize(400, 300);
        var renderer = new Direct3D12Renderer(hwnd, size, new Options { D3DDebugLayer = true });
        var device = (Vortice.Direct3D12.ID3D12Device10)typeof(Direct3D12Renderer).GetField("device", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(renderer);
        info = device.QueryInterface<Vortice.Direct3D12.Debug.ID3D12InfoQueue>();
        var mat = new Material { Colour = new SRGB(1, 1, 1), EmissionColour = new LinearRGB(0, 1, 0), EmissionStrength = 1 };
        var map = new Map
        {
            AmbientLightLevel = 0.1f, Dimensions = new Vector3(1000, 1000, 1000),
            Objects = [new PredefinedObject { Geometry = Mesh.Sphere(mat), WorldMatrix = Matrix4x4.CreateScale(10) * Matrix4x4.CreateTranslation(0, 0, 40), Name = "Sphere" }],
            StarfieldNoiseCutoff = 0.95f, StarfieldNoiseScale = 500f, StarfieldTemperatureScale = 600f, StarfieldSeed = 1,
            StarCategories = [new StarCategory { Cutoff = 1, Colour = new SRGB(1, 1, 1) }], Id = Guid.NewGuid(), Name = "Test",
        };
        var volume = new Volume(map, []);
        float x = -8;
        void Frames(int n)
        {
            for (int i = 0; i < n; i++)
                renderer.Render(size, new FrameGraphCalculator().GetFrameGraph(new FramePasses
                {
                    Raytrace = new RaytracePass { Volume = volume, Camera = new Camera(new CameraData(size, new Vector3(x += 0.5f, 0, 0), Quaternion.Identity, 90)) },
                    DrawUI = new DrawUIPass { Drawer = new UI() },
                })).Wait();
        }
        Frames(6); Messages("6 frames"); Inspect(renderer, device);
        for (int r = 0; r < 4; r++) { size = new ScreenSize((ushort)(500 + (r * 60)), 350); Frames(4); Messages($"resize {r}"); } if (inspectResize) Inspect(renderer, device);
        renderer.Dispose(); Messages("shutdown");
    }
}
