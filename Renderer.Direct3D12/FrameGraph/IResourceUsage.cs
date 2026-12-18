namespace Renderer.Direct3D12.FrameGraph
{
    internal interface IResourceUsage
    {
    }

    internal class CpuWriteUsage : IResourceUsage
    {
    }

    internal class GpuWriteUsage : IResourceUsage
    {
    }

    internal class NoWriteUsage : IResourceUsage
    {
    }
}
