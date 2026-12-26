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
    static void Say(string s) { log.WriteLine(s); log.Flush(); }
    static int Main(string[] args)
    {
        log = new StreamWriter(args[1]);
        try { NativeLibrary.Load(Path.GetFullPath(args[0])); Run(); Say("PROBE DONE"); return 0; }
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
        void Frames(int n)
        {
            for (int i = 0; i < n; i++)
                renderer.Render(size, new FrameGraphCalculator().GetFrameGraph(new FramePasses
                {
                    Raytrace = new RaytracePass { Volume = volume, Camera = new Camera(new CameraData(size, Vector3.Zero, Quaternion.Identity, 90)) },
                    DrawUI = new DrawUIPass { Drawer = new UI() },
                })).Wait();
        }
        Frames(6); Messages("6 frames");
        for (int r = 0; r < 4; r++) { size = new ScreenSize((ushort)(500 + (r * 60)), 350); Frames(4); Messages($"resize {r}"); }
        renderer.Dispose(); Messages("shutdown");
    }
}
