namespace Data.Space
{
    public readonly record struct LinearRGB(float R, float G, float B)
    {
        public LinearRGBA A(float A) => new LinearRGBA(R, G, B, A);
        public LinearRGBA A() => A(1); // ? Is this correct?

        public SRGB ToSRGB() => new SRGB { R = ColourSpace.LinearToSRGB(R), G = ColourSpace.LinearToSRGB(G), B = ColourSpace.LinearToSRGB(B) };
    }
}
