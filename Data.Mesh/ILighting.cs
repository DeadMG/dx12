using Data.Space;

namespace Data.Mesh
{
    public interface ILighting
    {
    }

    public class NoLighting : ILighting { }

    public class SphericalLighting : ILighting
    {
        public required RGB EmissionColour { get; init; }
        public required float EmissionStrength { get; init; }
    }
}
