using System;
using System.Threading.Tasks;
using Data.Space;
using Renderer.Scene;

namespace Platform.Contracts
{
    public interface IRenderer : IDisposable
    {
        Task Render(ScreenSize size, FramePasses passes);
    }
}
