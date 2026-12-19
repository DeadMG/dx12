using Data.Space;
using Platform.Contracts;

namespace Renderer.Direct3D12.UIDraw
{
    public class SolidBrush : IBrush
    {
        public required RGBA Colour { get; init; }
    }
}
