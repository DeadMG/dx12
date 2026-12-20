using Simulation;

namespace Renderer.Scene
{
    public class RaytracePass
    {
        public required Volume Volume { get; init; }
        public required Camera Camera { get; init; }
    }
}
