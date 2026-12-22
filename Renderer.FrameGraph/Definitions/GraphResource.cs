using System;

namespace Renderer.FrameGraph.Definitions
{
    public interface IGraphResource
    {
        public IGraphResourceType Type { get; }
        public GraphResourceKey Key { get; }
    }

    public class GraphResource : IGraphResource
    {
        public required IGraphResourceType Type { get; init; }
        public required GraphResourceKey Key { get; init; }
    }

    public class BackBufferResource : IGraphResource
    {
        private static readonly Guid backBufferId = Guid.NewGuid();

        public IGraphResourceType Type => new TextureResourceType { Dimensions = new BackBufferDimension(), Format = TextureFormat.BackBufferFormat };
        public GraphResourceKey Key => new GraphResourceKey { Description = "BackBuffer", Id = backBufferId };
    }
}
