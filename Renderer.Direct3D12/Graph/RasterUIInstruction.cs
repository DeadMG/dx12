using Vortice.Direct3D12;

namespace Renderer.Direct3D12.Graph
{
    public class RasterUIInstruction : ID3D12GraphInstruction
    {
        public void Execute()
        {
        }

        public ResourceDescription1[] GetResources() => []; // Resources are temporary upload resources
    }
}
