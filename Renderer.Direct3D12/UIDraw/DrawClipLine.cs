using Platform.Contracts;
using System.Numerics;

namespace Renderer.Direct3D12.UIDraw
{
    internal class DrawClipLine : IDrawOperation
    {
        public required IBrush Brush { get; init; }
        public required Vector2 A { get; init; }
        public required Vector2 B { get; init; }
        public required int StrokeWidth { get; init; }
    }
}
