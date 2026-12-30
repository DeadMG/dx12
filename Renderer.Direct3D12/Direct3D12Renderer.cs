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
using Vortice.Direct3D;
using Vortice.Direct3D12;
using Vortice.Direct3D12.Debug;
using Vortice.DXGI;
using Vortice.DXGI.Debug;

namespace Renderer.Direct3D12
{
    public class Direct3D12Renderer : IRenderer
    {
        private readonly DisposeTracker disposeTracker = new DisposeTracker();

        private readonly ID3D12Device device;
        private readonly FrameTracker frameTracker;
        private readonly IDXGISwapChain swapChain;
        private readonly ID3D12CommandQueue directCommandQueue;
        private readonly ID3D12Fence fence;
        private readonly RaytracingVolumeRenderer raytraceVolumeRenderer;
        private readonly UIRenderer uIRenderer;
        private readonly GraphExecutor graphExecutor;
        private readonly RayReconstruction? rayReconstruction;
        private readonly ID3D12GraphicsCommandList commandList;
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
                using (var queue = TryGetDxgiDebugInterface<IDXGIInfoQueue>())
                {
                    debug = queue != null;
                    queue?.SetBreakOnSeverity(DXGI.DebugAll, InfoQueueMessageSeverity.Corruption, true);
                    queue?.SetBreakOnSeverity(DXGI.DebugAll, InfoQueueMessageSeverity.Error, true);
                    queue?.SetBreakOnSeverity(DXGI.DebugAll, InfoQueueMessageSeverity.Warning, true);
                }
            }

            if (options.D3DDebugLayer)
            {
                using (var debug = TryGetD3D12DebugInterface<ID3D12Debug>())
                {
                    debug?.EnableDebugLayer();
                }
            }

            using (var factory = DXGI.CreateDXGIFactory2<IDXGIFactory>(debug))
            {
                using (var debug = TryGetD3D12DebugInterface<ID3D12DeviceRemovedExtendedDataSettings>())
                {
                    debug?.SetAutoBreadcrumbsEnablement(DredEnablement.ForcedOn);
                    debug?.SetPageFaultEnablement(DredEnablement.ForcedOn);
                }

                using (var adapters = factory.GetAdapters().DisposeAll())
                {
                    var adapter = adapters.Value
                        .Where(a => !a.Description1.Flags.HasFlag(AdapterFlags.Software))
                        .MaxBy(a => a.Description1.DedicatedVideoMemory);

                    device = disposeTracker.Track(D3D12.D3D12CreateDevice<ID3D12Device>(adapter, FeatureLevel.Level_12_0).Name("Main device"));
                }

                if (options.D3DBreak)
                {
                    using (var infoQueue = device.QueryInterfaceOrNull<ID3D12InfoQueue>())
                    {
                        infoQueue?.SetBreakOnSeverity(MessageSeverity.Corruption, true);
                        infoQueue?.SetBreakOnSeverity(MessageSeverity.Error, true);
                        infoQueue?.SetBreakOnSeverity(MessageSeverity.Warning, true);
                    }
                }

                directCommandQueue = disposeTracker.Track(device.CreateCommandQueue(new CommandQueueDescription
                {
                    Flags = CommandQueueFlags.None,
                    NodeMask = 0,
                    Priority = (int)CommandQueuePriority.Normal,
                    Type = CommandListType.Direct
                }).Name("Main direct queue"));

                fence = disposeTracker.Track(device.CreateFence());

                var description = new SwapChainDescription1
                {
                    Width = Math.Max(size.Width, (ushort)1),
                    Height = Math.Max(size.Height, (ushort)1),
                    BufferCount = 3,
                    Format = Format.R8G8B8A8_UNorm,
                    Stereo = false,
                    SampleDescription = new SampleDescription { Count = 1, Quality = 0 },
                    BufferUsage = Usage.RenderTargetOutput,
                    Scaling = Scaling.Stretch,
                    SwapEffect = SwapEffect.FlipDiscard,
                    AlphaMode = AlphaMode.Unspecified,
                    Flags = SwapChainFlags.FrameLatencyWaitableObject,
                };

                using (var temp = factory.CreateSwapChainForHwnd(directCommandQueue, hWnd, description).Name("Main swap chain"))
                {
                    swapChain = disposeTracker.Track(temp.QueryInterface<IDXGISwapChain>());
                }

                // Tracked after the device and swap chain, so that it is disposed before them.
                rayReconstruction = RayReconstruction.TryCreate(device, options.Upscaling);

                if (rayReconstruction != null)
                {
                    swapChain = disposeTracker.Track(rayReconstruction.UpgradeSwapChain(swapChain));
                    disposeTracker.Track(rayReconstruction);
                }

                factory.MakeWindowAssociation(hWnd, WindowAssociationFlags.IgnoreAltEnter);
            }

            if (!device.Options12.EnhancedBarriersSupported) throw new InvalidOperationException("No enhanced barriers");

            var model = device.CheckHighestShaderModel(ShaderModel.HighestShaderModel);

            commandList = disposeTracker.Track(device.CreateCommandList1<ID3D12GraphicsCommandList>(CommandListType.Direct));
            readonlyPool = disposeTracker.Track(new ReadonlyPool(device));

            meshResourceCache = disposeTracker.Track(new MeshResourceCache(device));
            mapResourceCache = new MapResourceCache();

            frameTracker = disposeTracker.Track(new FrameTracker(framesInFlight, directCommandQueue, fence, device, commandList, readonlyPool));
            backBuffers = new BackBuffers(swapChain);
      
            raytraceVolumeRenderer = disposeTracker.Track(new RaytracingVolumeRenderer(device, commandList, meshResourceCache, mapResourceCache));
            uIRenderer = disposeTracker.Track(new UIRenderer(device, commandList, swapChain.Description1.Format));

            var tonemapPixelShader = disposeTracker.Track(new Shaders.Rasteriser.Tonemap.RasterPixel(device));
            var tonemapVertexShader = disposeTracker.Track(new Shaders.Rasteriser.Tonemap.FullscreenQuad(device));

            var tonemapPipelineState = disposeTracker.Track(device.CreateGraphicsPipelineState(new GraphicsPipelineStateDescription
            {
                VertexShader = tonemapVertexShader.DXIL,
                PixelShader = tonemapPixelShader.DXIL,
                RootSignature = tonemapPixelShader.RootSignature,
                RenderTargetFormats = [Format.R8G8B8A8_UNorm_SRgb],
                SampleMask = 0xFFFFFFFF,
                SampleDescription = SampleDescription.Default,
                NodeMask = 0,
                Flags = PipelineStateFlags.None,
                RasterizerState = new RasterizerDescription
                {
                    FillMode = FillMode.Solid,
                    CullMode = CullMode.None,
                    DepthClipEnable = false,
                    MultisampleEnable = false,
                },
                PrimitiveTopologyType = PrimitiveTopologyType.Triangle,
                DepthStencilState = new DepthStencilDescription
                {
                    StencilEnable = false,
                    DepthEnable = false,
                },
                BlendState = new BlendDescription
                {
                    RenderTarget = new BlendDescription.RenderTarget__FixedBuffer
                    {
                        e0 = new RenderTargetBlendDescription
                        {
                            RenderTargetWriteMask = ColorWriteEnable.All,
                            BlendEnable = true,
                            SourceBlend = Blend.SourceAlpha,
                            SourceBlendAlpha = Blend.One,
                            DestinationBlend = Blend.InverseSourceAlpha,
                            DestinationBlendAlpha = Blend.InverseSourceAlpha,
                            BlendOperation = BlendOperation.Add,
                            BlendOperationAlpha = BlendOperation.Add,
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
                        using (var dred = device.QueryInterface<ID3D12DeviceRemovedExtendedData>())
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

            using (var queue = TryGetDxgiDebugInterface<IDXGIInfoQueue>())
            {
                queue?.SetBreakOnSeverity(DXGI.DebugAll, InfoQueueMessageSeverity.Warning, false);

                using (var dxgiDebug = TryGetDxgiDebugInterface<IDXGIDebug>())
                {
                    dxgiDebug?.ReportLiveObjects(DXGI.DebugAll, ReportLiveObjectFlags.IgnoreInternal | ReportLiveObjectFlags.Detail);
                }

                var num = queue?.GetNumStoredMessages(DXGI.DebugAll);
                if (num != null && num > 0)
                {
                    for (ulong index = 0; index < num; index++)
                    {
                        var message = queue!.GetMessage(DXGI.DebugAll, index);
                        if (message.Severity == InfoQueueMessageSeverity.Info || message.Severity == InfoQueueMessageSeverity.Message) continue;
                        Debugger.Break();
                    }
                }
            }
        }

        private T? TryGetDxgiDebugInterface<T>()
            where T : ComObject
        {
            if (DXGI.DXGIGetDebugInterface1<T>(out var obj).Success) return obj;
            return null;
        }

        private T? TryGetD3D12DebugInterface<T>()
            where T : ComObject
        {
            if (D3D12.D3D12GetDebugInterface<T>(out var obj).Success) return obj;
            return null;
        }
    }
}
