namespace Renderer.Direct3D12.Graph
{
    public interface ID3D12GraphInstruction
    {
        Vortice.Direct3D12.ResourceDescription1[] GetResources();
        void Execute();
    }
}
