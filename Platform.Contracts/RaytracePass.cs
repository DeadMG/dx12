using Simulation;

namespace Platform.Contracts
{
    public class RaytracePass
    {
        public required Volume Volume { get; init; }
        public required Camera Camera { get; init; }
    }
}
