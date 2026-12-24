using System.Numerics;

namespace Data.Space
{
    // Alpha should be "straight".
    public readonly record struct SRGBA(float R, float G, float B, float A)
    {
        public Vector4 AsVector() => new Vector4(R, G, B, A);

        public LinearRGBA ToLinear() => new LinearRGBA { R = ColourSpace.SRGBToLinear(R), G = ColourSpace.SRGBToLinear(G), B = ColourSpace.SRGBToLinear(B), A = A };
    }
}
