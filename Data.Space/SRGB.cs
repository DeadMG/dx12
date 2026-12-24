namespace Data.Space
{
    public readonly record struct SRGB(float R, float G, float B)
    {
        public SRGBA A(float A) => new SRGBA(R, G, B, A);
        public SRGBA A() => A(1);

        public static SRGB From255(float r, float g, float b) => new SRGB(r / 255.0f, g / 255.0f, b / 255.0f);

        public LinearRGB ToLinear() => new LinearRGB { R = ColourSpace.SRGBToLinear(R), G = ColourSpace.SRGBToLinear(G), B = ColourSpace.SRGBToLinear(B) };
    }
}
