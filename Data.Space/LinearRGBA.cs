using System.Numerics;

namespace Data.Space
{
    // Alpha should be "straight".
    public readonly record struct LinearRGBA(float R, float G, float B, float A)
    {
        public Vector4 AsVector() => new Vector4(R, G, B, A);

        public SRGBA ToSRGB() => new SRGBA { R = ColourSpace.LinearToSRGB(R), G = ColourSpace.LinearToSRGB(G), B = ColourSpace.LinearToSRGB(B), A = A };
    }
}
