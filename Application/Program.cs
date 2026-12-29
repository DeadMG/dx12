using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Data.Mesh;
using Data.Space;
using Platform.Contracts;
using Renderer.Scene;
using Simulation;
using System.Diagnostics;
using System.Numerics;
using UI;

namespace Application
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            var platform = new PlatformSelector().GetPlatform();

            await platform.OneTimeInitialisation();

            var scenario = new Simulation.Scenario();
            var player = scenario.AddPlayer(scenario.AddForce());

            var print = new Blueprint
            {
                Name = "Fighter",
                Mesh = Mesh.NewFromPoints(
                    "Hypercraft",
                    [
                        new Vector3(3.0f, 0.0f, 0.0f),
                        new Vector3(0.0f, 3.0f, -3.0f),
                        new Vector3(0.0f, 0.0f, 10.0f),
                        new Vector3(-3.0f, 0.0f, 0.0f),
                        
                        // left gun
                        new Vector3(3.2f, -1.0f, -3.0f),
                        new Vector3(3.2f, -1.0f, 11.0f),
                        new Vector3(2.0f, 1.0f, 2.0f),
                        
                        // right gun
                        new Vector3(-3.2f, -1.0f, -3.0f),
                        new Vector3(-3.2f, -1.0f, 11.0f),
                        new Vector3(-2.0f, 1.0f, 2.0f)
                    ],
                    [
                        new Triangle { Vertices = [0, 1, 2], MaterialIndex = 1 },
                        new Triangle { Vertices = [2, 1, 3], MaterialIndex = 2 },
                        new Triangle { Vertices = [3, 1, 0], MaterialIndex = 1 },
                        new Triangle { Vertices = [0, 2, 3], MaterialIndex = 2 },
                        new Triangle { Vertices = [6, 5, 4], MaterialIndex = 3 },
                        new Triangle { Vertices = [7, 8, 9], MaterialIndex = 4 },
                    ],
                    [
                        new Material
                        {
                            EmissionStrength = 0,
                            EmissionColour = new LinearRGB(0, 0, 0),
                            Colour = new SRGB(0.1f, 0.1f, 1)
                        },
                        new Material
                        {
                            EmissionStrength = 0,
                            EmissionColour = new LinearRGB(0, 0, 0),
                            Colour = new SRGB(0, 1, 0)
                        },
                        new Material
                        {
                            EmissionStrength = 0,
                            EmissionColour = new LinearRGB(0, 0, 0),
                            Colour = new SRGB(1, 0, 0)
                        },
                        new Material
                        {
                            EmissionStrength = 0f,
                            EmissionColour = new LinearRGB(0, 0, 0),
                            Colour = new SRGB(1, 0.5f, 0)
                        },
                        new Material
                        {
                            EmissionStrength = 0f,
                            EmissionColour = new LinearRGB(0, 0, 0),
                            Colour = new SRGB(0, 0.5f, 1)
                        },
                    ],
                    new NoLighting()),
                Acceleration = 3,
                MaxSpeed = 100,
                TurnRate = (float)Math.PI / 2,
            };

            var brightness = 5;
            var map = new Map {
                AmbientLightLevel = 0.008f,
                Dimensions = new Vector3(100000, 100000, 100000),
                Objects = [
                    new PredefinedObject
                    {
                        Geometry = Mesh.Sphere(new Material { EmissionStrength = 1f, EmissionColour = new LinearRGB { R =  brightness * 153 / 255f, G = brightness * 170 / 255f, B = brightness * 240 / 255f }, Colour = SRGB.From255(0, 0, 0) }),
                        WorldMatrix = Matrix4x4.CreateScale(20) * Matrix4x4.CreateTranslation(new Vector3(-40, 0, 40)),
                        Name = "Blue sun",
                    }
                ],
                StarfieldNoiseCutoff = 0.95f,
                StarfieldNoiseScale = 500f,
                StarfieldTemperatureScale = 600f,
                StarfieldSeed = null,
                StarCategories = [
                    new StarCategory { Cutoff = 0.1f, Colour = SRGB.From255(153, 170, 240) },
                    new StarCategory { Cutoff = 0.2f, Colour = SRGB.From255(156, 173, 224) },
                    new StarCategory { Cutoff = 0.3f, Colour = SRGB.From255(171, 179, 209) },
                    new StarCategory { Cutoff = 0.5f, Colour = SRGB.From255(242, 241, 247) },
                    new StarCategory { Cutoff = 0.6f, Colour = SRGB.From255(230, 100, 100) },
                    new StarCategory { Cutoff = 0.7f, Colour = SRGB.From255(220, 50, 50) },
                    new StarCategory { Cutoff = 0.8f, Colour = SRGB.From255(245, 237, 231) },
                    new StarCategory { Cutoff = 1f, Colour = SRGB.From255(237, 200, 159) },
                ],
                Id = Guid.NewGuid(),
                Name = "Test",
            };
            var volume = scenario.AddVolume(map, [
                new Unit(player, print, new Vector3(8, 0, 8), Quaternion.Identity),
                new Unit(player, print, new Vector3(-8, 0, 8), Quaternion.Identity),
                new Unit(player, print, new Vector3(-8, 0, -8), Quaternion.Identity),
                new Unit(player, print, new Vector3(8, 0, -8), Quaternion.Identity),
            ]);

            var window = platform.CreateWindow();
            var screenSize = await window.GetSize();

            var uiState = new UI.Scenario(screenSize, volume);
            uiState.CurrentCamera = new Camera(uiState.CurrentCamera.Data with { Position = new Vector3(0, 30, 0), Orientation = Quaternion.CreateFromAxisAngle(new Vector3(1, 0, 0), 90f.ToRadians()) });

            var controlScheme = new StandardControlScheme(scenario, uiState);
            var listener = new WindowListener(controlScheme);
            window.Listener = listener;

            // Shared, so that Nsight measures the same rendering as a normal run.
            const UpscalingMode upscaling = UpscalingMode.Quality;

            var standardOptions = new Options
            {
                D3DBreak = true,
                D3DDebugLayer = true,
                DXGIBreak = true,
                PIX = true,
                Upscaling = upscaling,
            };

            var nSightOptions = new Options
            {
                Upscaling = upscaling,
            };

            // Pass --nsight to run without the debug layer, debug breaks and PIX.
            var options = args.Contains("--nsight", StringComparer.OrdinalIgnoreCase) ? nSightOptions : standardOptions;

            using (var renderer = await platform.CreateRenderer(window, options))
            using (var cts = new CancellationTokenSource())
            {
                var renderLoop = CoreLoop(renderer, listener, scenario, uiState, controlScheme, cts.Token);

                await window.Closed;
                cts.Cancel();
                await renderLoop;
            }
        }

        static async Task CoreLoop(IRenderer renderer, WindowListener listener, Simulation.Scenario sim, UI.Scenario ui, IControlScheme controlScheme, CancellationToken token)
        {
            var frameCount = 0;
            var simWatch = new Watch();

            var renderWatch = new Stopwatch();
            renderWatch.Start();

            TimeSpan? previousFrame = null;
            var frameDelta = new List<TimeSpan>();

            var uiRenderer = new ScenarioRenderer(ui);
            while (!token.IsCancellationRequested)
            {
                if (listener.Resize.TryConsume(out var resize))
                {
                    ui.ScreenSize = resize.Value;
                }

                controlScheme.Apply();

                var renderTask = renderer.Render(ui.ScreenSize,
                    new FrameGraphCalculator().GetFrameGraph(new FramePasses
                    {
                        Raytrace = new RaytracePass { Camera = ui.CurrentCamera, Volume = ui.CurrentVolume },
                        DrawUI = new DrawUIPass { Drawer = uiRenderer }
                    }));

                await sim.Update(simWatch.MarkTime());
                await renderTask;

                // The render task reads the UI state, so only show the new state once it has finished.
                ui.CurrentVolume = sim.Volumes[ui.CurrentVolume.Id];

                if (previousFrame == null)
                {
                    previousFrame = renderWatch.Elapsed;
                    frameDelta.Add(previousFrame.Value);
                }
                else
                {
                    var currentFrame = renderWatch.Elapsed;
                    frameDelta.Add(currentFrame - previousFrame.Value);
                    previousFrame = currentFrame;
                }

                frameCount = frameCount + 1;
            }

            Debug.Write($"FPS: {frameCount / renderWatch.Elapsed.TotalSeconds}\n");
            Debug.Write($"UPS: {sim.Rate.Ticks / renderWatch.Elapsed.TotalSeconds}\n");
        }
    }
}
