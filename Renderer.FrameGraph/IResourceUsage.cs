namespace Renderer.FrameGraph
{
    public interface IResourceUsage
    {
    }

    public class CpuWriteUsage : IResourceUsage
    {
    }

    public class GpuWriteUsage : IResourceUsage
    {
    }

    public class NoWriteUsage : IResourceUsage
    {
    }
}
