namespace Renderer.Direct3D12
{
    /// <summary>
    /// Descriptor heap indices of the UAVs that the hit and miss shaders write to.
    /// </summary>
    internal sealed record class RaytraceOutputs
    {
        public required uint AlbedoIndex { get; init; }
        public required uint ColourIndex { get; init; }
        public required uint DepthIndex { get; init; }
        public required uint NormalRoughnessIndex { get; init; }
        public required uint MotionVectorsIndex { get; init; }
        public required uint SpecularAlbedoIndex { get; init; }
        public required uint SpecularHitDistanceIndex { get; init; }
    }
}
