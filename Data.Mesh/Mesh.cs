using System.Numerics;

namespace Data.Mesh
{
    public class Mesh
    {
        public required string Name { get; init; }
        public required Vertex[] Vertices { get; init; }
        public required Triangle[] Triangles { get; init; }
        public required Material[] Materials { get; init; }
        public required ILighting Lighting { get; init; }

        public static Mesh NewFromPoints(string name, Vector3[] points, Triangle[] triangles, Material[] materials, ILighting lighting)
        {
            return new Mesh
            {
                Name = name, 
                Materials = materials,
                Triangles = triangles, 
                Vertices = Vertex.FromPoints(points, triangles),
                Lighting = lighting
            };
        }

        public static Mesh Sphere(Material material)
        {
            return new IcosphereGenerator().Generate(5, material);
        }

        public static readonly Vector3 Facing = new Vector3(0, 0, 1);
    }
}
