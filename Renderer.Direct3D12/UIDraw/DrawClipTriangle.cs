using Platform.Contracts;
using System.Numerics;

namespace Renderer.Direct3D12.UIDraw
{
    public class DrawClipTriangle : IDrawOperation
    {
        public required IBrush Brush { get; init; }
        public required Vector2 A { get; init; }
        public required Vector2 B { get; init; }
        public required Vector2 C { get; init; }
    }
}
