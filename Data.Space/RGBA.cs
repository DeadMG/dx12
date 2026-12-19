using System.Numerics;

namespace Data.Space
{
    // Alpha should be "straight".
    public readonly record struct RGBA(float R, float G, float B, float A)
    {
        public Vector4 AsVector() => new Vector4(R, G, B, A);
    }
}
