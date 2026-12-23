using Renderer.Scene.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class RaytraceVolumeExecutor : IGraphInstructionExecutor
    {
        private readonly RaytracingVolumeRenderer renderer;
        private readonly RaytraceOperation operation;

        public RaytraceVolumeExecutor(RaytracingVolumeRenderer renderer, RaytraceOperation operation)
        {
            this.renderer = renderer;
            this.operation = operation;
        }

        public void Execute(GraphExecutionContext context)
        {
            renderer.Render(context, operation);
        }
    }
}
