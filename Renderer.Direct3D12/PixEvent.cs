using System;
using System.Runtime.InteropServices;

namespace Renderer.Direct3D12
{
    /// <summary>
    /// Names a stretch of a command list, so that it shows up as one event in PIX captures. Dispose it to end the event.
    /// </summary>
    /// <remarks>
    /// This goes through PIX's own runtime, because the command list's BeginEvent alone only marks the GPU's timeline.
    /// </remarks>
    internal readonly struct PixEvent : IDisposable
    {
        private const ulong colour = 0xFF0078D4;

        private readonly Vortice.Direct3D12.ID3D12GraphicsCommandList commandList;

        public PixEvent(Vortice.Direct3D12.ID3D12GraphicsCommandList commandList, string name)
        {
            this.commandList = commandList;
            PIXBeginEventOnCommandList(commandList.NativePointer, colour, name);
        }

        public void Dispose() => PIXEndEventOnCommandList(commandList.NativePointer);

        [DllImport("WinPixEventRuntime.dll")]
        private static extern void PIXBeginEventOnCommandList(IntPtr commandList, ulong colour, [MarshalAs(UnmanagedType.LPStr)] string name);

        [DllImport("WinPixEventRuntime.dll")]
        private static extern void PIXEndEventOnCommandList(IntPtr commandList);
    }
}
