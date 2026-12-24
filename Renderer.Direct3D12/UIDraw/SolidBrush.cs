using Data.Space;
using Renderer.Scene.UI;

namespace Renderer.Direct3D12.UIDraw
{
    public class SolidBrush : IBrush
    {
        public required SRGBA Colour { get; init; }
    }
}
