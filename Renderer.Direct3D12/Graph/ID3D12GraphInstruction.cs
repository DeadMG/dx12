namespace Renderer.Direct3D12.Graph
{
    internal interface ID3D12GraphInstruction
    {
        void Execute(GraphExecutionContext context);
    }
}
