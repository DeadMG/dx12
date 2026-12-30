using System;
using Vortice.Direct3D12;


namespace Renderer.Direct3D12.Shaders
{
    internal interface ILibrary : IDisposable
    {
        public StateSubObject[] CreateStateObjects();
        public string Export { get; }
    }
}
