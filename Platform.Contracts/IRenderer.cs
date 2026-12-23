using System;
using System.Threading.Tasks;
using Data.Space;
using Renderer.FrameGraph.Definitions;

namespace Platform.Contracts
{
    public interface IRenderer : IDisposable
    {
        Task Render(ScreenSize size, FrameGraphDefinition frameGraph);
    }
}
