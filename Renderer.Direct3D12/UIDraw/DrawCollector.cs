using System.Collections.Generic;
using Data.Space;
using Platform.Contracts;
using System.Numerics;

namespace Renderer.Direct3D12.UIDraw
{
    public class DrawCollector : IDraw
    {
        private readonly List<IDrawOperation> operations = new List<IDrawOperation>();
        private readonly ScreenSize screenSize;

        public DrawCollector(ScreenSize screenSize)
        {
            this.screenSize = screenSize;
        }

        public IList<IDrawOperation> Operations => operations;

        public void DrawLine(ScreenLine line, IBrush brush, int strokeWidth = 1)
        {
            operations.Add(new DrawClipLine
            {
                StrokeWidth = strokeWidth,
                Brush = brush,
                A = Project.Clip(line.Start, screenSize),
                B = Project.Clip(line.End, screenSize),
            });
        }

        public void FillRect(ScreenRectangle rect, IBrush brush)
        {
            operations.Add(new DrawClipTriangle
            {
                Brush = brush,
                A = Project.Clip(rect.End, screenSize),
                B = Project.Clip(rect.Start, screenSize),
                C = Project.Clip(new ScreenPosition(rect.Start.X, rect.End.Y), screenSize)
            });
            operations.Add(new DrawClipTriangle
            {
                Brush = brush,
                A = Project.Clip(rect.End, screenSize),
                B = Project.Clip(rect.Start, screenSize),
                C = Project.Clip(new ScreenPosition(rect.End.X, rect.Start.Y), screenSize)
            });
        }

        public IBrush GetSolidBrush(RGBA colour) => new SolidBrush { Colour = colour };

    }
}
