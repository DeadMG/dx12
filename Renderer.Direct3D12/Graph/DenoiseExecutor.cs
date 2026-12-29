using Renderer.FrameGraph.Definitions.Operations;
using System;

namespace Renderer.Direct3D12.Graph
{
    internal class DenoiseExecutor : IGraphInstructionExecutor
    {
        private readonly DenoiseOperation denoise;
        private readonly RayReconstruction? rayReconstruction;

        public DenoiseExecutor(DenoiseOperation denoise, RayReconstruction? rayReconstruction)
        {
            this.denoise = denoise;
            this.rayReconstruction = rayReconstruction;
        }

        public void Execute(GraphExecutionContext context)
        {
            if (rayReconstruction == null || !RayReconstruction.SupportsSize(context.ScreenSize))
            {
                // Show the noisy image instead. It is only rendered at a lower resolution when DLSS can upscale it, so
                // the sizes match. The common layout allows copies.
                context.Resources.CommandList.CopyResource(
                    context.GraphResourceMapping[denoise.Output],
                    context.GraphResourceMapping[denoise.Colour]);
                return;
            }

            var view = context.RaytraceView ?? throw new InvalidOperationException("Nothing was raytraced before the denoise.");

            rayReconstruction.Evaluate(context, denoise, view);
        }
    }
}
