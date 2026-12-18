using Data.Space;

namespace Platform.Contracts
{
    public interface IRenderer : IDisposable
    {
        Task Render(ScreenSize size, VolumeRenderTask volumeRender, Action<IDraw> uiRender);
    }
}
