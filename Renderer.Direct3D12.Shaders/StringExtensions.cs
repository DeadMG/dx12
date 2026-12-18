namespace Renderer.Direct3D12.Shaders
{
    internal static class StringExtensions
    {
        public static string ToIdentifier(this string name)
        {
            return name.Substring(0, 1).ToUpper() + name.Substring(1);
        }
    }
}
