using System.Runtime.InteropServices;

namespace Streamline.Native
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct WithBaseStructure<T>
    {
        public WithBaseStructure(BaseStructure structure, T value)
        {
            BaseStructure = structure;
            Value = value;
        }

        public BaseStructure BaseStructure;
        public T Value;
    }
}
