using Data.Mesh;
using Data.Space;
using Platform.Contracts;
using Renderer.Direct3D12.Shaders.Data;
using Renderer.Direct3D12.UIDraw;
using Renderer.FrameGraph;
using Renderer.FrameGraph.Definitions;
using Renderer.Scene;
using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Util;

namespace Renderer.Direct3D12
{
    public class Direct3D12Renderer : IRenderer
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();

        private readonly Vortice.Direct3D12.ID3D12Device10 device;
        private readonly FrameTracker frameTracker;
        private readonly Vortice.DXGI.IDXGISwapChain3 swapChain;
        private readonly Vortice.Direct3D12.ID3D12CommandQueue directCommandQueue;
        private readonly Vortice.Direct3D12.ID3D12Fence fence;
        private readonly RaytracingVolumeRenderer raytraceVolumeRenderer;
        private readonly UIRenderer uIRenderer;
        private readonly GraphExecutor graphExecutor;
        private readonly RayReconstruction? rayReconstruction;
        private readonly Vortice.Direct3D12.ID3D12GraphicsCommandList7 commandList;
        private readonly ReadonlyPool readonlyPool;
        private readonly MapResourceCache mapResourceCache;
        private readonly MeshResourceCache meshResourceCache;

        private const int framesInFlight = 2;

        private bool debug;
        private BackBuffers backBuffers;

        public Direct3D12Renderer(IntPtr hWnd, ScreenSize size, Options options)
        {
            if (options.PIX)
            {
                LoadLibraryW("C:\\Program Files\\Microsoft PIX\\2612.15\\WinPixGpuCapturer.dll");
                LoadLibraryW("C:\\Program Files\\Microsoft PIX\\2612.15\\WinPixTimingCapturer.dll");
            }
            
            if (options.DXGIBreak)
            {
                using (var queue = TryGetDxgiDebugInterface<Vortice.DXGI.Debug.IDXGIInfoQueue>())
                {
                    debug = queue != null;
                    queue?.SetBreakOnSeverity(Vortice.DXGI.DXGI.DebugAll, Vortice.DXGI.Debug.InfoQueueMessageSeverity.Corruption, true);
                    queue?.SetBreakOnSeverity(Vortice.DXGI.DXGI.DebugAll, Vortice.DXGI.Debug.InfoQueueMessageSeverity.Error, true);
                    queue?.SetBreakOnSeverity(Vortice.DXGI.DXGI.DebugAll, Vortice.DXGI.Debug.InfoQueueMessageSeverity.Warning, true);
                }
            }

            if (options.D3DDebugLayer)
            {
                using (var debug = TryGetD3D12DebugInterface<Vortice.Direct3D12.Debug.ID3D12Debug>())
                {
                    debug?.EnableDebugLayer();
                }
            }

            using (var factory = Vortice.DXGI.DXGI.CreateDXGIFactory2<Vortice.DXGI.IDXGIFactory5>(debug))
            {
                using (var debug = TryGetD3D12DebugInterface<Vortice.Direct3D12.ID3D12DeviceRemovedExtendedDataSettings>())
                {
                    debug?.SetAutoBreadcrumbsEnablement(Vortice.Direct3D12.DredEnablement.ForcedOn);
                    debug?.SetPageFaultEnablement(Vortice.Direct3D12.DredEnablement.ForcedOn);
                }

                using (var adapters = factory.GetAdapters().DisposeAll())
                {
                    var adapter = adapters.Value
                        .Where(a => !a.Description1.Flags.HasFlag(Vortice.DXGI.AdapterFlags.Software))
                        .MaxBy(a => a.Description1.DedicatedVideoMemory);

                    device = disposeTracker.Track(Vortice.Direct3D12.D3D12.D3D12CreateDevice<Vortice.Direct3D12.ID3D12Device10>(adapter, Vortice.Direct3D.FeatureLevel.Level_12_0).Name("Main device"));
                }

                if (options.D3DBreak)
                {
                    using (var infoQueue = device.QueryInterfaceOrNull<Vortice.Direct3D12.Debug.ID3D12InfoQueue>())
                    {
                        infoQueue?.SetBreakOnSeverity(Vortice.Direct3D12.Debug.MessageSeverity.Corruption, true);
                        infoQueue?.SetBreakOnSeverity(Vortice.Direct3D12.Debug.MessageSeverity.Error, true);
                        infoQueue?.SetBreakOnSeverity(Vortice.Direct3D12.Debug.MessageSeverity.Warning, true);
                    }
                }

                directCommandQueue = disposeTracker.Track(device.CreateCommandQueue(new Vortice.Direct3D12.CommandQueueDescription
                {
                    Flags = Vortice.Direct3D12.CommandQueueFlags.None,
                    NodeMask = 0,
                    Priority = (int)Vortice.Direct3D12.CommandQueuePriority.Normal,
                    Type = Vortice.Direct3D12.CommandListType.Direct
                }).Name("Main direct queue"));

                fence = disposeTracker.Track(device.CreateFence());

                var description = new Vortice.DXGI.SwapChainDescription1
                {
                    Width = Math.Max(size.Width, (ushort)1),
                    Height = Math.Max(size.Height, (ushort)1),
                    BufferCount = 3,
                    Format = Vortice.DXGI.Format.R8G8B8A8_UNorm,
                    Stereo = false,
                    SampleDescription = new Vortice.DXGI.SampleDescription { Count = 1, Quality = 0 },
                    BufferUsage = Vortice.DXGI.Usage.RenderTargetOutput,
                    Scaling = Vortice.DXGI.Scaling.Stretch,
                    SwapEffect = Vortice.DXGI.SwapEffect.FlipDiscard,
                    AlphaMode = Vortice.DXGI.AlphaMode.Unspecified,
                    Flags = Vortice.DXGI.SwapChainFlags.FrameLatencyWaitableObject,
                };

                using (var temp = factory.CreateSwapChainForHwnd(directCommandQueue, hWnd, description).Name("Main swap chain"))
                {
                    swapChain = disposeTracker.Track(temp.QueryInterface<Vortice.DXGI.IDXGISwapChain3>());
                }

                // Tracked after the device and swap chain, so that it is disposed before them.
                rayReconstruction = RayReconstruction.TryCreate(device, options.Upscaling);

                if (rayReconstruction != null)
                {
                    swapChain = disposeTracker.Track(rayReconstruction.UpgradeSwapChain(swapChain));
                    disposeTracker.Track(rayReconstruction);
                }

                factory.MakeWindowAssociation(hWnd, Vortice.DXGI.WindowAssociationFlags.IgnoreAltEnter);
            }

            if (!device.Options12.EnhancedBarriersSupported) throw new InvalidOperationException("No enhanced barriers");

            var model = device.CheckHighestShaderModel(Vortice.Direct3D12.ShaderModel.HighestShaderModel);

            commandList = disposeTracker.Track(device.CreateCommandList1<Vortice.Direct3D12.ID3D12GraphicsCommandList7>(Vortice.Direct3D12.CommandListType.Direct));
            readonlyPool = disposeTracker.Track(new ReadonlyPool(device));

            meshResourceCache = disposeTracker.Track(new MeshResourceCache(device));
            mapResourceCache = new MapResourceCache();

            frameTracker = disposeTracker.Track(new FrameTracker(framesInFlight, directCommandQueue, fence, device, commandList, readonlyPool));
            backBuffers = new BackBuffers(swapChain);
      
            raytraceVolumeRenderer = disposeTracker.Track(new RaytracingVolumeRenderer(device, commandList, meshResourceCache, mapResourceCache));
            uIRenderer = disposeTracker.Track(new UIRenderer(device, commandList, swapChain.Description1.Format));

            var tonemapPixelShader = disposeTracker.Track(new Shaders.Rasteriser.Tonemap.RasterPixel(device));
            var tonemapVertexShader = disposeTracker.Track(new Shaders.Rasteriser.Tonemap.FullscreenQuad(device));

            var tonemapPipelineState = disposeTracker.Track(device.CreateGraphicsPipelineState(new Vortice.Direct3D12.GraphicsPipelineStateDescription
            {
                VertexShader = tonemapVertexShader.DXIL,
                PixelShader = tonemapPixelShader.DXIL,
                RootSignature = tonemapPixelShader.RootSignature,
                RenderTargetFormats = [Vortice.DXGI.Format.R8G8B8A8_UNorm_SRgb],
                SampleMask = 0xFFFFFFFF,
                SampleDescription = Vortice.DXGI.SampleDescription.Default,
                NodeMask = 0,
                Flags = Vortice.Direct3D12.PipelineStateFlags.None,
                RasterizerState = new Vortice.Direct3D12.RasterizerDescription
                {
                    FillMode = Vortice.Direct3D12.FillMode.Solid,
                    CullMode = Vortice.Direct3D12.CullMode.None,
                    DepthClipEnable = false,
                    MultisampleEnable = false,
                },
                PrimitiveTopologyType = Vortice.Direct3D12.PrimitiveTopologyType.Triangle,
                DepthStencilState = new Vortice.Direct3D12.DepthStencilDescription
                {
                    StencilEnable = false,
                    DepthEnable = false,
                },
                BlendState = new Vortice.Direct3D12.BlendDescription
                {
                    RenderTarget = new Vortice.Direct3D12.BlendDescription.RenderTarget__FixedBuffer
                    {
                        e0 = new Vortice.Direct3D12.RenderTargetBlendDescription
                        {
                            RenderTargetWriteMask = Vortice.Direct3D12.ColorWriteEnable.All,
                            BlendEnable = true,
                            SourceBlend = Vortice.Direct3D12.Blend.SourceAlpha,
                            SourceBlendAlpha = Vortice.Direct3D12.Blend.One,
                            DestinationBlend = Vortice.Direct3D12.Blend.InverseSourceAlpha,
                            DestinationBlendAlpha = Vortice.Direct3D12.Blend.InverseSourceAlpha,
                            BlendOperation = Vortice.Direct3D12.BlendOperation.Add,
                            BlendOperationAlpha = Vortice.Direct3D12.BlendOperation.Add,
                        }
                    }
                }
            }));

            graphExecutor = disposeTracker.Track(new GraphExecutor(swapChain.Description1.Format,
                directCommandQueue,
                swapChain,
                uIRenderer,
                raytraceVolumeRenderer,
                tonemapPixelShader,
                tonemapPipelineState,
                rayReconstruction));
        }

        public async Task Resize(FrameStats stats, ScreenSize size)
        {
            var desc = swapChain.Description1;

            if (desc.Width == size.Width && desc.Height == size.Height) return; // Nothing needed

            using (stats.Measure("Resize back buffer"))
            {
                // The frames in flight still use the old back buffers.
                await frameTracker.WaitForIdle();

                backBuffers.Dispose();
                swapChain.ResizeBuffers(desc.BufferCount, size.Width, size.Height, desc.Format, desc.Flags);

                backBuffers = new BackBuffers(swapChain);
            }
        }

        public Task Render(ScreenSize size, FrameGraphDefinition graph)
        {
            return Task.Run(async () =>
            {
                try
                {
                    var stats = new FrameStats();

                    await Resize(stats, size);

                    using (var frameLease = await frameTracker.Get())
                    {
                        var currentBuffer = backBuffers.backBuffers[swapChain.CurrentBackBufferIndex];

                        var analysis = stats.Measure("Analyze frame graph", () => new FrameGraphAnalyzer().Analyze(graph));

                        graphExecutor.Execute(stats, currentBuffer, size, frameLease.Resources, analysis);
                    }
                }
                catch(SharpGenException ex)
                {
                    if (ex.ResultCode.Code == -2005270523)
                    {
                        using (var dred = device.QueryInterface<Vortice.Direct3D12.ID3D12DeviceRemovedExtendedData2>())
                        {
                            dred.GetAutoBreadcrumbsOutput(out var breadcrumbs).CheckError();
                            dred.GetAutoBreadcrumbsOutput1(out var breadcrumbs1).CheckError();
                        }
                    }
                    throw;
                }
            });
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr LoadLibraryW([MarshalAs(UnmanagedType.LPWStr)] string fileName);

        public void Dispose()
        {
            frameTracker.WaitForIdle().Wait();

            backBuffers.Dispose();
            disposeTracker.Dispose();

            using (var queue = TryGetDxgiDebugInterface<Vortice.DXGI.Debug.IDXGIInfoQueue>())
            {
                queue?.SetBreakOnSeverity(Vortice.DXGI.DXGI.DebugAll, Vortice.DXGI.Debug.InfoQueueMessageSeverity.Warning, false);

                using (var dxgiDebug = TryGetDxgiDebugInterface<Vortice.DXGI.Debug.IDXGIDebug>())
                {
                    dxgiDebug?.ReportLiveObjects(Vortice.DXGI.DXGI.DebugAll, Vortice.DXGI.Debug.ReportLiveObjectFlags.IgnoreInternal | Vortice.DXGI.Debug.ReportLiveObjectFlags.Detail);
                }

                var num = queue?.GetNumStoredMessages(Vortice.DXGI.DXGI.DebugAll);
                if (num != null && num > 0)
                {
                    for (ulong index = 0; index < num; index++)
                    {
                        var message = queue!.GetMessage(Vortice.DXGI.DXGI.DebugAll, index);
                        if (message.Severity == Vortice.DXGI.Debug.InfoQueueMessageSeverity.Info || message.Severity == Vortice.DXGI.Debug.InfoQueueMessageSeverity.Message) continue;
                        Debugger.Break();
                    }
                }
            }
        }

        private T? TryGetDxgiDebugInterface<T>()
            where T : ComObject
        {
            if (Vortice.DXGI.DXGI.DXGIGetDebugInterface1<T>(out var obj).Success) return obj;
            return null;
        }

        private T? TryGetD3D12DebugInterface<T>()
            where T : ComObject
        {
            if (Vortice.Direct3D12.D3D12.D3D12GetDebugInterface<T>(out var obj).Success) return obj;
            return null;
        }
    }
}
