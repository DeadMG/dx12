using Simulation;
using System.Numerics;

namespace Renderer.Direct3D12
{
    /// <summary>
    /// How the current frame was raytraced, for passes that reuse earlier frames.
    /// </summary>
    internal sealed record class RaytraceView
    {
        public required Camera Camera { get; init; }

        /// <summary>The same as <see cref="Camera"/> if there is no usable previous frame.</summary>
        public required Camera PreviousCamera { get; init; }
        public required bool HasPreviousFrame { get; init; }

        /// <summary>How far each ray was moved from the centre of its pixel, in pixels.</summary>
        public required Vector2 Jitter { get; init; }
    }
}
