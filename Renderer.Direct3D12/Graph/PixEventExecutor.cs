namespace Renderer.Direct3D12.Graph
{
    /// <summary>Runs another instruction inside a named PIX event.</summary>
    internal class PixEventExecutor : IGraphInstructionExecutor
    {
        private readonly string name;
        private readonly IGraphInstructionExecutor inner;

        public PixEventExecutor(string name, IGraphInstructionExecutor inner)
        {
            this.name = name;
            this.inner = inner;
        }

        public void Execute(GraphExecutionContext context)
        {
            using (new PixEvent(context.Resources.CommandList, name))
            {
                inner.Execute(context);
            }
        }
    }
}
