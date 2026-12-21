namespace Data.Mesh
{
    // These interfaces tell the lighting engine where to fire rays.
    // The actual lighting value is taken from the material of whatever is hit.
    public interface ILighting
    {
    }

    public class NoLighting : ILighting { }

    public class SphericalLighting : ILighting
    {
        public required float EmissionStrength { get; init; }
    }
}
