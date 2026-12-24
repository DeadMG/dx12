using Data.Space;

namespace Data.Mesh
{
    public struct Material
    {
        public required SRGB Colour { get; init; }
        public required LinearRGB EmissionColour { get; init; }
        public required float EmissionStrength { get; init; }
    }
}
