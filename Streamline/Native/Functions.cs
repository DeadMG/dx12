using System.Runtime.InteropServices;

namespace Streamline.Native
{
    internal delegate WithBaseStructure<Resource> PFun_ResourceAllocateCallback(ref WithBaseStructure<ResourceAllocationDesc> desc, IntPtr device);
    internal delegate void PFun_ResourceReleaseCallback(ref WithBaseStructure<Resource> resource, IntPtr device);
    internal delegate void PFun_LogMessageCallback(LogType type, [MarshalAs(UnmanagedType.LPStr)]string msg);
}
