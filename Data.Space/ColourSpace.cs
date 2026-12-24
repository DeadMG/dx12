using System;

namespace Data.Space
{
    public static class ColourSpace
    {
        public static float LinearToSRGB(float input)
        {
            if (input <= 0.0031308) return input * 12.92f;
            return 1.055f * (float)Math.Pow(input, 1f / 2.4f) - 0.055f;
        }

        public static float SRGBToLinear(float input)
        {
            if (input <= 0.04045) return input / 12.92f;
            return (float)Math.Pow((input + 0.055f) / 1.055f, 2.4f);
        }
    }
}
