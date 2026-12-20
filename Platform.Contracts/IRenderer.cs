using System;
using System.Threading.Tasks;
using Data.Space;

namespace Platform.Contracts
{
    public interface IRenderer : IDisposable
    {
        Task Render(ScreenSize size, FramePasses passes);
    }
}
