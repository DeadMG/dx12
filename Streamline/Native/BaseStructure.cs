using System;
using System.Runtime.InteropServices;

namespace Streamline.Native
{
    /// <summary>
    /// sl::BaseStructure (sl_struct.h). Every Streamline struct starts with one of these; <see cref="next"/> chains
    /// optional extension structs onto it.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct BaseStructure
    {
        public BaseStructure(Guid type, uint version)
        {
            next = null;
            structType = type;
            structVersion = version;
        }

        public BaseStructure* next;
        public Guid structType;
        public nuint structVersion;
    }

    /// <summary>Implemented by every struct that begins with a <see cref="BaseStructure"/>.</summary>
    public interface IStreamlineStruct
    {
        static abstract Guid StructType { get; }
        static abstract uint StructVersion { get; }
    }
}
