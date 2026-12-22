using Renderer.Direct3D12.UIDraw;
using Renderer.Scene.Operations;

namespace Renderer.Direct3D12.Graph
{
    internal class RasterUIInstruction : ID3D12GraphInstruction
    {
        private readonly RasterOperation raster;
        private readonly UIRenderer renderer;

        public RasterUIInstruction(RasterOperation raster, UIRenderer renderer)
        {
            this.raster = raster;
            this.renderer = renderer;
        }

        public void Execute(GraphExecutionContext context)
        {
            var collector = new DrawCollector(context.ScreenSize);
            raster.Drawer.Render(collector);
            renderer.Draw(context.Resources, context.ScreenSize, context.GraphResourceMapping[raster.RenderTarget], collector.Operations);
        }
    }
}
