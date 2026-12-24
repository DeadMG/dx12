using Data.Space;

namespace Renderer.Scene.UI
{
    public interface IDraw
    {
        public IBrush GetSolidBrush(SRGBA colour);

        public void DrawLine(ScreenLine line, IBrush brush, int strokeWidth = 1);
        public void FillRect(ScreenRectangle rect, IBrush brush);
    }
}
