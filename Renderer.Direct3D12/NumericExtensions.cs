namespace Renderer.Direct3D12
{
    internal static class NumericExtensions
    {
        /// <summary>
        /// Rounds up to a multiple of amount, which does not need to be a power of two.
        /// </summary>
        public static uint Align(this uint value, uint amount)
        {
            var remainder = value % amount;
            return remainder == 0 ? value : value + (amount - remainder);
        }

        public static uint Align(this ulong value, uint amount)
        {
            return ((uint)value).Align(amount);
        }

        public static int Align(this int value, uint amount)
        {
            return (int)((uint)value).Align(amount);
        }

        public static uint LeastCommonMultiple(uint a, uint b)
        {
            var (x, y) = (a, b);
            while (y != 0) (x, y) = (y, x % y);
            return a / x * b;
        }
    }
}
