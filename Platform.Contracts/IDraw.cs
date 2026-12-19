using Data.Space;

namespace Platform.Contracts
{
    public interface IDraw
    {
        public IBrush GetSolidBrush(RGBA colour);

        public void DrawLine(ScreenLine line, IBrush brush, int strokeWidth = 1);
        public void FillRect(ScreenRectangle rect, IBrush brush);
    }
}
