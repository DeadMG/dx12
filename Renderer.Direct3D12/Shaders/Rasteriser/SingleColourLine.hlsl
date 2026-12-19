#include "../Raytrace/Structured.hlsl"

struct VSOut
{
    float4 Colour : COLOR;
    float4 Position : SV_Position;
};

struct VertexLineParameters
{
    uint LinesIndex;
};

// Camera matrices
ConstantBuffer<VertexLineParameters> VertexData : register(b0);

[shader("vertex")]
VSOut RasterVertex(uint vertexId : SV_VertexID, uint instanceId : SV_InstanceID)
{
    StructuredBuffer<RasterLine> lines = ResourceDescriptorHeap[VertexData.LinesIndex];
    RasterLine tri = lines[instanceId];
    
    VSOut ret;
    ret.Colour = tri.Colour;
    ret.Position = float4(vertexId % 2 == 0 ? tri.A : tri.B, 0.5, 1);
    return ret;
}

[shader("pixel")]
float4 RasterPixel(float4 color : COLOR) : SV_Target
{
    return color;
}
