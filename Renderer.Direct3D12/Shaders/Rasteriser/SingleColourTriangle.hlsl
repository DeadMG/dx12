#include "../Raytrace/Structured.hlsl"

struct VSOut
{
    float4 Colour : COLOR;
    float4 Position : SV_Position;
};

struct VertexTriangleParameters
{
    uint TrianglesIndex;
};

// Camera matrices
ConstantBuffer<VertexTriangleParameters> VertexData : register(b0);

[shader("vertex")]
VSOut RasterVertex(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    StructuredBuffer<RasterTriangle> triangles = ResourceDescriptorHeap[VertexData.TrianglesIndex];
    RasterTriangle tri = triangles[instanceId];
    
    VSOut ret;
    ret.Colour = tri.Colour;
    ret.Position = float4(vertexId % 3 == 0 ? tri.A : vertexId % 3 == 1 ? tri.B : tri.C, 0.5, 1);
    return ret;
}

[shader("pixel")]
float4 RasterPixel(float4 color: COLOR): SV_Target
{
    return color;
}
