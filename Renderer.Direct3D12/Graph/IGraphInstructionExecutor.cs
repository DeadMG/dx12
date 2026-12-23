namespace Renderer.Direct3D12.Graph
{
    internal interface IGraphInstructionExecutor
    {
        void Execute(GraphExecutionContext context);
    }
}
