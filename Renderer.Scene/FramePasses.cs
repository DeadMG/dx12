namespace Renderer.Scene
{
    public class FramePasses
    {
        public required RaytracePass? Raytrace { get; init; }
        public required DrawUIPass? DrawUI { get; init; }
    }
}
