using System.Runtime.InteropServices;

namespace Streamline.Native
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    internal struct StructType
    {
        public uint data1;
        public ushort data2;
        public ushort data3;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
        public byte[] data4;

        public StructType(uint data1, ushort data2, ushort data3, byte[] data4)
        {
            this.data1 = data1;
            this.data2 = data2;
            this.data3 = data3;
            this.data4 = data4;
        }
    }
}
